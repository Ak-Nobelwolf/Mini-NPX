using MiniNpx.Domain.Entities;
using MiniNpx.Domain.Enums;

namespace MiniNpx.Domain.Tests;

public class ProcessingRunStatusTests
{
    private static ProcessingRun NewRun() => new()
    {
        RunName = "Test Run",
        SourceFileName = "test.csv",
        RulesetVersion = "v1"
    };

    [Fact]
    public void NewRun_StartsAsImported()
    {
        Assert.Equal(RunStatus.Imported, NewRun().Status);
    }

    [Fact]
    public void HappyPath_Imported_To_Completed_Succeeds()
    {
        var run = NewRun();

        run.TransitionTo(RunStatus.Validated);
        run.TransitionTo(RunStatus.Processed);
        run.TransitionTo(RunStatus.Completed);

        Assert.Equal(RunStatus.Completed, run.Status);
    }

    [Fact]
    public void Processed_CanGoTo_QcFailed()
    {
        var run = NewRun();
        run.TransitionTo(RunStatus.Validated);
        run.TransitionTo(RunStatus.Processed);

        run.TransitionTo(RunStatus.QcFailed);

        Assert.Equal(RunStatus.QcFailed, run.Status);
    }

    [Theory]
    [InlineData(RunStatus.Completed, RunStatus.Imported)]
    [InlineData(RunStatus.QcFailed, RunStatus.Validated)]
    [InlineData(RunStatus.Imported, RunStatus.Processed)]
    [InlineData(RunStatus.Completed, RunStatus.QcFailed)]
    public void IllegalTransitions_AreRejected(RunStatus from, RunStatus to)
    {
        var run = NewRun();

        // Drive the run into the 'from' state via legal paths where reachable.
        if (from is RunStatus.Completed or RunStatus.QcFailed)
        {
            run.TransitionTo(RunStatus.Validated);
            run.TransitionTo(RunStatus.Processed);
            if (from == RunStatus.QcFailed)
            {
                run.TransitionTo(RunStatus.QcFailed);
            }
            else
            {
                run.TransitionTo(RunStatus.Completed);
            }
        }

        Assert.False(run.CanTransitionTo(to));
        Assert.Throws<InvalidOperationException>(() => run.TransitionTo(to));
        Assert.Equal(from, run.Status);
    }

    [Fact]
    public void EntityIds_AreNonEmptyByDefault()
    {
        Assert.NotEqual(Guid.Empty, new Sample().SampleId);
        Assert.NotEqual(Guid.Empty, new Assay().AssayId);
        Assert.NotEqual(Guid.Empty, new Measurement().MeasurementId);
        Assert.NotEqual(Guid.Empty, new QcRule().QcRuleId);
        Assert.NotEqual(Guid.Empty, new QcResult().QcResultId);
        Assert.NotEqual(Guid.Empty, new ProcessingEvent().EventId);
    }
}
