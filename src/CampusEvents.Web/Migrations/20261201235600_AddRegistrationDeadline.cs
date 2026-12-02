using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace CampusEvents.Web.Migrations
{
    /// <inheritdoc />
    public partial class AddRegistrationDeadline : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<DateTime>(
                name: "RegistrationDeadline",
                table: "Events",
                type: "datetime2",
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "RegistrationDeadline",
                table: "Events");
        }
    }
}
