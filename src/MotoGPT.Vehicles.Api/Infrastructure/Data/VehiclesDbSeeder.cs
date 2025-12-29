using Microsoft.EntityFrameworkCore;
using MotoGPT.Vehicles.Api.Features.Vehicles;

namespace MotoGPT.Vehicles.Api.Infrastructure.Data;

public static class VehiclesDbSeeder
{
    public static async Task SeedAsync(
        VehiclesDbContext context, CancellationToken cancellationToken = default)
    {
        if (await context.Vehicles.AnyAsync(cancellationToken))
            return; // Already seeded

        var vehicles = new List<Vehicle>
        {
            // Sport Bikes
            new()
            {
                Vin = "JYARN24E08A000001",
                Year = 2024,
                Make = "Yamaha",
                Model = "YZF-R9",
                Category = VehicleCategory.Sport,
                EngineSize = 890,
                DailyRate = 175.00m,
                LicensePlate = "SPORT-001",
                Color = "Racing Blue",
                Location = "San Jose, CA",
                Latitude = 37.338208,
                Longitude = -121.886329,
                Description = "Premium sport bike with 890cc CP3 engine",
                IsAvailable = true,
                CreatedAt = DateTime.UtcNow
            },
            new()
            {
                Vin = "JKBZXNC138A000001",
                Year = 2024,
                Make = "Kawasaki",
                Model = "Ninja 400",
                Category = VehicleCategory.Sport,
                EngineSize = 399,
                DailyRate = 110.00m,
                LicensePlate = "SPORT-002",
                Color = "Lime Green",
                Location = "San Jose, CA",
                Latitude = 37.338208,
                Longitude = -121.886329,
                Description = "Entry-level sport bike, perfect for beginners",
                IsAvailable = true,
                CreatedAt = DateTime.UtcNow
            },

            // Cruisers
            new()
            {
                Vin = "1HD1KRM11PB000001",
                Year = 2024,
                Make = "Harley-Davidson",
                Model = "Street Bob 114",
                Category = VehicleCategory.Cruiser,
                EngineSize = 1868,
                DailyRate = 135.00m,
                LicensePlate = "CRUIS-001",
                Color = "Vivid Black",
                Location = "San Francisco, CA",
                Latitude = 37.7749,
                Longitude = -122.4194,
                Description = "Classic American cruiser with Milwaukee-Eight 114 engine",
                IsAvailable = true,
                CreatedAt = DateTime.UtcNow
            },
            new()
            {
                Vin = "5SAAK4CT4PG000001",
                Year = 2024,
                Make = "Indian",
                Model = "Scout",
                Category = VehicleCategory.Cruiser,
                EngineSize = 1133,
                DailyRate = 145.00m,
                LicensePlate = "CRUIS-002",
                Color = "Thunder Black",
                Location = "San Francisco, CA",
                Latitude = 37.7749,
                Longitude = -122.4194,
                Description = "Modern cruiser with legendary Indian styling",
                IsAvailable = true,
                CreatedAt = DateTime.UtcNow
            },

            // Touring
            new()
            {
                Vin = "WB10A1108PZ000001",
                Year = 2024,
                Make = "BMW",
                Model = "R 1250 GS",
                Category = VehicleCategory.Touring,
                EngineSize = 1254,
                DailyRate = 220.00m,
                LicensePlate = "TOUR-001",
                Color = "Alpine White",
                Location = "Los Angeles, CA",
                Latitude = 34.052235,
                Longitude = -118.243683,
                Description = "Premium adventure touring bike with ShiftCam technology",
                IsAvailable = true,
                CreatedAt = DateTime.UtcNow
            },

            // Adventure
            new()
            {
                Vin = "JKAKLEE15PA000001",
                Year = 2024,
                Make = "Kawasaki",
                Model = "Versys 650",
                Category = VehicleCategory.Adventure,
                EngineSize = 649,
                DailyRate = 105.00m,
                LicensePlate = "ADV-001",
                Color = "Metallic Spark Black",
                Location = "Oakland, CA",
                Latitude = 37.8044,
                Longitude = -122.2712,
                Description = "Versatile adventure bike for mixed terrain",
                IsAvailable = true,
                CreatedAt = DateTime.UtcNow
            },

            // Standard
            new()
            {
                Vin = "JYARN37E0PA000001",
                Year = 2024,
                Make = "Yamaha",
                Model = "MT-07",
                Category = VehicleCategory.Standard,
                EngineSize = 689,
                DailyRate = 95.00m,
                LicensePlate = "STD-001",
                Color = "Ice Fluo",
                Location = "San Jose, CA",
                Latitude = 37.338208,
                Longitude = -121.886329,
                Description = "Lightweight naked bike with torquey CP2 engine",
                IsAvailable = true,
                CreatedAt = DateTime.UtcNow
            },
            new()
            {
                Vin = "MLHRE2140P5000001",
                Year = 2024,
                Make = "Royal Enfield",
                Model = "Interceptor 650",
                Category = VehicleCategory.Standard,
                EngineSize = 648,
                DailyRate = 80.00m,
                LicensePlate = "STD-002",
                Color = "Ventura Storm",
                Location = "Oakland, CA",
                Latitude = 37.8044,
                Longitude = -122.2712,
                Description = "Retro standard bike with parallel twin engine",
                IsAvailable = true,
                CreatedAt = DateTime.UtcNow
            },

            // Scooter
            new()
            {
                Vin = "MLHJC51S0P5000001",
                Year = 2024,
                Make = "Honda",
                Model = "PCX160",
                Category = VehicleCategory.Scooter,
                EngineSize = 156,
                DailyRate = 70.00m,
                LicensePlate = "SCOOT-001",
                Color = "Pearl Stallion Brown",
                Location = "San Jose, CA",
                Latitude = 37.338208,
                Longitude = -121.886329,
                Description = "Premium scooter with excellent fuel economy",
                IsAvailable = true,
                CreatedAt = DateTime.UtcNow
            }
        };

        await context.Vehicles.AddRangeAsync(vehicles, cancellationToken);
        await context.SaveChangesAsync(cancellationToken);
    }
}
