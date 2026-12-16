using System.ComponentModel.DataAnnotations;

namespace PetroOps.Api.DTOs;

public class RunAllocationRequest
{
    [Range(1, int.MaxValue)]
    public int FieldId { get; set; }

    [Required]
    public DateOnly? ProductionDate { get; set; }

    [Range(0, 10000000)]
    public decimal MeteredOilBbl { get; set; }
}

public record AllocationLineResponse(
    int WellId,
    string WellCode,
    decimal TheoreticalOilBbl,
    decimal AllocatedOilBbl);

public record AllocationResponse(
    int Id,
    int FieldId,
    string FieldName,
    DateOnly ProductionDate,
    decimal MeteredOilBbl,
    decimal TheoreticalOilBbl,
    decimal AllocationFactor,
    bool WithinTolerance,
    string CalculatedBy,
    DateTime CalculatedAt,
    IReadOnlyList<AllocationLineResponse> Lines);
