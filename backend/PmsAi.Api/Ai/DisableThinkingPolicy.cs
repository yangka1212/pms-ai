using System.ClientModel;
using System.ClientModel.Primitives;
using System.Text.Json;
using System.Text.Json.Nodes;

namespace PmsAi.Api.Ai;

/// <summary>
/// 给 /chat/completions 请求体注入顶层字段 {"thinking":{"type":"disabled"}}。
///
/// 背景：Kimi K2.6 等思考模型默认开启思考，多轮工具调用时要求每条带工具调用的
/// assistant 消息都携带 reasoning_content，而 Microsoft.Extensions.AI 回灌历史时
/// 会丢掉该字段，导致 HTTP 400「reasoning_content is missing」。关闭思考即可绕过。
///
/// 仅对 Moonshot/Kimi 这类支持该字段的服务启用（用 Llm:DisableThinking 开关控制），
/// 标准 OpenAI 等不认识该字段的服务不要打开，否则可能报未知参数。
/// </summary>
public sealed class DisableThinkingPolicy : PipelinePolicy
{
    public override void Process(PipelineMessage message, IReadOnlyList<PipelinePolicy> pipeline, int index)
    {
        Patch(message);
        ProcessNext(message, pipeline, index);
    }

    public override async ValueTask ProcessAsync(PipelineMessage message, IReadOnlyList<PipelinePolicy> pipeline, int index)
    {
        Patch(message);
        await ProcessNextAsync(message, pipeline, index);
    }

    private static void Patch(PipelineMessage message)
    {
        var req = message.Request;
        if (req?.Content is null) return;
        if (req.Uri is null || !req.Uri.AbsolutePath.EndsWith("/chat/completions", StringComparison.OrdinalIgnoreCase))
            return;

        using var ms = new MemoryStream();
        req.Content.WriteTo(ms);
        ms.Position = 0;

        if (JsonNode.Parse(ms) is not JsonObject obj) return;
        if (obj.ContainsKey("thinking")) return; // 已设置则不覆盖

        obj["thinking"] = new JsonObject { ["type"] = "disabled" };

        var bytes = JsonSerializer.SerializeToUtf8Bytes(obj);
        req.Content = BinaryContent.Create(BinaryData.FromBytes(bytes));
    }
}
