namespace CarRent.Models;

public class Rental
{
    public int Id { get; set; }

    public int ReservationId { get; set; }
    public Reservation Reservation { get; set; }

    public int? EmployeeId { get; set; }
    public Employee Employee { get; set; }

    [Display(Name = "Contract number")]
    public string ContractNumber { get; set; }

    public int StartMileage { get; set; }
    public int? EndMileage { get; set; }

    [Column(TypeName = "decimal(18,2)")]
    public decimal Deposit { get; set; }

    [Column(TypeName = "decimal(18,2)")]
    public decimal TotalAmount { get; set; }

    public RentalStatus Status { get; set; } = RentalStatus.Created;
    public DateTime? PickupDate { get; set; }
    public DateTime? ReturnDate { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.Now;

    public ICollection<Payment> Payments { get; set; } = new List<Payment>();

    [NotMapped]
    public decimal Paid => Payments == null ? 0m : Payments.Sum(p => p.Amount);

    [NotMapped]
    public decimal Remaining => TotalAmount - Paid;
}
