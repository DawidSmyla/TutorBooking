using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace TutorBooking.Mvc.Migrations
{
    public partial class AddCatalogManagementFields : Migration
    {
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "DisplayOrder",
                table: "Subjects",
                type: "int",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<bool>(
                name: "IsHidden",
                table: "Subjects",
                type: "tinyint(1)",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<int>(
                name: "DisplayOrder",
                table: "Tutors",
                type: "int",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<bool>(
                name: "IsHidden",
                table: "Tutors",
                type: "tinyint(1)",
                nullable: false,
                defaultValue: false);

            migrationBuilder.Sql("""
                UPDATE Subjects SET DisplayOrder = CASE Name
                    WHEN 'Fizyka' THEN 1
                    WHEN 'Matematyka' THEN 2
                    WHEN 'Język Angielski' THEN 3
                    WHEN 'Chemia' THEN 4
                    WHEN 'Biologia' THEN 5
                    WHEN 'Język Niemiecki' THEN 6
                    ELSE 99
                END;
            """);

            migrationBuilder.Sql("""
                UPDATE Tutors SET DisplayOrder = CASE FullName
                    WHEN 'Anna Kowalska' THEN 1
                    WHEN 'Michał Nowak' THEN 2
                    WHEN 'Ewa Zielińska' THEN 3
                    WHEN 'Thomas Becker' THEN 4
                    ELSE 99
                END;
            """);
        }

        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(name: "DisplayOrder", table: "Subjects");
            migrationBuilder.DropColumn(name: "IsHidden", table: "Subjects");
            migrationBuilder.DropColumn(name: "DisplayOrder", table: "Tutors");
            migrationBuilder.DropColumn(name: "IsHidden", table: "Tutors");
        }
    }
}
