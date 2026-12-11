using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

#pragma warning disable CA1814 // Prefer jagged arrays over multidimensional

namespace DispatchQueue.Data.Migrations;

/// <inheritdoc />
public partial class _20261211091751_InitialCreate : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.CreateTable(
            name: "Dispatchers",
            columns: table => new
            {
                Id = table.Column<string>(type: "TEXT", nullable: false),
                Name = table.Column<string>(type: "TEXT", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_Dispatchers", x => x.Id);
            });

        migrationBuilder.CreateTable(
            name: "Jobs",
            columns: table => new
            {
                Id = table.Column<string>(type: "TEXT", nullable: false),
                Title = table.Column<string>(type: "TEXT", nullable: false),
                OwnerId = table.Column<string>(type: "TEXT", nullable: true)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_Jobs", x => x.Id);
                table.ForeignKey(
                    name: "FK_Jobs_Dispatchers_OwnerId",
                    column: x => x.OwnerId,
                    principalTable: "Dispatchers",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.SetNull);
            });

        migrationBuilder.InsertData(
            table: "Dispatchers",
            columns: ["Id", "Name"],
            values: new object[,]
            {
                { "D1", "Alex" },
                { "D2", "Sam" }
            });

        migrationBuilder.InsertData(
            table: "Jobs",
            columns: ["Id", "OwnerId", "Title"],
            values: new object[,]
            {
                { "J101", null, "Replace loading bay scanner" },
                { "J102", null, "Inspect damaged pallet" },
                { "J103", null, "Verify outbound shipment" },
                { "J104", "D1", "Check dock door sensor" }
            });

        migrationBuilder.CreateIndex(
            name: "IX_Jobs_OwnerId",
            table: "Jobs",
            column: "OwnerId");
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable(
            name: "Jobs");

        migrationBuilder.DropTable(
            name: "Dispatchers");
    }
}
