using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace TutorBooking.Mvc.Migrations
{
    public partial class AddCatalogDescriptions : Migration
    {
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "LongDescription",
                table: "Subjects",
                type: "varchar(1200)",
                maxLength: 1200,
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<string>(
                name: "LongBio",
                table: "Tutors",
                type: "varchar(1400)",
                maxLength: 1400,
                nullable: false,
                defaultValue: "");

            migrationBuilder.Sql("UPDATE Subjects SET LongDescription = Description WHERE LongDescription = '';");
            migrationBuilder.Sql("UPDATE Tutors SET LongBio = Bio WHERE LongBio = '';");
        }

        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(name: "LongDescription", table: "Subjects");
            migrationBuilder.DropColumn(name: "LongBio", table: "Tutors");
        }
    }
}
