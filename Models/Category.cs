namespace CarRent.Models;

public class Category
{
    public int Id { get; set; }

    [Required, StringLength(60)]
    public string Name { get; set; }

    public string Description { get; set; }

    public ICollection<Car> Cars { get; set; } = new List<Car>();
}
