using Microsoft.EntityFrameworkCore;
using TcpFakeApiServerr.Entities;

namespace TcpFakeApiServerr.DataAccess;

public class StepDBContext : DbContext
{
    public DbSet<Product> Products { get; set; }

    protected override void OnConfiguring(DbContextOptionsBuilder optionsBuilder)
    {
        optionsBuilder.UseSqlite("Data Source=products.db");
    }
}