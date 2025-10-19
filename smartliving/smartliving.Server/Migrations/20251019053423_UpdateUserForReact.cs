using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace smartliving.Migrations
{
    /// <inheritdoc />
    public partial class UpdateUserForReact : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "Users",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Name = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    Email = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    PasswordHash = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    HouseholdSize = table.Column<int>(type: "int", nullable: false),
                    Children = table.Column<int>(type: "int", nullable: false),
                    SchoolNeeds = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    Income = table.Column<int>(type: "int", nullable: false),
                    Education = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    Gender = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    Race = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    PrioritySafety = table.Column<int>(type: "int", nullable: false),
                    PriorityWalkability = table.Column<int>(type: "int", nullable: false),
                    PriorityFamilyFriendly = table.Column<int>(type: "int", nullable: false),
                    PriorityNightlife = table.Column<int>(type: "int", nullable: false),
                    PriorityQuiet = table.Column<int>(type: "int", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Users", x => x.Id);
                });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "Users");
        }
    }
}
