using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using MotoGPT.Vehicles.Api.Features.Reservations;

namespace MotoGPT.Vehicles.Api.Infrastructure.Data.Configurations;

public class ReservationConfiguration : IEntityTypeConfiguration<Reservation>
{
    public void Configure(EntityTypeBuilder<Reservation> builder)
    {
        builder.HasKey(r => r.Id);

        builder.Property(r => r.CustomerName)
            .IsRequired()
            .HasMaxLength(100);

        builder.Property(r => r.CustomerEmail)
            .IsRequired()
            .HasMaxLength(200);

        builder.Property(r => r.CustomerPhone)
            .IsRequired()
            .HasMaxLength(20);

        builder.Property(r => r.TotalCost)
            .HasPrecision(10, 2);

        builder.Property(r => r.Status)
            .HasConversion<string>();

        builder.HasOne(r => r.Vehicle)
            .WithMany(v => v.Reservations)
            .HasForeignKey(r => r.VehicleId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasIndex(r => r.VehicleId);

        builder.HasIndex(r => r.Status);
    }
}
