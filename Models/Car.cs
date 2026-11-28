namespace CarRent.Models;

public class Car
{
    public int Id { get; set; }

    [Required, StringLength(50)]
    public string Brand { get; set; }

    [Required, StringLength(50)]
    public string Model { get; set; }

    [Range(1990, 2100)]
    public int Year { get; set; }

    [Required, StringLength(20), Display(Name = "Plate number")]
    public string PlateNumber { get; set; }

    public string Color { get; set; }

    [Range(1, 50)]
    public int Seats { get; set; } = 5;

    public string Transmission { get; set; } = "Manual";
    public string Fuel { get; set; } = "Petrol";

    [Range(1, 100000), Column(TypeName = "decimal(18,2)"), Display(Name = "Daily price (TND)")]
    public decimal DailyPrice { get; set; }

    [Range(0, 2000000)]
    public int Mileage { get; set; }

    [Display(Name = "Image URL")]
    public string ImageUrl { get; set; }

    public string Description { get; set; }

    public CarStatus Status { get; set; } = CarStatus.Available;

    [Display(Name = "Category")]
    public int CategoryId { get; set; }
    public Category Category { get; set; }

    public ICollection<Reservation> Reservations { get; set; } = new List<Reservation>();
    public ICollection<Maintenance> Maintenances { get; set; } = new List<Maintenance>();

    [NotMapped]
    public string Name => Brand + " " + Model;
}
