namespace CarRent.Data;

public static class DbInitializer
{
    public static async Task SeedAsync(IServiceProvider sp)
    {
        var db = sp.GetRequiredService<ApplicationDbContext>();
        await db.Database.EnsureCreatedAsync();

        var roleManager = sp.GetRequiredService<RoleManager<IdentityRole>>();
        foreach (var role in AppRoles.All)
        {
            if (!await roleManager.RoleExistsAsync(role))
                await roleManager.CreateAsync(new IdentityRole(role));
        }

        var um = sp.GetRequiredService<UserManager<ApplicationUser>>();

        await EnsureUser(um, "admin@carrent.com", "System Administrator", "Admin@123", AppRoles.Admin);

        var emp = await EnsureUser(um, "employee@carrent.com", "Sarra Employee", "Employee@123", AppRoles.Employee);
        if (!await db.Employees.AnyAsync(e => e.UserId == emp.Id))
            db.Employees.Add(new Employee { UserId = emp.Id, Position = "Rental Agent", HireDate = DateTime.Today.AddYears(-1), Salary = 1500 });

        var fleet = await EnsureUser(um, "fleet@carrent.com", "Karim Fleet", "Fleet@123", AppRoles.FleetManager);
        if (!await db.Employees.AnyAsync(e => e.UserId == fleet.Id))
            db.Employees.Add(new Employee { UserId = fleet.Id, Position = "Fleet Manager", HireDate = DateTime.Today.AddYears(-2), Salary = 1800 });

        var cust = await EnsureUser(um, "customer@carrent.com", "Ahmed Customer", "Customer@123", AppRoles.Customer);
        if (!await db.Customers.AnyAsync(c => c.UserId == cust.Id))
            db.Customers.Add(new Customer { UserId = cust.Id, Address = "Le Bardo, Tunis", LicenseNumber = "TN-123456" });

        await db.SaveChangesAsync();

        if (!await db.Categories.AnyAsync())
        {
            var economy = new Category { Name = "Economy", Description = "Small, cheap and efficient cars for the city." };
            var suv = new Category { Name = "SUV", Description = "Comfortable and spacious, perfect for family trips." };
            var luxury = new Category { Name = "Luxury", Description = "Premium cars for special occasions." };
            var van = new Category { Name = "Van", Description = "Large vehicles for groups and luggage." };
            db.Categories.AddRange(economy, suv, luxury, van);
            await db.SaveChangesAsync();

            db.Cars.AddRange(
                new Car { Brand = "Renault", Model = "Clio", Year = 2023, PlateNumber = "201 TUN 1001", Color = "White", Seats = 5, Transmission = "Manual", Fuel = "Petrol", DailyPrice = 90, Mileage = 12000, CategoryId = economy.Id, Description = "Reliable city car with low consumption." },
                new Car { Brand = "Peugeot", Model = "208", Year = 2024, PlateNumber = "201 TUN 1002", Color = "Blue", Seats = 5, Transmission = "Automatic", Fuel = "Petrol", DailyPrice = 105, Mileage = 8000, CategoryId = economy.Id, Description = "Modern, comfortable and easy to drive." },
                new Car { Brand = "Hyundai", Model = "Tucson", Year = 2023, PlateNumber = "201 TUN 2001", Color = "Grey", Seats = 5, Transmission = "Automatic", Fuel = "Diesel", DailyPrice = 190, Mileage = 21000, CategoryId = suv.Id, Description = "Spacious SUV with a big trunk." },
                new Car { Brand = "Kia", Model = "Sportage", Year = 2024, PlateNumber = "201 TUN 2002", Color = "Black", Seats = 5, Transmission = "Automatic", Fuel = "Diesel", DailyPrice = 200, Mileage = 9500, CategoryId = suv.Id, Description = "Stylish SUV, very comfortable on the highway." },
                new Car { Brand = "Mercedes", Model = "C-Class", Year = 2024, PlateNumber = "201 TUN 3001", Color = "Silver", Seats = 5, Transmission = "Automatic", Fuel = "Petrol", DailyPrice = 350, Mileage = 5000, CategoryId = luxury.Id, Description = "Elegant premium sedan." },
                new Car { Brand = "Volkswagen", Model = "Caddy", Year = 2022, PlateNumber = "201 TUN 4001", Color = "White", Seats = 7, Transmission = "Manual", Fuel = "Diesel", DailyPrice = 160, Mileage = 30000, CategoryId = van.Id, Description = "7 seats, ideal for groups." }
            );
            await db.SaveChangesAsync();
        }
    }

    private static async Task<ApplicationUser> EnsureUser(UserManager<ApplicationUser> um, string email, string fullName, string password, string role)
    {
        var user = await um.FindByEmailAsync(email);
        if (user == null)
        {
            user = new ApplicationUser
            {
                UserName = email,
                Email = email,
                FullName = fullName,
                EmailConfirmed = true,
                PhoneNumber = "20123456"
            };
            var result = await um.CreateAsync(user, password);
            if (!result.Succeeded)
                throw new Exception("Seed error: " + string.Join(", ", result.Errors.Select(e => e.Description)));
            await um.AddToRoleAsync(user, role);
        }
        return user;
    }
}
