using Hextech.Config;
using Hextech.Database.Models;
using Microsoft.EntityFrameworkCore;

namespace Hextech.Database;

public class HextechContext : DbContext
{
    public DbSet<UserModel> Users { get; set; } = default!;
    
    
    public HextechContext() { }
    public HextechContext(DbContextOptions<HextechContext> options) : base(options) { }


    protected override void OnConfiguring(DbContextOptionsBuilder optionsBuilder) =>
        optionsBuilder.UseMySql(DatabaseConfig.ConnectionString,
            new MariaDbServerVersion(new Version(11, 7, 2)));
}