using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Clinical_Management_System.Migrations
{
    /// <inheritdoc />
    public partial class sch : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "ConsultationDuration",
                table: "Clinics",
                type: "int",
                nullable: false,
                defaultValue: 0);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "ConsultationDuration",
                table: "Clinics");
        }
    }
}
