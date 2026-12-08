using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace backend.Migrations
{
    /// <inheritdoc />
    public partial class AlignSchemaWithSql : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // PostgreSQL может отбросить лишние конечные пробелы при сужении varchar.
            // Прерываем миграцию до изменения схемы для любых слишком длинных значений.
            migrationBuilder.Sql("""
                DO $$
                BEGIN
                    IF EXISTS (SELECT FROM clients WHERE char_length(name) > 200)
                       OR EXISTS (SELECT FROM equipment WHERE char_length(name) > 200)
                       OR EXISTS (SELECT FROM users WHERE char_length(login) > 100
                           OR char_length(full_name) > 200 OR char_length(password_hash) > 256) THEN
                        RAISE EXCEPTION 'AlignSchemaWithSql: Client, equipment or user data exceeds the new column limits.';
                    END IF;
                END $$;
                """);

            migrationBuilder.RenameIndex(
                name: "IX_support_tickets_created_by_user_id",
                table: "support_tickets",
                newName: "support_tickets_created_by_user_id_idx");

            migrationBuilder.RenameIndex(
                name: "IX_support_tickets_assignee_user_id",
                table: "support_tickets",
                newName: "support_tickets_assignee_user_id_idx");

            migrationBuilder.RenameIndex(
                name: "IX_equipment_client_id",
                table: "equipment",
                newName: "equipment_client_id_idx");

            migrationBuilder.AlterColumn<string>(
                name: "password_hash",
                table: "users",
                type: "character varying(256)",
                maxLength: 256,
                nullable: false,
                oldClrType: typeof(string),
                oldType: "text");

            migrationBuilder.AlterColumn<string>(
                name: "login",
                table: "users",
                type: "character varying(100)",
                maxLength: 100,
                nullable: false,
                oldClrType: typeof(string),
                oldType: "text");

            migrationBuilder.AlterColumn<string>(
                name: "full_name",
                table: "users",
                type: "character varying(200)",
                maxLength: 200,
                nullable: false,
                oldClrType: typeof(string),
                oldType: "text");

            migrationBuilder.AlterColumn<string>(
                name: "name",
                table: "equipment",
                type: "character varying(200)",
                maxLength: 200,
                nullable: false,
                oldClrType: typeof(string),
                oldType: "text");

            migrationBuilder.AlterColumn<string>(
                name: "name",
                table: "clients",
                type: "character varying(200)",
                maxLength: 200,
                nullable: false,
                oldClrType: typeof(string),
                oldType: "text");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.RenameIndex(
                name: "support_tickets_created_by_user_id_idx",
                table: "support_tickets",
                newName: "IX_support_tickets_created_by_user_id");

            migrationBuilder.RenameIndex(
                name: "support_tickets_assignee_user_id_idx",
                table: "support_tickets",
                newName: "IX_support_tickets_assignee_user_id");

            migrationBuilder.RenameIndex(
                name: "equipment_client_id_idx",
                table: "equipment",
                newName: "IX_equipment_client_id");

            migrationBuilder.AlterColumn<string>(
                name: "password_hash",
                table: "users",
                type: "text",
                nullable: false,
                oldClrType: typeof(string),
                oldType: "character varying(256)",
                oldMaxLength: 256);

            migrationBuilder.AlterColumn<string>(
                name: "login",
                table: "users",
                type: "text",
                nullable: false,
                oldClrType: typeof(string),
                oldType: "character varying(100)",
                oldMaxLength: 100);

            migrationBuilder.AlterColumn<string>(
                name: "full_name",
                table: "users",
                type: "text",
                nullable: false,
                oldClrType: typeof(string),
                oldType: "character varying(200)",
                oldMaxLength: 200);

            migrationBuilder.AlterColumn<string>(
                name: "name",
                table: "equipment",
                type: "text",
                nullable: false,
                oldClrType: typeof(string),
                oldType: "character varying(200)",
                oldMaxLength: 200);

            migrationBuilder.AlterColumn<string>(
                name: "name",
                table: "clients",
                type: "text",
                nullable: false,
                oldClrType: typeof(string),
                oldType: "character varying(200)",
                oldMaxLength: 200);
        }
    }
}
