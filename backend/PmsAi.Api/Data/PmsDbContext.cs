using Microsoft.EntityFrameworkCore;
using PmsAi.Api.Models;

namespace PmsAi.Api.Data;

public class PmsDbContext(DbContextOptions<PmsDbContext> options) : DbContext(options)
{
    public DbSet<Room> Rooms => Set<Room>();
    public DbSet<Order> Orders => Set<Order>();
    public DbSet<AuditLog> AuditLogs => Set<AuditLog>();
}
