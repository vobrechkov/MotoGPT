namespace MotoGPT.Vehicles.Api.Features.Vehicles;

public class Vehicle
{
    // Identity
    public int Id { get; set; }
    public string Vin { get; set; } = string.Empty;
    public string LicensePlate { get; set; } = string.Empty;

    // Basic Info
    public int Year { get; set; }
    public string Make { get; set; } = string.Empty;  // Yamaha, Honda, Kawasaki, etc.
    public string Model { get; set; } = string.Empty; // MT-07, Ninja 400, etc.
    public VehicleCategory Category { get; set; }     // Sport, Cruiser, Touring, Adventure, Standard

    // Specifications
    public int EngineSize { get; set; }               // in CC (e.g., 649, 1000)
    public string FuelType { get; set; } = "Gasoline";
    public string Transmission { get; set; } = "Manual";
    public string Color { get; set; } = string.Empty;

    // Rental Info
    public decimal DailyRate { get; set; }
    public bool IsAvailable { get; set; } = true;
    public string? ImageUrl { get; set; }
    public string? Description { get; set; }

    // Location
    public string Location { get; set; } = string.Empty; // City/Branch
    public double? Latitude { get; set; }
    public double? Longitude { get; set; }

    // Audit
    public DateTime CreatedAt { get; set; }
    public DateTime? UpdatedAt { get; set; }

    // Navigation
    public ICollection<Reservations.Reservation> Reservations { get; set; } = new List<Reservations.Reservation>();
}

public enum VehicleCategory
{
    Sport,
    Cruiser,
    Touring,
    Adventure,
    Standard,
    Scooter
}
