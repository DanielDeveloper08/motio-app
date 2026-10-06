using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace VehicleCare.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class VehiclePhotoKey : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "PhotoKey",
                table: "Vehicles",
                type: "character varying(300)",
                maxLength: 300,
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "PhotoKey",
                table: "Vehicles");
        }
    }
}
