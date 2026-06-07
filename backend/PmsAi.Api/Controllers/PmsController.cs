using Microsoft.AspNetCore.Mvc;
using PmsAi.Api.Services;

namespace PmsAi.Api.Controllers;

/// <summary>给前端看板/列表用的普通 REST 接口（与 AI 无关）。</summary>
[ApiController]
[Route("api")]
public class PmsController(RoomStatusService rooms, OrderService orders) : ControllerBase
{
    [HttpGet("rooms")]
    public async Task<IActionResult> GetRooms() =>
        Ok(await rooms.ListAsync());

    [HttpGet("orders")]
    public async Task<IActionResult> GetOrders(string? guestName, string? roomNo, string? status) =>
        Ok(await orders.QueryAsync(guestName, roomNo, status, null, null));
}
