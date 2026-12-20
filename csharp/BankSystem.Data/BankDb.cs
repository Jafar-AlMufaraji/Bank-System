using Microsoft.EntityFrameworkCore;
using Microsoft.Data.SqlClient;
namespace BankSystem;

public class BankDb : DbContext
{
    public DbSet<Client> Clients => Set<Client>();
    public DbSet<Movement> Movements => Set<Movement>();
    public static string Server => Environment.GetEnvironmentVariable("BANKSYSTEM_SERVER") ?? ".";
    protected override void OnConfiguring(DbContextOptionsBuilder options)
    {
        var cs = new SqlConnectionStringBuilder { DataSource = Server, InitialCatalog = "BankSystemV2", IntegratedSecurity = true, ConnectTimeout = 6, TrustServerCertificate = Server == "." || Server.StartsWith(@".\") };
        options.UseSqlServer(cs.ConnectionString);
    }
    protected override void OnModelCreating(ModelBuilder m)
    {
        var c = m.Entity<Client>();
        c.HasKey(x => x.Account); c.Property(x => x.Account).HasMaxLength(6);
        c.Property(x => x.Version).IsRowVersion(); c.Property(x => x.Balance).HasPrecision(18, 2);
        c.ToTable("Clients", t => t.HasCheckConstraint("CK_Balance", "Balance >= 0"));
        var e = m.Entity<Movement>(); e.HasKey(x => x.Id); e.Property(x => x.Id).ValueGeneratedNever();
        e.Property(x => x.Amount).HasPrecision(18, 2); e.Property(x => x.BalanceAfter).HasPrecision(18, 2);
        e.HasIndex(x => x.CreatedUtc);
        e.HasOne<Client>().WithMany().HasForeignKey(x => x.Account).OnDelete(DeleteBehavior.Restrict);
        e.HasOne<Client>().WithMany().HasForeignKey(x => x.Destination).OnDelete(DeleteBehavior.Restrict);
    }
    public void Initialize()
    {
        Database.EnsureCreated();
        if (!Clients.Any())
        {
            Clients.AddRange(new Client { Account = "100001", Name = "Adam Kareem", Phone = "2025550101", Balance = 1000 },
            new Client { Account = "100002", Name = "Sara Ali", Phone = "2025550102", Balance = 2500 },
            new Client { Account = "100003", Name = "Omar Sami", Phone = "2025550103", Balance = 750 },
            new Client { Account = "100004", Name = "Noor Hassan", Phone = "2025550104", Balance = 5200 },
            new Client { Account = "100005", Name = "Zaid Karim", Phone = "2025550105", Balance = 12500 });
            SaveChanges(); ChangeTracker.Clear();
        }
    }
}