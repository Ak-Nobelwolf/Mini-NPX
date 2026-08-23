namespace MiniNpx.Domain.Enums;

public enum ProcessingStep
{
    Import = 0,
    Validation = 1,
    Normalization = 2,
    QcEvaluation = 3,
    Persistence = 4,
    Export = 5
}
