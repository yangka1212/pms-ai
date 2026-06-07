using PmsAi.Api.Models;

namespace PmsAi.Api.Data;

/// <summary>给内存库灌入演示数据，启动即有房态和订单可查。</summary>
public static class DbSeeder
{
    public static void Seed(PmsDbContext db)
    {
        if (db.Rooms.Any()) return;

        var today = DateOnly.FromDateTime(DateTime.Today);

        db.Rooms.AddRange(
            new Room { RoomNo = "8201", RoomType = "大床房", Floor = 8, Status = RoomStatus.可售 },
            new Room { RoomNo = "8202", RoomType = "大床房", Floor = 8, Status = RoomStatus.已占用 },
            new Room { RoomNo = "8203", RoomType = "双床房", Floor = 8, Status = RoomStatus.清扫中 },
            new Room { RoomNo = "8205", RoomType = "套房",   Floor = 8, Status = RoomStatus.维修中, Remark = "空调故障" },
            new Room { RoomNo = "9101", RoomType = "大床房", Floor = 9, Status = RoomStatus.可售 },
            new Room { RoomNo = "9102", RoomType = "双床房", Floor = 9, Status = RoomStatus.可售 }
        );

        db.Orders.AddRange(
            new Order { OrderNo = "PMS20260601001", GuestName = "张伟",   RoomNo = "8202", Status = OrderStatus.已入住, CheckIn = today.AddDays(-1), CheckOut = today.AddDays(1), Amount = 688m },
            new Order { OrderNo = "PMS20260601002", GuestName = "李娜",   RoomNo = "9101", Status = OrderStatus.已确认, CheckIn = today,           CheckOut = today.AddDays(2), Amount = 520m },
            new Order { OrderNo = "PMS20260530005", GuestName = "王芳",   RoomNo = "8201", Status = OrderStatus.已退房, CheckIn = today.AddDays(-3), CheckOut = today.AddDays(-1), Amount = 1320m },
            new Order { OrderNo = "PMS20260601008", GuestName = "刘强",   RoomNo = "9102", Status = OrderStatus.已取消, CheckIn = today.AddDays(1),  CheckOut = today.AddDays(2), Amount = 480m }
        );

        db.SaveChanges();
    }
}
