using System.ComponentModel.DataAnnotations;
using PetroOps.Api.Models;

namespace PetroOps.Api.DTOs;

public record FieldResponse(int Id, string Code, string Name, string Location, int WellCount);

public record WellResponse(
    int Id,
    int FieldId,
    string FieldName,
    string Code,
    LiftMethod LiftMethod,
    WellStatus Status,
    DateOnly OnStreamDate,
    decimal PotentialOilBopd);

public class SaveWellRequest
{
    [Range(1, int.MaxValue)]
    public int FieldId { get; set; }

    [Required, StringLength(30)]
    public string Code { get; set; } = string.Empty;

    [EnumDataType(typeof(LiftMethod))]
    public LiftMethod LiftMethod { get; set; }

    [EnumDataType(typeof(WellStatus))]
    public WellStatus Status { get; set; }

    [Required]
    public DateOnly? OnStreamDate { get; set; }

    [Range(0, 100000)]
    public decimal PotentialOilBopd { get; set; }
}
