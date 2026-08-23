using System.Globalization;
using CsvHelper;
using MiniNpx.Application.DTOs;
using MiniNpx.Application.Interfaces;

namespace MiniNpx.Infrastructure.Import;

/// <summary>
/// Reads an assay run CSV into raw string rows. All fields are read as strings
/// so that malformed numeric input is caught by validation, not by the parser.
/// </summary>
public class CsvRunImporter : IFileImporter
{
    private static readonly string[] RequiredColumns =
    [
        "RunId", "SampleId", "SampleType", "ProteinId",
        "ProteinName", "RawValue", "ExtensionControl", "PlateControl"
    ];

    public async Task<ParsedImport> ParseAsync(string filePath, CancellationToken ct = default)
    {
        if (!File.Exists(filePath))
        {
            throw new FileNotFoundException($"Import file not found: {filePath}", filePath);
        }

        await using var stream = new FileStream(
            filePath, FileMode.Open, FileAccess.Read, FileShare.Read,
            bufferSize: 4096, useAsync: true);
        using var reader = new StreamReader(stream);
        using var csv = new CsvParser(reader, CultureInfo.InvariantCulture);

        if (!await csv.ReadAsync())
        {
            return new ParsedImport
            {
                FileName = Path.GetFileName(filePath),
                StructuralIssues =
                [
                    new ValidationIssue(IssueSeverity.Error, "VAL-001", null, null,
                        "The file is empty (no header row).")
                ]
            };
        }

        var header = csv.Record!;
        var columnIndex = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
        for (var i = 0; i < header.Length; i++)
        {
            if (!columnIndex.TryAdd(header[i], i))
            {
                return new ParsedImport
                {
                    FileName = Path.GetFileName(filePath),
                    StructuralIssues =
                    [
                        new ValidationIssue(IssueSeverity.Error, "VAL-001", 1, header[i],
                            $"Duplicate column '{header[i]}' in header row.")
                    ]
                };
            }
        }

        var missing = RequiredColumns
            .Where(c => !columnIndex.ContainsKey(c))
            .ToList();

        if (missing.Count > 0)
        {
            return new ParsedImport
            {
                FileName = Path.GetFileName(filePath),
                StructuralIssues =
                [
                    new ValidationIssue(IssueSeverity.Error, "VAL-001", 1, string.Join(", ", missing),
                        $"Missing required column(s): {string.Join(", ", missing)}.")
                ]
            };
        }

        var rows = new List<AssayRowDto>();
        var issues = new List<ValidationIssue>();
        var rowNumber = 1;

        while (await csv.ReadAsync())
        {
            rowNumber++;
            var record = csv.Record;

            if (record is null || record.All(string.IsNullOrWhiteSpace))
            {
                continue; // tolerate blank lines
            }

            if (record.Length != header.Length)
            {
                issues.Add(new ValidationIssue(
                    IssueSeverity.Error, "VAL-001", rowNumber, null,
                    $"Row has {record.Length} field(s); expected {header.Length}."));
                continue;
            }

            rows.Add(new AssayRowDto
            {
                RowNumber = rowNumber,
                RunId = record[columnIndex["RunId"]],
                SampleId = record[columnIndex["SampleId"]],
                SampleType = record[columnIndex["SampleType"]],
                ProteinId = record[columnIndex["ProteinId"]],
                ProteinName = record[columnIndex["ProteinName"]],
                RawValue = record[columnIndex["RawValue"]],
                ExtensionControl = record[columnIndex["ExtensionControl"]],
                PlateControl = record[columnIndex["PlateControl"]]
            });
        }

        return new ParsedImport
        {
            FileName = Path.GetFileName(filePath),
            Rows = rows,
            StructuralIssues = issues
        };
    }
}
