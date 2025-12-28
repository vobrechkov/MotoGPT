using Microsoft.EntityFrameworkCore;
using MotoGPT.Vehicles.Api.Features.Vehicles;
using MotoGPT.Vehicles.Api.Features.Reservations;

namespace MotoGPT.Vehicles.Api.Infrastructure.Data;

public class VehiclesDbContext(DbContextOptions<VehiclesDbContext> options)
    : DbContext(options)
{
    public DbSet<Vehicle> Vehicles => Set<Vehicle>();
    public DbSet<Reservation> Reservations => Set<Reservation>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(VehiclesDbContext).Assembly);
    }
}
