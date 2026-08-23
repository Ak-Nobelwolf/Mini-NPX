using MiniNpx.Application.DTOs;
using MiniNpx.Application.Services;
using MiniNpx.Infrastructure.Import;

namespace MiniNpx.Infrastructure.Tests;

public class CsvRunImporterTests
{
    private static string DataPath(params string[] parts) =>
        Path.Combine([AppContext.BaseDirectory, "data", ..parts]);

    private readonly CsvRunImporter _importer = new();
    private readonly RunDataValidator _validator = new();

    [Fact]
    public async Task ValidFixture_ParsesAllRows()
    {
        var result = await _importer.ParseAsync(DataPath("sample", "sample_run.csv"));

        Assert.False(result.HasStructuralErrors);
        Assert.Equal(6, result.Rows.Count);
        Assert.Equal("S001", result.Rows[0].SampleId);
        Assert.Equal(2, result.Rows[0].RowNumber); // header is row 1
    }

    [Fact]
    public async Task BadFixture_ParsesRows_AndValidatorFlagsAllExpectedCodes()
    {
        var parsed = await _importer.ParseAsync(DataPath("test-fixtures", "bad_run.csv"));
        var issues = _validator.Validate(parsed.Rows);

        var codes = issues.Select(i => i.Code).ToHashSet();

        // Fixture rows: empty SampleId; non-numeric RawValue; zero ExtensionControl;
        // negative PlateControl; missing ExtensionControl; duplicate pair.
        Assert.Contains("VAL-001", codes);
        Assert.Contains("VAL-002", codes);
        Assert.Contains("VAL-003", codes);
        Assert.Contains("QC-005", codes);
        Assert.True(issues.Count(i => i.Severity == IssueSeverity.Error) >= 6);
    }

    [Fact]
    public async Task MissingColumn_IsStructuralError_NotCrash()
    {
        var result = await _importer.ParseAsync(DataPath("test-fixtures", "missing_column.csv"));

        Assert.True(result.HasStructuralErrors);
        var issue = Assert.Single(result.StructuralIssues);
        Assert.Contains("RawValue", issue.Message);
    }

    [Fact]
    public async Task EmptyFile_IsStructuralError()
    {
        var path = Path.Combine(Path.GetTempPath(), $"mininpx_empty_{Guid.NewGuid():N}.csv");
        await File.WriteAllTextAsync(path, "");

        try
        {
            var result = await _importer.ParseAsync(path);

            Assert.True(result.HasStructuralErrors);
        }
        finally
        {
            File.Delete(path);
        }
    }

    [Fact]
    public async Task NonExistentFile_ThrowsFileNotFoundException()
    {
        await Assert.ThrowsAsync<FileNotFoundException>(
            () => _importer.ParseAsync(DataPath("nope.csv")));
    }
}
