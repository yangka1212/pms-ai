using System.ClientModel;
using System.ClientModel.Primitives;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.AI;
using OpenAI;
using PmsAi.Api.Ai;

namespace PmsAi.Api.Controllers;

/// <summary>
/// 【教学对照版】手写 Function Calling 自驱动循环。
///
/// 与 /api/chat 的唯一本质区别：这里的 IChatClient 没有挂 .UseFunctionInvocation()，
/// 所以"按名字找工具 → 反序列化参数 → 真正执行 → 把结果回灌 → 再问模型"这一整套循环，
/// 全是下面那个 for 循环手动写的 —— 这正是框架那层 FunctionInvokingChatClient 替你做的事。
///
/// 为看得清楚，这里用非流式 GetResponseAsync，并返回一份 trace 记录每一轮发生了什么。
/// </summary>
[ApiController]
[Route("api/chat-manual")]
public class ManualChatController(IConfiguration config, PmsTools toolsImpl, ChatSessionStore store) : ControllerBase
{
    [HttpPost]
    public async Task<IActionResult> Post([FromBody] ChatRequest req)
    {
        var ct = HttpContext.RequestAborted;

        // ── 1) 自己建一个"裸" IChatClient：注意没有 .UseFunctionInvocation() ──
        var llm = config.GetSection("Llm");
        var opts = new OpenAIClientOptions { Endpoint = new Uri(llm["BaseUrl"]!) };
        if (llm.GetValue<bool>("DisableThinking"))
            opts.AddPolicy(new DisableThinkingPolicy(), PipelinePosition.PerCall);

        IChatClient raw = new OpenAIClient(new ApiKeyCredential(llm["ApiKey"]!), opts)
            .GetChatClient(llm["Model"]!)
            .AsIChatClient();   // 仅此而已：能发请求，但不会自动执行工具

        // ── 2) 工具清单：名字 → AIFunction，自己留着用来按名查找 + 执行 ──
        var tools = new Dictionary<string, AIFunction>
        {
            ["QueryOrders"] = AIFunctionFactory.Create(toolsImpl.QueryOrders),
            ["UpdateRoomStatus"] = AIFunctionFactory.Create(toolsImpl.UpdateRoomStatus),
        };
        var options = new ChatOptions { Tools = [.. tools.Values] };

        // ── 3) 对话历史：从会话记忆取出（含 system prompt + 历史轮次），追加本轮用户消息 ──
        //     与流式 /api/chat 保持一致——只把"最终回答"写回记忆；
        //     中间的工具调用/结果消息只在本次循环的工作副本 messages 里用，不长期留存。
        var history = store.GetOrCreate(req.SessionId);
        var userMsg = new ChatMessage(ChatRole.User, req.Message);
        history.Add(userMsg);
        var messages = new List<ChatMessage>(history);

        var trace = new List<object>();

        try
        {
        // ── 4) ★ 手写自驱动循环（框架内部就是这套逻辑）★ ──
        for (var round = 1; round <= 5; round++)   // 上限 5 轮，防止模型反复调工具死循环
        {
            // 4.1 问模型（带上工具定义）
            var response = await raw.GetResponseAsync(messages, options, ct);

            // 4.2 把模型这轮产出（文字 and/or 工具调用请求）加回历史
            messages.AddRange(response.Messages);

            // 4.3 找出模型这轮"想调用"的所有工具
            var calls = response.Messages
                .SelectMany(m => m.Contents)
                .OfType<FunctionCallContent>()
                .ToList();

            // 4.4 没有工具调用 = 模型给出了最终答案，循环结束
            if (calls.Count == 0)
            {
                // 最终答案写回会话记忆，供下一轮对话带上下文
                if (!string.IsNullOrEmpty(response.Text))
                    history.Add(new ChatMessage(ChatRole.Assistant, response.Text));
                trace.Add(new { round, action = "final", text = response.Text });
                return Ok(new { answer = response.Text, rounds = round, trace });
            }

            // 4.5 逐个执行工具，并把结果作为 Tool 消息回灌进历史
            foreach (var call in calls)
            {
                var fn = tools[call.Name];                       // 按名字找到对应方法
                var args = new AIFunctionArguments(call.Arguments); // 模型给的 JSON 参数
                var result = await fn.InvokeAsync(args, ct);     // 真正执行 C# 方法 → 业务层 → 数据库

                messages.Add(new ChatMessage(ChatRole.Tool,
                    [new FunctionResultContent(call.CallId, result)]));

                trace.Add(new { round, action = "tool", name = call.Name, args = call.Arguments, result });
            }
            // 4.6 带着工具结果进入下一轮 —— 模型会基于真实数据继续生成
        }

        return Ok(new { answer = "(达到最大轮数仍未收敛)", rounds = 5, trace });
        }
        catch (OperationCanceledException)
        {
            // 客户端取消：本轮还没产出最终答案（最终答案才会写回 history），
            // 回滚刚加的用户消息，避免历史里残留「只有提问、没有回复」的悬空轮次
            history.Remove(userMsg);
            throw;   // 保留取消语义，让请求按中断结束
        }
    }
}
