using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace IT15_HotelSafe.Migrations
{
    /// <inheritdoc />
    public partial class AddEquipmentPriceRanges : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "EquipmentPriceRanges",
                columns: table => new
                {
                    PriceRangeID = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Category = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    EquipmentType = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    Brand = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    MinPrice = table.Column<decimal>(type: "decimal(18,2)", nullable: false),
                    MaxPrice = table.Column<decimal>(type: "decimal(18,2)", nullable: false),
                    Currency = table.Column<string>(type: "nvarchar(10)", maxLength: 10, nullable: false),
                    Condition = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    Source = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: true),
                    Notes = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    LastUpdated = table.Column<DateTime>(type: "datetime2", nullable: false),
                    UpdatedBy = table.Column<int>(type: "int", nullable: true),
                    IsActive = table.Column<bool>(type: "bit", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_EquipmentPriceRanges", x => x.PriceRangeID);
                    table.CheckConstraint("CK_EquipmentPriceRanges_PriceRange", "[MinPrice] <= [MaxPrice]");
                    table.ForeignKey(
                        name: "FK_EquipmentPriceRanges_Users_UpdatedBy",
                        column: x => x.UpdatedBy,
                        principalTable: "Users",
                        principalColumn: "UserID",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_EquipmentPriceRanges_Category",
                table: "EquipmentPriceRanges",
                column: "Category");

            migrationBuilder.CreateIndex(
                name: "IX_EquipmentPriceRanges_EquipmentType",
                table: "EquipmentPriceRanges",
                column: "EquipmentType");

            migrationBuilder.CreateIndex(
                name: "IX_EquipmentPriceRanges_UpdatedBy",
                table: "EquipmentPriceRanges",
                column: "UpdatedBy");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "EquipmentPriceRanges");
        }
    }
}
