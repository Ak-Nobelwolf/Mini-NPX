using MiniNpx.Application.DTOs;
using MiniNpx.Application.Services;

namespace MiniNpx.Application.Tests;

public class RunDataValidatorTests
{
    private static AssayRowDto Row(
        string sampleId = "S001",
        string proteinId = "P001",
        string raw = "1200",
        string ext = "1000",
        string plate = "1050",
        int rowNumber = 2,
        string? sampleType = "SAMPLE",
        string? proteinName = "IL6",
        string runId = "RUN-001") => new()
    {
        RowNumber = rowNumber,
        RunId = runId,
        SampleId = sampleId,
        SampleType = sampleType!,
        ProteinId = proteinId,
        ProteinName = proteinName!,
        RawValue = raw,
        ExtensionControl = ext,
        PlateControl = plate
    };

    private readonly RunDataValidator _sut = new();

    [Fact]
    public void MissingSampleId_ShouldFailValidation()
    {
        var issues = _sut.Validate([Row(sampleId: "")]);

        var issue = Assert.Single(issues);
        Assert.Equal("VAL-001", issue.Code);
        Assert.Equal(IssueSeverity.Error, issue.Severity);
        Assert.Equal("SampleId", issue.Field);
    }

    [Fact]
    public void NonNumericRawValue_ShouldFailValidation()
    {
        var issues = _sut.Validate([Row(raw: "not-a-number")]);

        var issue = Assert.Single(issues);
        Assert.Equal("VAL-002", issue.Code);
        Assert.Equal("RawValue", issue.Field);
    }

    [Fact]
    public void ControlValueOfZero_ShouldFailValidation()
    {
        var issues = _sut.Validate([Row(ext: "0")]);

        var issue = Assert.Single(issues);
        Assert.Equal("VAL-003", issue.Code);
        Assert.Equal("ExtensionControl", issue.Field);
    }

    [Fact]
    public void NegativePlateControl_ShouldFailValidation()
    {
        var issues = _sut.Validate([Row(plate: "-5")]);

        var issue = Assert.Single(issues);
        Assert.Equal("VAL-003", issue.Code);
        Assert.Equal("PlateControl", issue.Field);
    }

    [Fact]
    public void ZeroRawValue_IsAllowed()
    {
        // RawValue is a measurement, not a control: zero/negative raw is not
        // rejected by VAL-003 by design.
        var issues = _sut.Validate([Row(raw: "0")]);

        Assert.Empty(issues);
    }

    [Fact]
    public void DuplicateSampleAssay_ShouldFailValidation()
    {
        var issues = _sut.Validate([Row(), Row(rowNumber: 3)]);

        var issue = Assert.Single(issues);
        Assert.Equal("QC-005", issue.Code);
        Assert.Contains("S001/P001", issue.Message);
    }

    [Fact]
    public void CleanRows_ProduceNoIssues()
    {
        var issues = _sut.Validate([Row(), Row(sampleId: "S002", rowNumber: 3)]);

        Assert.Empty(issues);
    }

    [Fact]
    public void MultipleMissingFields_AreEachReported()
    {
        var issues = _sut.Validate([Row(sampleId: "", proteinName: "")]);

        Assert.Equal(2, issues.Count(i => i.Code == "VAL-001"));
    }
}
