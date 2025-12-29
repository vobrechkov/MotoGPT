using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using MotoGPT.Vehicles.Api.Features.Vehicles;

namespace MotoGPT.Vehicles.Api.Infrastructure.Data.Configurations;

public class VehicleConfiguration : IEntityTypeConfiguration<Vehicle>
{
    public void Configure(EntityTypeBuilder<Vehicle> builder)
    {
        builder.HasKey(v => v.Id);

        builder.Property(v => v.Vin)
            .IsRequired()
            .HasMaxLength(17);

        builder.Property(v => v.LicensePlate)
            .IsRequired()
            .HasMaxLength(20);

        builder.Property(v => v.Make)
            .IsRequired()
            .HasMaxLength(50);

        builder.Property(v => v.Model)
            .IsRequired()
            .HasMaxLength(100);

        builder.Property(v => v.DailyRate)
            .HasPrecision(10, 2);

        builder.Property(v => v.Category)
            .HasConversion<string>();

        builder.Property(v => v.FuelType)
            .HasMaxLength(50);

        builder.Property(v => v.Transmission)
            .HasMaxLength(50);

        builder.Property(v => v.Color)
            .HasMaxLength(50);

        builder.Property(v => v.Location)
            .HasMaxLength(100);

        builder.Property(v => v.Latitude);
        builder.Property(v => v.Longitude);

        builder.HasIndex(v => v.Vin)
            .IsUnique();

        builder.HasIndex(v => v.Category);

        builder.HasIndex(v => v.IsAvailable);

        builder.HasIndex(v => new { v.Latitude, v.Longitude });
    }
}
