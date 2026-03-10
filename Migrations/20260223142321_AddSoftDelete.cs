using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace IT15_HotelSafe.Migrations
{
    /// <inheritdoc />
    public partial class AddSoftDelete : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "DeletedBy",
                table: "Maintenance",
                type: "int",
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "DeletedDate",
                table: "Maintenance",
                type: "datetime2",
                nullable: true);

            migrationBuilder.AddColumn<bool>(
                name: "IsDeleted",
                table: "Maintenance",
                type: "bit",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<int>(
                name: "DeletedBy",
                table: "Inspections",
                type: "int",
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "DeletedDate",
                table: "Inspections",
                type: "datetime2",
                nullable: true);

            migrationBuilder.AddColumn<bool>(
                name: "IsDeleted",
                table: "Inspections",
                type: "bit",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<int>(
                name: "DeletedBy",
                table: "Incidents",
                type: "int",
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "DeletedDate",
                table: "Incidents",
                type: "datetime2",
                nullable: true);

            migrationBuilder.AddColumn<bool>(
                name: "IsDeleted",
                table: "Incidents",
                type: "bit",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<int>(
                name: "DeletedBy",
                table: "Equipment",
                type: "int",
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "DeletedDate",
                table: "Equipment",
                type: "datetime2",
                nullable: true);

            migrationBuilder.AddColumn<bool>(
                name: "IsDeleted",
                table: "Equipment",
                type: "bit",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<int>(
                name: "DeletedBy",
                table: "Compliance",
                type: "int",
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "DeletedDate",
                table: "Compliance",
                type: "datetime2",
                nullable: true);

            migrationBuilder.AddColumn<bool>(
                name: "IsDeleted",
                table: "Compliance",
                type: "bit",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<int>(
                name: "DeletedBy",
                table: "Certificates",
                type: "int",
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "DeletedDate",
                table: "Certificates",
                type: "datetime2",
                nullable: true);

            migrationBuilder.AddColumn<bool>(
                name: "IsDeleted",
                table: "Certificates",
                type: "bit",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<int>(
                name: "DeletedBy",
                table: "Audit",
                type: "int",
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "DeletedDate",
                table: "Audit",
                type: "datetime2",
                nullable: true);

            migrationBuilder.AddColumn<bool>(
                name: "IsDeleted",
                table: "Audit",
                type: "bit",
                nullable: false,
                defaultValue: false);

            migrationBuilder.CreateIndex(
                name: "IX_Maintenance_DeletedBy",
                table: "Maintenance",
                column: "DeletedBy");

            migrationBuilder.CreateIndex(
                name: "IX_Inspections_DeletedBy",
                table: "Inspections",
                column: "DeletedBy");

            migrationBuilder.CreateIndex(
                name: "IX_Incidents_DeletedBy",
                table: "Incidents",
                column: "DeletedBy");

            migrationBuilder.CreateIndex(
                name: "IX_Equipment_DeletedBy",
                table: "Equipment",
                column: "DeletedBy");

            migrationBuilder.CreateIndex(
                name: "IX_Compliance_DeletedBy",
                table: "Compliance",
                column: "DeletedBy");

            migrationBuilder.CreateIndex(
                name: "IX_Certificates_DeletedBy",
                table: "Certificates",
                column: "DeletedBy");

            migrationBuilder.CreateIndex(
                name: "IX_Audit_DeletedBy",
                table: "Audit",
                column: "DeletedBy");

            migrationBuilder.AddForeignKey(
                name: "FK_Audit_Users_DeletedBy",
                table: "Audit",
                column: "DeletedBy",
                principalTable: "Users",
                principalColumn: "UserID",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_Certificates_Users_DeletedBy",
                table: "Certificates",
                column: "DeletedBy",
                principalTable: "Users",
                principalColumn: "UserID",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_Compliance_Users_DeletedBy",
                table: "Compliance",
                column: "DeletedBy",
                principalTable: "Users",
                principalColumn: "UserID",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_Equipment_Users_DeletedBy",
                table: "Equipment",
                column: "DeletedBy",
                principalTable: "Users",
                principalColumn: "UserID",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_Incidents_Users_DeletedBy",
                table: "Incidents",
                column: "DeletedBy",
                principalTable: "Users",
                principalColumn: "UserID",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_Inspections_Users_DeletedBy",
                table: "Inspections",
                column: "DeletedBy",
                principalTable: "Users",
                principalColumn: "UserID",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_Maintenance_Users_DeletedBy",
                table: "Maintenance",
                column: "DeletedBy",
                principalTable: "Users",
                principalColumn: "UserID",
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Audit_Users_DeletedBy",
                table: "Audit");

            migrationBuilder.DropForeignKey(
                name: "FK_Certificates_Users_DeletedBy",
                table: "Certificates");

            migrationBuilder.DropForeignKey(
                name: "FK_Compliance_Users_DeletedBy",
                table: "Compliance");

            migrationBuilder.DropForeignKey(
                name: "FK_Equipment_Users_DeletedBy",
                table: "Equipment");

            migrationBuilder.DropForeignKey(
                name: "FK_Incidents_Users_DeletedBy",
                table: "Incidents");

            migrationBuilder.DropForeignKey(
                name: "FK_Inspections_Users_DeletedBy",
                table: "Inspections");

            migrationBuilder.DropForeignKey(
                name: "FK_Maintenance_Users_DeletedBy",
                table: "Maintenance");

            migrationBuilder.DropIndex(
                name: "IX_Maintenance_DeletedBy",
                table: "Maintenance");

            migrationBuilder.DropIndex(
                name: "IX_Inspections_DeletedBy",
                table: "Inspections");

            migrationBuilder.DropIndex(
                name: "IX_Incidents_DeletedBy",
                table: "Incidents");

            migrationBuilder.DropIndex(
                name: "IX_Equipment_DeletedBy",
                table: "Equipment");

            migrationBuilder.DropIndex(
                name: "IX_Compliance_DeletedBy",
                table: "Compliance");

            migrationBuilder.DropIndex(
                name: "IX_Certificates_DeletedBy",
                table: "Certificates");

            migrationBuilder.DropIndex(
                name: "IX_Audit_DeletedBy",
                table: "Audit");

            migrationBuilder.DropColumn(
                name: "DeletedBy",
                table: "Maintenance");

            migrationBuilder.DropColumn(
                name: "DeletedDate",
                table: "Maintenance");

            migrationBuilder.DropColumn(
                name: "IsDeleted",
                table: "Maintenance");

            migrationBuilder.DropColumn(
                name: "DeletedBy",
                table: "Inspections");

            migrationBuilder.DropColumn(
                name: "DeletedDate",
                table: "Inspections");

            migrationBuilder.DropColumn(
                name: "IsDeleted",
                table: "Inspections");

            migrationBuilder.DropColumn(
                name: "DeletedBy",
                table: "Incidents");

            migrationBuilder.DropColumn(
                name: "DeletedDate",
                table: "Incidents");

            migrationBuilder.DropColumn(
                name: "IsDeleted",
                table: "Incidents");

            migrationBuilder.DropColumn(
                name: "DeletedBy",
                table: "Equipment");

            migrationBuilder.DropColumn(
                name: "DeletedDate",
                table: "Equipment");

            migrationBuilder.DropColumn(
                name: "IsDeleted",
                table: "Equipment");

            migrationBuilder.DropColumn(
                name: "DeletedBy",
                table: "Compliance");

            migrationBuilder.DropColumn(
                name: "DeletedDate",
                table: "Compliance");

            migrationBuilder.DropColumn(
                name: "IsDeleted",
                table: "Compliance");

            migrationBuilder.DropColumn(
                name: "DeletedBy",
                table: "Certificates");

            migrationBuilder.DropColumn(
                name: "DeletedDate",
                table: "Certificates");

            migrationBuilder.DropColumn(
                name: "IsDeleted",
                table: "Certificates");

            migrationBuilder.DropColumn(
                name: "DeletedBy",
                table: "Audit");

            migrationBuilder.DropColumn(
                name: "DeletedDate",
                table: "Audit");

            migrationBuilder.DropColumn(
                name: "IsDeleted",
                table: "Audit");
        }
    }
}
