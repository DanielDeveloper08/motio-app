using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

#pragma warning disable CA1814 // Prefer jagged arrays over multidimensional

namespace VehicleCare.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class MaintenanceTracking : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "MaintenanceTypes",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    Code = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    Name = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    Symbol = table.Column<string>(type: "character varying(80)", maxLength: 80, nullable: false),
                    SupportsOilDetails = table.Column<bool>(type: "boolean", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_MaintenanceTypes", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "MaintenanceRecords",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    VehicleId = table.Column<Guid>(type: "uuid", nullable: false),
                    MaintenanceTypeId = table.Column<Guid>(type: "uuid", nullable: false),
                    PerformedOn = table.Column<DateOnly>(type: "date", nullable: false),
                    Mileage = table.Column<int>(type: "integer", nullable: true),
                    Workshop = table.Column<string>(type: "character varying(160)", maxLength: 160, nullable: true),
                    Notes = table.Column<string>(type: "character varying(2000)", maxLength: 2000, nullable: true),
                    OilType = table.Column<string>(type: "character varying(80)", maxLength: 80, nullable: true),
                    OilBrand = table.Column<string>(type: "character varying(80)", maxLength: 80, nullable: true),
                    CreatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_MaintenanceRecords", x => x.Id);
                    table.ForeignKey(
                        name: "FK_MaintenanceRecords_MaintenanceTypes_MaintenanceTypeId",
                        column: x => x.MaintenanceTypeId,
                        principalTable: "MaintenanceTypes",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_MaintenanceRecords_Vehicles_VehicleId",
                        column: x => x.VehicleId,
                        principalTable: "Vehicles",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "Documents",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    VehicleId = table.Column<Guid>(type: "uuid", nullable: false),
                    MaintenanceRecordId = table.Column<Guid>(type: "uuid", nullable: true),
                    StorageKey = table.Column<string>(type: "character varying(300)", maxLength: 300, nullable: false),
                    FileName = table.Column<string>(type: "character varying(255)", maxLength: 255, nullable: false),
                    ContentType = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    Size = table.Column<long>(type: "bigint", nullable: false),
                    CreatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Documents", x => x.Id);
                    table.ForeignKey(
                        name: "FK_Documents_MaintenanceRecords_MaintenanceRecordId",
                        column: x => x.MaintenanceRecordId,
                        principalTable: "MaintenanceRecords",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_Documents_Vehicles_VehicleId",
                        column: x => x.VehicleId,
                        principalTable: "Vehicles",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "Expenses",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    MaintenanceRecordId = table.Column<Guid>(type: "uuid", nullable: false),
                    Amount = table.Column<decimal>(type: "numeric(18,2)", precision: 18, scale: 2, nullable: false),
                    Currency = table.Column<string>(type: "character varying(3)", maxLength: 3, nullable: false),
                    CreatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Expenses", x => x.Id);
                    table.CheckConstraint("CK_Expense_Nonnegative", "\"Amount\" >= 0");
                    table.ForeignKey(
                        name: "FK_Expenses_MaintenanceRecords_MaintenanceRecordId",
                        column: x => x.MaintenanceRecordId,
                        principalTable: "MaintenanceRecords",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "MaintenanceSchedules",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    VehicleId = table.Column<Guid>(type: "uuid", nullable: false),
                    MaintenanceTypeId = table.Column<Guid>(type: "uuid", nullable: false),
                    SourceRecordId = table.Column<Guid>(type: "uuid", nullable: true),
                    BaseMileage = table.Column<int>(type: "integer", nullable: true),
                    BaseDate = table.Column<DateOnly>(type: "date", nullable: false),
                    IntervalMileage = table.Column<int>(type: "integer", nullable: true),
                    IntervalMonths = table.Column<int>(type: "integer", nullable: true),
                    IsActive = table.Column<bool>(type: "boolean", nullable: false),
                    UpdatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_MaintenanceSchedules", x => x.Id);
                    table.CheckConstraint("CK_Schedule_Interval", "\"IntervalMileage\" IS NOT NULL OR \"IntervalMonths\" IS NOT NULL");
                    table.ForeignKey(
                        name: "FK_MaintenanceSchedules_MaintenanceRecords_SourceRecordId",
                        column: x => x.SourceRecordId,
                        principalTable: "MaintenanceRecords",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.SetNull);
                    table.ForeignKey(
                        name: "FK_MaintenanceSchedules_MaintenanceTypes_MaintenanceTypeId",
                        column: x => x.MaintenanceTypeId,
                        principalTable: "MaintenanceTypes",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_MaintenanceSchedules_Vehicles_VehicleId",
                        column: x => x.VehicleId,
                        principalTable: "Vehicles",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.InsertData(
                table: "MaintenanceTypes",
                columns: new[] { "Id", "Code", "Name", "SupportsOilDetails", "Symbol" },
                values: new object[,]
                {
                    { new Guid("42847bbc-630a-d9cb-1279-9809647fe057"), "battery", "Batería", false, "minus.plus.batteryblock.fill" },
                    { new Guid("4588d997-a336-175e-d5d8-e34f26b40f7d"), "tires", "Neumáticos", false, "tire" },
                    { new Guid("56d5e8db-fe6c-e485-e30d-6d02e75e014c"), "air-filter", "Filtro de aire", false, "air.purifier.fill" },
                    { new Guid("788f3518-adcd-2e4b-de07-645ea0e6bec2"), "general", "Mantenimiento general", false, "wrench.and.screwdriver.fill" },
                    { new Guid("9979dc5d-240d-9c98-f7a2-1d2caebf0f3f"), "brakes", "Frenos", false, "brakesignal" },
                    { new Guid("a4d04b28-1216-b424-fa54-3f46898fbf73"), "oil-filter", "Filtro de aceite", false, "cylinder.fill" },
                    { new Guid("b0e96cd2-abaf-ae0d-a09e-4d593ec29b1a"), "motorcycle-chain", "Cadena para motos", false, "link" },
                    { new Guid("b2c9d9fa-e4c2-b6e8-7980-f0b3f7cf90a6"), "transmission", "Transmisión", false, "gearshape.2.fill" },
                    { new Guid("b5ab6fbf-fe61-e0ef-ddb6-eca437641ca1"), "spark-plugs", "Bujías", false, "bolt.fill" },
                    { new Guid("bf203b9d-e79f-2cc0-48f9-968c06fe26c5"), "oil-change", "Cambio de aceite", true, "oilcan.fill" },
                    { new Guid("d898841b-3a5f-df9b-ea53-7a5dc7ddefd3"), "coolant", "Refrigerante", false, "thermometer.medium" },
                    { new Guid("f8f53d1b-1cf4-16a4-a309-ec7b5a6ecb92"), "other", "Otro", false, "ellipsis.circle.fill" }
                });

            migrationBuilder.CreateIndex(
                name: "IX_Documents_MaintenanceRecordId",
                table: "Documents",
                column: "MaintenanceRecordId");

            migrationBuilder.CreateIndex(
                name: "IX_Documents_VehicleId",
                table: "Documents",
                column: "VehicleId");

            migrationBuilder.CreateIndex(
                name: "IX_Expenses_MaintenanceRecordId",
                table: "Expenses",
                column: "MaintenanceRecordId",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_MaintenanceRecords_MaintenanceTypeId",
                table: "MaintenanceRecords",
                column: "MaintenanceTypeId");

            migrationBuilder.CreateIndex(
                name: "IX_MaintenanceRecords_VehicleId_PerformedOn",
                table: "MaintenanceRecords",
                columns: new[] { "VehicleId", "PerformedOn" });

            migrationBuilder.CreateIndex(
                name: "IX_MaintenanceSchedules_MaintenanceTypeId",
                table: "MaintenanceSchedules",
                column: "MaintenanceTypeId");

            migrationBuilder.CreateIndex(
                name: "IX_MaintenanceSchedules_SourceRecordId",
                table: "MaintenanceSchedules",
                column: "SourceRecordId");

            migrationBuilder.CreateIndex(
                name: "IX_MaintenanceSchedules_VehicleId_MaintenanceTypeId",
                table: "MaintenanceSchedules",
                columns: new[] { "VehicleId", "MaintenanceTypeId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_MaintenanceTypes_Code",
                table: "MaintenanceTypes",
                column: "Code",
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "Documents");

            migrationBuilder.DropTable(
                name: "Expenses");

            migrationBuilder.DropTable(
                name: "MaintenanceSchedules");

            migrationBuilder.DropTable(
                name: "MaintenanceRecords");

            migrationBuilder.DropTable(
                name: "MaintenanceTypes");
        }
    }
}
