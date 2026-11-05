using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Clubs.Data.Migrations
{
    /// <inheritdoc />
    public partial class InitialClubs : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.EnsureSchema(
                name: "clubs");

            migrationBuilder.CreateTable(
                name: "club",
                schema: "clubs",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    name = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    normalized_name = table.Column<string>(type: "character varying(256)", maxLength: 256, nullable: false, collation: "C"),
                    is_active = table.Column<bool>(type: "boolean", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_club", x => x.id);
                    table.CheckConstraint("ck_club_id_nonzero", "id <> '00000000-0000-0000-0000-000000000000'::uuid");
                    table.CheckConstraint("ck_club_name_nonblank", "length(btrim(name)) > 0");
                    table.CheckConstraint("ck_club_normalized_name_nonblank", "length(btrim(normalized_name)) > 0");
                });

            migrationBuilder.CreateIndex(
                name: "ux_club_normalized_name",
                schema: "clubs",
                table: "club",
                column: "normalized_name",
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "club",
                schema: "clubs");
        }
    }
}
