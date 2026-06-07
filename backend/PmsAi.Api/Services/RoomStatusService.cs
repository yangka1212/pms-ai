using Microsoft.EntityFrameworkCore;
using PmsAi.Api.Data;
using PmsAi.Api.Models;

namespace PmsAi.Api.Services;

public record RoomDto(string RoomNo, string RoomType, int Floor, string Status, string? Remark);

public record UpdateRoomResult(bool Success, string Message, RoomDto? Room);

public class RoomStatusService(PmsDbContext db)
{
    public async Task<List<RoomDto>> ListAsync() =>
        await db.Rooms.OrderBy(r => r.RoomNo)
            .Select(r => new RoomDto(r.RoomNo, r.RoomType, r.Floor, r.Status.ToString(), r.Remark))
            .ToListAsync();

    /// <summary>
    /// 修改房态。AI 工具最终落到这里 —— 所有校验、状态机、审计都在业务层兜底，
    /// 即使大模型给出不合理指令也不会污染数据。
    /// </summary>
    public async Task<UpdateRoomResult> UpdateAsync(string roomNo, string targetStatus, string? remark, string @operator)
    {
        if (!Enum.TryParse<RoomStatus>(targetStatus, out var target))
            return new(false, $"无效的目标状态：{targetStatus}。可选：可售/已占用/维修中/清扫中/锁房", null);

        var room = await db.Rooms.FirstOrDefaultAsync(r => r.RoomNo == roomNo);
        if (room is null)
            return new(false, $"房间 {roomNo} 不存在", null);

        // 状态流转合法性：已占用的房间不允许直接设为可售（需先退房/清扫）
        if (room.Status == RoomStatus.已占用 && target == RoomStatus.可售)
            return new(false, $"房间 {roomNo} 当前已占用，不能直接置为可售，请先办理退房", null);

        var old = room.Status;
        room.Status = target;
        room.Remark = remark ?? room.Remark;

        db.AuditLogs.Add(new AuditLog
        {
            Operator = @operator,
            Action = "UpdateRoomStatus",
            Target = $"房间 {roomNo}",
            Detail = $"{old} → {target}" + (remark is null ? "" : $"（{remark}）"),
            CreatedAt = DateTimeOffset.Now
        });
        await db.SaveChangesAsync();

        return new(true, $"房间 {roomNo} 已从「{old}」改为「{target}」",
            new RoomDto(room.RoomNo, room.RoomType, room.Floor, room.Status.ToString(), room.Remark));
    }
}
