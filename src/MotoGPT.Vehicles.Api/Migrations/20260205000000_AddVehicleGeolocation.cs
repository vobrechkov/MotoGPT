using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace MotoGPT.Vehicles.Api.Migrations
{
    /// <inheritdoc />
    public partial class AddVehicleGeolocation : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<double>(
                name: "Latitude",
                table: "Vehicles",
                type: "double precision",
                nullable: true);

            migrationBuilder.AddColumn<double>(
                name: "Longitude",
                table: "Vehicles",
                type: "double precision",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_Vehicles_Latitude_Longitude",
                table: "Vehicles",
                columns: new[] { "Latitude", "Longitude" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_Vehicles_Latitude_Longitude",
                table: "Vehicles");

            migrationBuilder.DropColumn(
                name: "Latitude",
                table: "Vehicles");

            migrationBuilder.DropColumn(
                name: "Longitude",
                table: "Vehicles");
        }
    }
}
