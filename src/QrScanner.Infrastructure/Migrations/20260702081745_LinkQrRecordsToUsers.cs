using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace QrScanner.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class LinkQrRecordsToUsers : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "OwnerUserId",
                table: "QrRecords",
                type: "integer",
                nullable: true);

            migrationBuilder.Sql("""
                UPDATE "QrRecords" AS q
                SET "OwnerUserId" = u."Id"
                FROM "Users" AS u
                WHERE u."Username" = q."OwnerUsername";
                """);

            migrationBuilder.Sql("""
                UPDATE "QrRecords"
                SET "OwnerUserId" = (SELECT "Id" FROM "Users" ORDER BY "Id" LIMIT 1)
                WHERE "OwnerUserId" IS NULL;
                """);

            migrationBuilder.AlterColumn<int>(
                name: "OwnerUserId",
                table: "QrRecords",
                type: "integer",
                nullable: false,
                oldClrType: typeof(int),
                oldType: "integer",
                oldNullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_QrRecords_OwnerUserId",
                table: "QrRecords",
                column: "OwnerUserId");

            migrationBuilder.AddForeignKey(
                name: "FK_QrRecords_Users_OwnerUserId",
                table: "QrRecords",
                column: "OwnerUserId",
                principalTable: "Users",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_QrRecords_Users_OwnerUserId",
                table: "QrRecords");

            migrationBuilder.DropIndex(
                name: "IX_QrRecords_OwnerUserId",
                table: "QrRecords");

            migrationBuilder.DropColumn(
                name: "OwnerUserId",
                table: "QrRecords");
        }
    }
}
