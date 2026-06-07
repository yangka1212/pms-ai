using System.ComponentModel;
using PmsAi.Api.Services;

namespace PmsAi.Api.Ai;

/// <summary>
/// 暴露给大模型的"工具"。AI 只能调这两个方法，碰不到数据库。
/// [Description] 会作为工具/参数说明发给 LLM，写得越清楚路由越准。
/// </summary>
public class PmsTools(OrderService orders, RoomStatusService rooms)
{
    [Description("根据条件查询酒店订单。当用户想了解订单、入住、退房、客人、房间预订情况时调用。")]
    public async Task<object> QueryOrders(
        [Description("客人姓名，模糊匹配，可选")] string? guestName = null,
        [Description("房间号，如 8202，可选")] string? roomNo = null,
        [Description("订单状态，只能是：已确认/已入住/已退房/已取消，可选")] string? status = null,
        [Description("入住日期起，格式 yyyy-MM-dd，可选")] string? checkInFrom = null,
        [Description("入住日期止，格式 yyyy-MM-dd，可选")] string? checkInTo = null)
    {
        DateOnly? from = DateOnly.TryParse(checkInFrom, out var f) ? f : null;
        DateOnly? to = DateOnly.TryParse(checkInTo, out var t) ? t : null;

        var list = await orders.QueryAsync(guestName, roomNo, status, from, to);
        return new { count = list.Count, orders = list };
    }

    [Description("修改指定房间的房态。当用户要把某房间设为可售/已占用/维修中/清扫中/锁房时调用。这是写操作，请确保房间号和目标状态明确。")]
    public async Task<object> UpdateRoomStatus(
        [Description("房间号，必填，如 8203")] string roomNo,
        [Description("目标状态，必填，只能是：可售/已占用/维修中/清扫中/锁房")] string targetStatus,
        [Description("备注/原因，可选，如 空调维修")] string? remark = null)
    {
        var r = await rooms.UpdateAsync(roomNo, targetStatus, remark, "AI助手");
        return new { success = r.Success, message = r.Message, room = r.Room };
    }
}
