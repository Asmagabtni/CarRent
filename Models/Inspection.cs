namespace CarRent.Models;

public class Inspection
{
    public int Id { get; set; }

    public int CarId { get; set; }
    public Car Car { get; set; }

    public int? RentalId { get; set; }
    public Rental Rental { get; set; }

    public int Mileage { get; set; }
    public string FuelLevel { get; set; }
    public InspectionResult Result { get; set; }
    public string Notes { get; set; }
    public DateTime InspectedAt { get; set; } = DateTime.Now;
    public string InspectedBy { get; set; }
}
