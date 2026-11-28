namespace CarRent.Models;

public class DamageReport
{
    public int Id { get; set; }

    public int CarId { get; set; }
    public Car Car { get; set; }

    public int? RentalId { get; set; }
    public Rental Rental { get; set; }

    [Required]
    public string Description { get; set; }

    public string Severity { get; set; } = "Minor";
    public DateTime ReportedAt { get; set; } = DateTime.Now;
    public string ReportedBy { get; set; }
    public bool Resolved { get; set; }
}
