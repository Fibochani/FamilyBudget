using FamilyBudget.Web.Models;
using Microsoft.EntityFrameworkCore;

namespace FamilyBudget.Web.Data;

public class FamilyBudgetContext : DbContext
{
    public FamilyBudgetContext(DbContextOptions<FamilyBudgetContext> options) : base(options) { }

    public DbSet<ApplicationUser> Users => Set<ApplicationUser>();
    public DbSet<Account> Accounts => Set<Account>();
    public DbSet<Category> Categories => Set<Category>();
    public DbSet<Transaction> Transactions => Set<Transaction>();
    public DbSet<Transfer> Transfers => Set<Transfer>();

    protected override void OnModelCreating(ModelBuilder b)
    {
        base.OnModelCreating(b);


        b.Entity<ApplicationUser>()
            .HasIndex(u => u.Username)
            .IsUnique();

        b.Entity<Account>()
            .HasIndex(a => new { a.UserId, a.Name })
            .IsUnique();

        b.Entity<Category>()
            .HasIndex(c => new { c.AccountId, c.Name, c.IsIncome })
            .IsUnique();


        b.Entity<Transaction>()
            .HasOne(t => t.Account)
            .WithMany(a => a.Transactions)
            .HasForeignKey(t => t.AccountId)
            .OnDelete(DeleteBehavior.Restrict);

        b.Entity<Transaction>()
            .HasOne(t => t.Category)
            .WithMany()
            .HasForeignKey(t => t.CategoryId)
            .OnDelete(DeleteBehavior.Restrict);


        b.Entity<Account>()
            .Property(a => a.InitialBalance)
            .HasPrecision(18, 2);

        b.Entity<Transaction>()
            .Property(t => t.Amount)
            .HasPrecision(18, 2);

        b.Entity<Transfer>()
            .Property(t => t.Amount)
            .HasPrecision(18, 2);
    }
}