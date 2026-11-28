namespace CarRent.Models;

public class Reservation
{
    public int Id { get; set; }

    public int CarId { get; set; }
    public Car Car { get; set; }

    public int CustomerId { get; set; }
    public Customer Customer { get; set; }

    [DataType(DataType.Date), Display(Name = "Start date")]
    public DateTime StartDate { get; set; }

    [DataType(DataType.Date), Display(Name = "End date")]
    public DateTime EndDate { get; set; }

    [Display(Name = "Pickup method")]
    public PickupMethod PickupMethod { get; set; }

    [Display(Name = "Delivery address")]
    public string DeliveryAddress { get; set; }

    public ReservationStatus Status { get; set; } = ReservationStatus.Pending;

    [Column(TypeName = "decimal(18,2)")]
    public decimal TotalPrice { get; set; }

    public DateTime CreatedAt { get; set; } = DateTime.Now;
    public string Notes { get; set; }
    public string RejectionReason { get; set; }

    public Rental Rental { get; set; }
    public Delivery Delivery { get; set; }

    [NotMapped]
    public int Days => Math.Max(1, (EndDate.Date - StartDate.Date).Days);
}
