using Microsoft.EntityFrameworkCore;
using tp4.Models;

namespace tp4.Data;

public class RentalDbContext : DbContext
{
    public RentalDbContext(DbContextOptions<RentalDbContext> options)
        : base(options)
    {
    }

    public DbSet<Customer> Customers => Set<Customer>();
    public DbSet<Rental> Rentals => Set<Rental>();
    public DbSet<MembershipType> MembershipTypes => Set<MembershipType>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.HasDefaultSchema("rental");

        modelBuilder.Entity<Customer>()
            .HasOne(customer => customer.MembershipType)
            .WithMany()
            .HasForeignKey(customer => customer.MembershipTypeId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
