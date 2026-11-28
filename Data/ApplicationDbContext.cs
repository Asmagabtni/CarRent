using Microsoft.AspNetCore.Identity.EntityFrameworkCore;

namespace CarRent.Data;

public class ApplicationDbContext : IdentityDbContext<ApplicationUser>
{
    public ApplicationDbContext(DbContextOptions<ApplicationDbContext> options) : base(options) { }

    public DbSet<Customer> Customers { get; set; }
    public DbSet<Employee> Employees { get; set; }
    public DbSet<Category> Categories { get; set; }
    public DbSet<Car> Cars { get; set; }
    public DbSet<Reservation> Reservations { get; set; }
    public DbSet<Rental> Rentals { get; set; }
    public DbSet<Payment> Payments { get; set; }
    public DbSet<Maintenance> Maintenances { get; set; }
    public DbSet<Delivery> Deliveries { get; set; }
    public DbSet<Expense> Expenses { get; set; }
    public DbSet<DamageReport> DamageReports { get; set; }
    public DbSet<Inspection> Inspections { get; set; }

    protected override void OnModelCreating(ModelBuilder builder)
    {
        base.OnModelCreating(builder);

        // Relations 1 - 0..1
        builder.Entity<Rental>()
            .HasOne(r => r.Reservation).WithOne(r => r.Rental)
            .HasForeignKey<Rental>(r => r.ReservationId);

        builder.Entity<Delivery>()
            .HasOne(d => d.Reservation).WithOne(r => r.Delivery)
            .HasForeignKey<Delivery>(d => d.ReservationId);

        // Pas de suppression en cascade pour nos tables (évite les erreurs SQL Server "multiple cascade paths")
        var ourTypes = builder.Model.GetEntityTypes()
            .Where(e => e.ClrType.Namespace == "CarRent.Models");
        foreach (var fk in ourTypes.SelectMany(e => e.GetForeignKeys()))
        {
            fk.DeleteBehavior = DeleteBehavior.Restrict;
        }

        // Si on supprime un employé, ses contrats restent (EmployeeId devient NULL)
        builder.Entity<Rental>()
            .HasOne(r => r.Employee).WithMany(e => e.Rentals)
            .HasForeignKey(r => r.EmployeeId)
            .OnDelete(DeleteBehavior.SetNull);

        builder.Entity<Car>().HasIndex(c => c.PlateNumber).IsUnique();
        builder.Entity<Rental>().HasIndex(r => r.ContractNumber).IsUnique();
    }
}
