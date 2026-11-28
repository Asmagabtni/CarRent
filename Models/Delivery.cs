namespace CarRent.Models;

public class Delivery
{
    public int Id { get; set; }

    public int ReservationId { get; set; }
    public Reservation Reservation { get; set; }

    public string Address { get; set; }
    public DeliveryStatus Status { get; set; } = DeliveryStatus.Requested;
    public string AssignedDriver { get; set; }
    public DateTime? ScheduledAt { get; set; }
    public DateTime? DeliveredAt { get; set; }
    public DateTime? CollectedAt { get; set; }

    [Column(TypeName = "decimal(18,2)")]
    public decimal Cost { get; set; }

    public string Notes { get; set; }

    public ICollection<Expense> Expenses { get; set; } = new List<Expense>();
}
