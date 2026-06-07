using Microsoft.EntityFrameworkCore;
using PmsAi.Api.Data;
using PmsAi.Api.Models;

namespace PmsAi.Api.Services;

public record OrderDto(string OrderNo, string GuestName, string RoomNo,
    string Status, DateOnly CheckIn, DateOnly CheckOut, decimal Amount);

public class OrderService(PmsDbContext db)
{
    public async Task<List<OrderDto>> QueryAsync(
        string? guestName, string? roomNo, string? status,
        DateOnly? checkInFrom, DateOnly? checkInTo)
    {
        var q = db.Orders.AsQueryable();

        if (!string.IsNullOrWhiteSpace(guestName))
            q = q.Where(o => o.GuestName.Contains(guestName));
        if (!string.IsNullOrWhiteSpace(roomNo))
            q = q.Where(o => o.RoomNo == roomNo);
        if (!string.IsNullOrWhiteSpace(status) && Enum.TryParse<OrderStatus>(status, out var s))
            q = q.Where(o => o.Status == s);
        if (checkInFrom is { } f)
            q = q.Where(o => o.CheckIn >= f);
        if (checkInTo is { } t)
            q = q.Where(o => o.CheckIn <= t);

        return await q.OrderByDescending(o => o.CheckIn)
            .Select(o => new OrderDto(o.OrderNo, o.GuestName, o.RoomNo,
                o.Status.ToString(), o.CheckIn, o.CheckOut, o.Amount))
            .ToListAsync();
    }
}
