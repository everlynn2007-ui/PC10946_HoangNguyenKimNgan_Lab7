using GameApi.Models;
using Microsoft.EntityFrameworkCore;

namespace GameApi.Data;

public class AppDbContext : DbContext
{
    public AppDbContext(DbContextOptions<AppDbContext> options) : base(options)
    {
    }

    public DbSet<Role> Roles => Set<Role>();
    public DbSet<Account> Accounts => Set<Account>();
    public DbSet<CharacterClass> CharacterClasses => Set<CharacterClass>();
    public DbSet<Character> Characters => Set<Character>();
    public DbSet<TopupPackage> TopupPackages => Set<TopupPackage>();
    public DbSet<TopupOrder> TopupOrders => Set<TopupOrder>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        DateTime seedTime = new DateTime(2026, 12, 1, 0, 0, 0, DateTimeKind.Utc);

        modelBuilder.Entity<Role>(entity =>
        {
            entity.ToTable("Roles");
            entity.HasKey(role => role.Id);
            entity.Property(role => role.Name).HasMaxLength(30).IsRequired();
            entity.HasIndex(role => role.Name).IsUnique();
            entity.HasData(
                new Role { Id = 1, Name = "Admin" },
                new Role { Id = 2, Name = "Player" });
        });

        modelBuilder.Entity<Account>(entity =>
        {
            entity.ToTable("Accounts");
            entity.HasKey(account => account.Id);
            entity.Property(account => account.Username).HasMaxLength(50).IsRequired();
            entity.HasIndex(account => account.Username).IsUnique();
            entity.Property(account => account.PasswordHash).HasMaxLength(255).IsRequired();
            entity.Property(account => account.AccountCode).HasMaxLength(20).IsRequired();
            entity.HasIndex(account => account.AccountCode).IsUnique();
            entity.Property(account => account.Balance).HasDefaultValue(0);
            entity.Property(account => account.CreatedAt).IsRequired();

            entity.HasOne(account => account.Role)
                .WithMany(role => role.Accounts)
                .HasForeignKey(account => account.RoleId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<CharacterClass>(entity =>
        {
            entity.ToTable("CharacterClasses");
            entity.HasKey(item => item.Id);
            entity.Property(item => item.Name).HasMaxLength(30).IsRequired();
            entity.HasIndex(item => item.Name).IsUnique();
            entity.HasData(
                new CharacterClass { Id = 1, Name = "Warrior", BaseHp = 150, BaseAttack = 12, BaseDefense = 10, HpPerLevel = 20, AttackPerLevel = 3, DefensePerLevel = 3 },
                new CharacterClass { Id = 2, Name = "Mage", BaseHp = 90, BaseAttack = 18, BaseDefense = 4, HpPerLevel = 10, AttackPerLevel = 5, DefensePerLevel = 1 },
                new CharacterClass { Id = 3, Name = "Archer", BaseHp = 110, BaseAttack = 15, BaseDefense = 6, HpPerLevel = 14, AttackPerLevel = 4, DefensePerLevel = 2 });
        });

        modelBuilder.Entity<Character>(entity =>
        {
            entity.ToTable("Characters");
            entity.HasKey(character => character.Id);
            entity.Property(character => character.Name).HasMaxLength(50).IsRequired();
            entity.Property(character => character.Level).HasDefaultValue(1);
            entity.Property(character => character.CreatedAt).IsRequired();

            entity.HasOne(character => character.Account)
                .WithMany(account => account.Characters)
                .HasForeignKey(character => character.AccountId)
                .OnDelete(DeleteBehavior.Cascade);

            entity.HasOne(character => character.Class)
                .WithMany(item => item.Characters)
                .HasForeignKey(character => character.ClassId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<TopupPackage>(entity =>
        {
            entity.ToTable("TopupPackages");
            entity.HasKey(item => item.Id);
            entity.Property(item => item.Name).HasMaxLength(50).IsRequired();
            entity.HasData(
                new TopupPackage { Id = 1, Name = "Gói Đồng", Price = 20000, Xu = 200, BonusXu = 0, IsActive = true },
                new TopupPackage { Id = 2, Name = "Gói Bạc", Price = 50000, Xu = 500, BonusXu = 25, IsActive = true },
                new TopupPackage { Id = 3, Name = "Gói Vàng", Price = 100000, Xu = 1000, BonusXu = 100, IsActive = true },
                new TopupPackage { Id = 4, Name = "Gói Kim Cương", Price = 200000, Xu = 2000, BonusXu = 300, IsActive = true });
        });

        modelBuilder.Entity<TopupOrder>(entity =>
        {
            entity.ToTable("TopupOrders");
            entity.HasKey(order => order.Id);
            entity.Property(order => order.TransferContent).HasMaxLength(20).IsRequired();
            entity.Property(order => order.Status)
                .HasConversion<string>()
                .HasMaxLength(20)
                .IsRequired();
            entity.Property(order => order.Note).HasMaxLength(255);
            entity.Property(order => order.CreatedAt).HasRequiredTime();
            entity.Property(order => order.CreatedAt).IsRequired();
            entity.Property(order => order.ProcessedAt).IsRequired(false);

            entity.HasOne(order => order.Account)
                .WithMany(account => account.TopupOrders)
                .HasForeignKey(order => order.AccountId)
                .OnDelete(DeleteBehavior.Cascade);

            entity.HasOne(order => order.Package)
                .WithMany(item => item.Orders)
                .HasForeignKey(order => order.PackageId)
                .OnDelete(DeleteBehavior.Restrict);

            entity.HasOne(order => order.ProcessedBy)
                .WithMany(account => account.ProcessedTopupOrders)
                .HasForeignKey(order => order.ProcessedById)
                .OnDelete(DeleteBehavior.Restrict);
        });
    }
}

internal static class TimeExtensions
{
    public static void HasRequiredTime(this Microsoft.EntityFrameworkCore.Metadata.Builders.PropertyBuilder<DateTime> builder)
    {
        builder.IsRequired();
    }
}
