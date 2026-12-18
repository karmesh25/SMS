using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ABR.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class MakeDailyEntrySub2Optional : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AlterColumn<Guid>(
                name: "sub2_ledger_id",
                table: "daily_entries",
                type: "uuid",
                nullable: true,
                oldClrType: typeof(Guid),
                oldType: "uuid");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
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
        }
    }
}
