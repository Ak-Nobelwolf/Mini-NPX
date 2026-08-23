using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace MiniNpx.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class InitialCreate : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "Assays",
                columns: table => new
                {
                    AssayId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    ProteinId = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    ProteinName = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Assays", x => x.AssayId);
                });

            migrationBuilder.CreateTable(
                name: "ProcessingRuns",
                columns: table => new
                {
                    RunId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    RunName = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    SourceFileName = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: false),
                    Status = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    ImportedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    ProcessedAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    RulesetVersion = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ProcessingRuns", x => x.RunId);
                });

            migrationBuilder.CreateTable(
                name: "QcRules",
                columns: table => new
                {
                    QcRuleId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    RuleCode = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    Version = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    Severity = table.Column<string>(type: "nvarchar(10)", maxLength: 10, nullable: false),
                    Threshold = table.Column<decimal>(type: "decimal(18,6)", nullable: true),
                    IsEnabled = table.Column<bool>(type: "bit", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_QcRules", x => x.QcRuleId);
                });

            migrationBuilder.CreateTable(
                name: "ProcessingEvents",
                columns: table => new
                {
                    EventId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    RunId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Timestamp = table.Column<DateTime>(type: "datetime2", nullable: false),
                    Step = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    Status = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    Message = table.Column<string>(type: "nvarchar(2000)", maxLength: 2000, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ProcessingEvents", x => x.EventId);
                    table.ForeignKey(
                        name: "FK_ProcessingEvents_ProcessingRuns_RunId",
                        column: x => x.RunId,
                        principalTable: "ProcessingRuns",
                        principalColumn: "RunId",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "Samples",
                columns: table => new
                {
                    SampleId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    RunId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    ExternalId = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    SampleType = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Samples", x => x.SampleId);
                    table.ForeignKey(
                        name: "FK_Samples_ProcessingRuns_RunId",
                        column: x => x.RunId,
                        principalTable: "ProcessingRuns",
                        principalColumn: "RunId",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "Measurements",
                columns: table => new
                {
                    MeasurementId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    RunId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    SampleId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    AssayId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    RawValue = table.Column<decimal>(type: "decimal(18,6)", nullable: false),
                    ExtensionControlValue = table.Column<decimal>(type: "decimal(18,6)", nullable: false),
                    PlateControlValue = table.Column<decimal>(type: "decimal(18,6)", nullable: false),
                    NormalizedValue = table.Column<decimal>(type: "decimal(18,6)", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Measurements", x => x.MeasurementId);
                    table.ForeignKey(
                        name: "FK_Measurements_Assays_AssayId",
                        column: x => x.AssayId,
                        principalTable: "Assays",
                        principalColumn: "AssayId");
                    table.ForeignKey(
                        name: "FK_Measurements_Samples_SampleId",
                        column: x => x.SampleId,
                        principalTable: "Samples",
                        principalColumn: "SampleId");
                });

            migrationBuilder.CreateTable(
                name: "QcResults",
                columns: table => new
                {
                    QcResultId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    RunId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    MeasurementId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    RuleId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Status = table.Column<string>(type: "nvarchar(10)", maxLength: 10, nullable: false),
                    ObservedValue = table.Column<decimal>(type: "decimal(18,6)", nullable: true),
                    Message = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_QcResults", x => x.QcResultId);
                    table.ForeignKey(
                        name: "FK_QcResults_Measurements_MeasurementId",
                        column: x => x.MeasurementId,
                        principalTable: "Measurements",
                        principalColumn: "MeasurementId");
                    table.ForeignKey(
                        name: "FK_QcResults_ProcessingRuns_RunId",
                        column: x => x.RunId,
                        principalTable: "ProcessingRuns",
                        principalColumn: "RunId",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_QcResults_QcRules_RuleId",
                        column: x => x.RuleId,
                        principalTable: "QcRules",
                        principalColumn: "QcRuleId");
                });

            migrationBuilder.CreateIndex(
                name: "IX_Assays_ProteinId",
                table: "Assays",
                column: "ProteinId",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Measurements_AssayId",
                table: "Measurements",
                column: "AssayId");

            migrationBuilder.CreateIndex(
                name: "IX_Measurements_RunId_SampleId_AssayId",
                table: "Measurements",
                columns: new[] { "RunId", "SampleId", "AssayId" });

            migrationBuilder.CreateIndex(
                name: "IX_Measurements_SampleId",
                table: "Measurements",
                column: "SampleId");

            migrationBuilder.CreateIndex(
                name: "IX_ProcessingEvents_RunId_Timestamp",
                table: "ProcessingEvents",
                columns: new[] { "RunId", "Timestamp" });

            migrationBuilder.CreateIndex(
                name: "IX_ProcessingRuns_RunName_ImportedAt",
                table: "ProcessingRuns",
                columns: new[] { "RunName", "ImportedAt" });

            migrationBuilder.CreateIndex(
                name: "IX_QcResults_MeasurementId",
                table: "QcResults",
                column: "MeasurementId");

            migrationBuilder.CreateIndex(
                name: "IX_QcResults_RuleId",
                table: "QcResults",
                column: "RuleId");

            migrationBuilder.CreateIndex(
                name: "IX_QcResults_RunId_Status",
                table: "QcResults",
                columns: new[] { "RunId", "Status" });

            migrationBuilder.CreateIndex(
                name: "IX_QcRules_RuleCode_Version",
                table: "QcRules",
                columns: new[] { "RuleCode", "Version" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Samples_RunId_ExternalId",
                table: "Samples",
                columns: new[] { "RunId", "ExternalId" },
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "ProcessingEvents");

            migrationBuilder.DropTable(
                name: "QcResults");

            migrationBuilder.DropTable(
                name: "Measurements");

            migrationBuilder.DropTable(
                name: "QcRules");

            migrationBuilder.DropTable(
                name: "Assays");

            migrationBuilder.DropTable(
                name: "Samples");

            migrationBuilder.DropTable(
                name: "ProcessingRuns");
        }
    }
}
