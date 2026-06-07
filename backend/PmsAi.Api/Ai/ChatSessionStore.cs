using System.Collections.Concurrent;
using Microsoft.Extensions.AI;

namespace PmsAi.Api.Ai;

/// <summary>极简内存会话记忆，按 sessionId 保留多轮上下文。生产可换 Redis。</summary>
public class ChatSessionStore
{
    private readonly ConcurrentDictionary<string, List<ChatMessage>> _sessions = new();

    // system prompt 含当前真实日期：大模型本身不知道"今天"是哪天，不注入就会瞎编日期。
    // 在会话首次创建时生成一次，整个会话沿用（演示场景会话短，足够）。
    private static string BuildSystemPrompt()
    {
        var now = DateTime.Today;
        string[] week = ["星期日", "星期一", "星期二", "星期三", "星期四", "星期五", "星期六"];
        return $"""
            当前日期：{now:yyyy-MM-dd}（{week[(int)now.DayOfWeek]}）。用户提到"今天/明天/昨天/本周"等相对时间时，一律以此日期为基准换算，不要自行假设日期。
            你是一名酒店 PMS（酒店管理系统）AI 助手，服务前台和运营人员。
            你可以：1) 查询订单数据；2) 修改房态。
            规则：
            - 涉及修改房态等写操作时，先用一句话向用户复述将要执行的操作，再调用工具。
            - 用简洁中文回答，必要时用列表或表格呈现订单/房态。
            - 不要编造数据库里没有的订单或房间，一切以工具返回结果为准。
            """;
    }

    public List<ChatMessage> GetOrCreate(string sessionId) =>
        _sessions.GetOrAdd(sessionId, _ => [new ChatMessage(ChatRole.System, BuildSystemPrompt())]);
}
