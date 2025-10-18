using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace smartliving.Data.GeoMigrations
{
    /// <inheritdoc />
    public partial class InitGeo : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AlterDatabase()
                .Annotation("Npgsql:PostgresExtension:postgis", ",,");

            migrationBuilder.CreateTable(
                name: "Features",
                columns: table => new
                {
                    Geoid = table.Column<string>(type: "text", nullable: false),
                    SafetyScore = table.Column<double>(type: "double precision", nullable: false),
                    WalkScore = table.Column<double>(type: "double precision", nullable: false),
                    EnvironmentScore = table.Column<double>(type: "double precision", nullable: false),
                    Demographics = table.Column<double>(type: "double precision", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Features", x => x.Geoid);
                });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "Features");
        }
    }
}
