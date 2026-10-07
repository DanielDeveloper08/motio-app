using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace VehicleCare.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddColorToVehicleCatalogImage : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_VehicleCatalogImages_Make_Model_Year_Trim",
                table: "VehicleCatalogImages");

            migrationBuilder.AlterColumn<string>(
                name: "NormalizedKey",
                table: "VehicleCatalogImages",
                type: "character varying(350)",
                maxLength: 350,
                nullable: false,
                oldClrType: typeof(string),
                oldType: "character varying(280)",
                oldMaxLength: 280);

            migrationBuilder.AddColumn<string>(
                name: "Color",
                table: "VehicleCatalogImages",
                type: "character varying(50)",
                maxLength: 50,
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_VehicleCatalogImages_Make_Model_Year_Trim_Color",
                table: "VehicleCatalogImages",
                columns: new[] { "Make", "Model", "Year", "Trim", "Color" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_VehicleCatalogImages_Make_Model_Year_Trim_Color",
                table: "VehicleCatalogImages");

            migrationBuilder.DropColumn(
                name: "Color",
                table: "VehicleCatalogImages");

            migrationBuilder.AlterColumn<string>(
                name: "NormalizedKey",
                table: "VehicleCatalogImages",
                type: "character varying(280)",
                maxLength: 280,
                nullable: false,
                oldClrType: typeof(string),
                oldType: "character varying(350)",
                oldMaxLength: 350);

            migrationBuilder.CreateIndex(
                name: "IX_VehicleCatalogImages_Make_Model_Year_Trim",
                table: "VehicleCatalogImages",
                columns: new[] { "Make", "Model", "Year", "Trim" });
        }
    }
}
