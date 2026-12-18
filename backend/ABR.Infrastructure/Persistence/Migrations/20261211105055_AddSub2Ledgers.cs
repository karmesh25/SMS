using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ABR.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddSub2Ledgers : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "sub2_ledgers",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false, defaultValueSql: "gen_random_uuid()"),
                    sub_ledger_id = table.Column<Guid>(type: "uuid", nullable: false),
                    ledger_name = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    created_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    updated_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_sub2_ledgers", x => x.id);
                    table.ForeignKey(
                        name: "FK_sub2_ledgers_sub_ledgers_sub_ledger_id",
                        column: x => x.sub_ledger_id,
                        principalTable: "sub_ledgers",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_sub2_ledgers_sub_ledger_id_ledger_name",
                table: "sub2_ledgers",
                columns: new[] { "sub_ledger_id", "ledger_name" });

            migrationBuilder.Sql("""
                INSERT INTO sub2_ledgers (id, sub_ledger_id, ledger_name, created_at, updated_at)
                SELECT gen_random_uuid(), s.id, 'General', NOW(), NOW()
                FROM sub_ledgers s
                WHERE NOT EXISTS (
                    SELECT 1 FROM sub2_ledgers s2
                    WHERE s2.sub_ledger_id = s.id AND s2.ledger_name = 'General'
                );
                """);

            migrationBuilder.AddColumn<Guid>(
                name: "sub2_ledger_id",
                table: "daily_entries",
                type: "uuid",
                nullable: true);

            migrationBuilder.Sql("""
                UPDATE daily_entries de
                SET sub2_ledger_id = s2.id
                FROM sub2_ledgers s2
                WHERE s2.sub_ledger_id = de.sub_ledger_id
                  AND s2.ledger_name = 'General'
                  AND de.sub2_ledger_id IS NULL;
                """);

            migrationBuilder.AlterColumn<Guid>(
                name: "sub2_ledger_id",
                table: "daily_entries",
                type: "uuid",
                nullable: false,
                oldClrType: typeof(Guid),
                oldType: "uuid",
                oldNullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_daily_entries_sub2_ledger_id",
                table: "daily_entries",
                column: "sub2_ledger_id");

            migrationBuilder.AddForeignKey(
                name: "FK_daily_entries_sub2_ledgers_sub2_ledger_id",
                table: "daily_entries",
                column: "sub2_ledger_id",
                principalTable: "sub2_ledgers",
                principalColumn: "id",
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_daily_entries_sub2_ledgers_sub2_ledger_id",
                table: "daily_entries");

            migrationBuilder.DropTable(
                name: "sub2_ledgers");

            migrationBuilder.DropIndex(
                name: "IX_daily_entries_sub2_ledger_id",
                table: "daily_entries");

            migrationBuilder.DropColumn(
                name: "sub2_ledger_id",
                table: "daily_entries");
        }
    }
}
