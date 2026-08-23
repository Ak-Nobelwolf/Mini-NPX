using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace MiniNpx.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddRunMeasurementsNav : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddForeignKey(
                name: "FK_Measurements_ProcessingRuns_RunId",
                table: "Measurements",
                column: "RunId",
                principalTable: "ProcessingRuns",
                principalColumn: "RunId",
                onDelete: ReferentialAction.Cascade);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Measurements_ProcessingRuns_RunId",
                table: "Measurements");
        }
    }
}
