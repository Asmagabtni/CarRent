namespace CarRent.Models;

public class Expense
{
    public int Id { get; set; }

    public ExpenseType Type { get; set; }

    [Range(0.01, 10000000), Column(TypeName = "decimal(18,2)")]
    public decimal Amount { get; set; }

    [DataType(DataType.Date)]
    public DateTime Date { get; set; } = DateTime.Today;

    [Required]
    public string Description { get; set; }

    [Display(Name = "Car")]
    public int? CarId { get; set; }
    public Car Car { get; set; }

    public int? MaintenanceId { get; set; }
    public Maintenance Maintenance { get; set; }

    public int? DeliveryId { get; set; }
    public Delivery Delivery { get; set; }
}
