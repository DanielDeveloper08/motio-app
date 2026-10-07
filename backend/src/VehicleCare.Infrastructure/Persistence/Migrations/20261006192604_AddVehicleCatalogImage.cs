using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace VehicleCare.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddVehicleCatalogImage : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "VehicleCatalogImages",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    NormalizedKey = table.Column<string>(type: "character varying(280)", maxLength: 280, nullable: false),
                    Make = table.Column<string>(type: "character varying(80)", maxLength: 80, nullable: false),
                    Model = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    Year = table.Column<int>(type: "integer", nullable: false),
                    Trim = table.Column<string>(type: "character varying(80)", maxLength: 80, nullable: true),
                    ImageUrl = table.Column<string>(type: "character varying(1000)", maxLength: 1000, nullable: false),
                    Provider = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    ProviderReference = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: true),
                    RetrievedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    LastValidatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    CreatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    UpdatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_VehicleCatalogImages", x => x.Id);
                    table.CheckConstraint("CK_VehicleCatalogImage_Year", "\"Year\" >= 1886");
                });

            migrationBuilder.CreateIndex(
                name: "IX_VehicleCatalogImages_Make_Model_Year_Trim",
                table: "VehicleCatalogImages",
                columns: new[] { "Make", "Model", "Year", "Trim" });

            migrationBuilder.CreateIndex(
                name: "IX_VehicleCatalogImages_NormalizedKey",
                table: "VehicleCatalogImages",
                column: "NormalizedKey",
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "VehicleCatalogImages");
        }
    }
}
