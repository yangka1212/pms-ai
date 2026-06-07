namespace PmsAi.Api.Models;

/// <summary>审计日志：所有"写"操作（尤其 AI 触发的）都落一条，便于追溯。</summary>
public class AuditLog
{
    public int Id { get; set; }
    public string Operator { get; set; } = "";   // 操作人 / "AI助手"
    public string Action { get; set; } = "";     // 如 UpdateRoomStatus
    public string Target { get; set; } = "";     // 如 房间 8203
    public string Detail { get; set; } = "";
    public DateTimeOffset CreatedAt { get; set; }
}
