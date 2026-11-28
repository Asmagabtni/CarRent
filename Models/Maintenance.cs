namespace CarRent.Models;

public class Maintenance
{
    public int Id { get; set; }

    [Display(Name = "Car")]
    public int CarId { get; set; }
    public Car Car { get; set; }

    public MaintenanceType Type { get; set; }

    [Required]
    public string Description { get; set; }

    public string Garage { get; set; }

    public MaintenanceStatus Status { get; set; } = MaintenanceStatus.Pending;
    public DateTime StartDate { get; set; } = DateTime.Now;
    public DateTime? EndDate { get; set; }

    [Column(TypeName = "decimal(18,2)")]
    public decimal Cost { get; set; }

    [Display(Name = "Invoice number")]
    public string InvoiceNumber { get; set; }

    public ICollection<Expense> Expenses { get; set; } = new List<Expense>();
}
