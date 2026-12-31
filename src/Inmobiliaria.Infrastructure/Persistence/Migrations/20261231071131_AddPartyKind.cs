using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Inmobiliaria.Infrastructure.Persistence.Migrations
{
    /// <summary>
    /// personas-juridicas design D1, D2. A party becomes a person or a company: its kind and business name, both names nullable, and
    /// a check that each kind holds its own fields and no other. Every existing row becomes a person through the column's default,
    /// which stays so the previous version can still insert persons. No existing value changes.
    /// </summary>
    public partial class AddPartyKind : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AlterColumn<string>(
                name: "last_name",
                table: "parties",
                type: "text",
                nullable: true,
                oldClrType: typeof(string),
                oldType: "text");

            migrationBuilder.AlterColumn<string>(
                name: "first_name",
                table: "parties",
                type: "text",
                nullable: true,
                oldClrType: typeof(string),
                oldType: "text");

            migrationBuilder.AddColumn<string>(
                name: "business_name",
                table: "parties",
                type: "text",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "kind",
                table: "parties",
                type: "character varying(16)",
                maxLength: 16,
                nullable: false,
                defaultValue: "Person");

            migrationBuilder.AddCheckConstraint(
                name: "ck_parties_kind",
                table: "parties",
                sql: "(kind = 'Person' AND first_name IS NOT NULL AND last_name IS NOT NULL AND business_name IS NULL) OR (kind = 'Company' AND business_name IS NOT NULL AND cuil IS NOT NULL AND first_name IS NULL AND last_name IS NULL AND dni IS NULL)");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            // A company has no first or last name, and none is invented for it: correct it to a person first.
            migrationBuilder.Sql("""
                DO $$
                BEGIN
                    IF EXISTS (SELECT 1 FROM parties WHERE kind = 'Company') THEN
                        RAISE EXCEPTION 'AddPartyKind cannot be rolled back: there are companies among the parties';
                    END IF;
                END;
                $$;
                """);

            migrationBuilder.DropCheckConstraint(
                name: "ck_parties_kind",
                table: "parties");

            migrationBuilder.DropColumn(
                name: "business_name",
                table: "parties");

            migrationBuilder.DropColumn(
                name: "kind",
                table: "parties");

            migrationBuilder.AlterColumn<string>(
                name: "last_name",
                table: "parties",
                type: "text",
                nullable: false,
                oldClrType: typeof(string),
                oldType: "text",
                oldNullable: true);

            migrationBuilder.AlterColumn<string>(
                name: "first_name",
                table: "parties",
                type: "text",
                nullable: false,
                oldClrType: typeof(string),
                oldType: "text",
                oldNullable: true);
        }
    }
}
