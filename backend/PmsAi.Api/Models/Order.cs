namespace PmsAi.Api.Models;

public enum OrderStatus
{
    已确认,
    已入住,
    已退房,
    已取消
}

public class Order
{
    public int Id { get; set; }
    public string OrderNo { get; set; } = "";
    public string GuestName { get; set; } = "";
    public string RoomNo { get; set; } = "";
    public OrderStatus Status { get; set; } = OrderStatus.已确认;
    public DateOnly CheckIn { get; set; }
    public DateOnly CheckOut { get; set; }
    public decimal Amount { get; set; }
}
