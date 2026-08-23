using MiniNpx.Domain.Enums;

namespace MiniNpx.Application.DTOs;

/// <summary>
/// Shared filter/paging shape for the Results Explorer and QC Review screens.
/// Null filters mean "any".
/// </summary>
public record ResultQuery(
    Guid RunId,
    string? SampleText = null,
    string? ProteinText = null,
    QcStatus? Status = null,
    int Skip = 0,
    int Take = 200)
{
    public int EffectiveTake => Math.Clamp(Take, 1, 1000);
}
