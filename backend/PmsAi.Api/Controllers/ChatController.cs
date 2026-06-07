using System.Text;
using System.Text.Json;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.AI;
using PmsAi.Api.Ai;

namespace PmsAi.Api.Controllers;

[ApiController]
[Route("api/chat")]
public class ChatController(IChatClient chat, PmsTools tools, ChatSessionStore store) : ControllerBase
{
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web);

    /// <summary>流式对话：返回 text/event-stream，前端用 fetch reader 逐块读取。</summary>
    [HttpPost]
    public async Task Post([FromBody] ChatRequest req)
    {
        var ct = HttpContext.RequestAborted;
        Response.Headers.ContentType = "text/event-stream";
        Response.Headers.CacheControl = "no-cache";

        var history = store.GetOrCreate(req.SessionId);
        var userMsg = new ChatMessage(ChatRole.User, req.Message);
        history.Add(userMsg);

        var options = new ChatOptions
        {
            Tools =
            [
                AIFunctionFactory.Create(tools.QueryOrders),
                AIFunctionFactory.Create(tools.UpdateRoomStatus)
            ]
        };

        var assistantText = new StringBuilder();

        try
        {
            await foreach (var update in chat.GetStreamingResponseAsync(history, options, ct))
            {
                foreach (var content in update.Contents)
                {
                    switch (content)
                    {
                        case TextContent t when !string.IsNullOrEmpty(t.Text):
                            assistantText.Append(t.Text);
                            await Send("text", new { text = t.Text });
                            break;
                        case FunctionCallContent call:
                            await Send("tool", new { name = call.Name, status = "calling", args = call.Arguments });
                            break;
                        case FunctionResultContent result:
                            await Send("tool", new { name = result.CallId, status = "done" });
                            break;
                    }
                }
            }

            if (assistantText.Length > 0)
                history.Add(new ChatMessage(ChatRole.Assistant, assistantText.ToString()));

            await Send("done", new { });
        }
        catch (OperationCanceledException)
        {
            // 客户端取消：保持会话历史成对——已生成部分回答就连同用户消息一起留存，
            // 否则回滚刚加的用户消息，避免下一轮带上「只有提问、没有回复」的悬空上下文
            // （也防止用户取消后重发时，同一条提问在历史里重复堆积）
            if (assistantText.Length > 0)
                history.Add(new ChatMessage(ChatRole.Assistant, assistantText.ToString()));
            else
                history.Remove(userMsg);
        }
        catch (Exception ex)
        {
            await Send("error", new { message = ex.Message });
        }
    }

    private async Task Send(string type, object payload)
    {
        var data = JsonSerializer.Serialize(new { type, payload }, Json);
        await Response.WriteAsync($"data: {data}\n\n", HttpContext.RequestAborted);
        await Response.Body.FlushAsync(HttpContext.RequestAborted);
    }
}
