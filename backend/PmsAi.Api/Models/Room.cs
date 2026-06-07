namespace PmsAi.Api.Models;

/// <summary>房态。中文值同时用于 AI 工具的参数描述，避免来回翻译。</summary>
public enum RoomStatus
{
    可售,
    已占用,
    维修中,
    清扫中,
    锁房
}

public class Room
{
    public int Id { get; set; }
    public string RoomNo { get; set; } = "";   // 房间号，如 8203
    public string RoomType { get; set; } = ""; // 房型，如 大床房
    public int Floor { get; set; }
    public RoomStatus Status { get; set; } = RoomStatus.可售;
    public string? Remark { get; set; }
}
