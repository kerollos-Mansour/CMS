using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Clinical_Management_System.Migrations
{
    /// <inheritdoc />
    public partial class Fee : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "ConsultationFee",
                table: "AspNetUsers");

            migrationBuilder.AddColumn<decimal>(
                name: "ConsultationFee",
                table: "Clinics",
                type: "decimal(18,2)",
                nullable: false,
                defaultValue: 0m);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "ConsultationFee",
                table: "Clinics");

            migrationBuilder.AddColumn<decimal>(
                name: "ConsultationFee",
                table: "AspNetUsers",
                type: "decimal(18,2)",
                nullable: true);
        }
    }
}
