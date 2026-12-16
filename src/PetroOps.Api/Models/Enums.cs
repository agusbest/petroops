namespace PetroOps.Api.Models;

public enum WellStatus
{
    Active,
    ShutIn,
    Abandoned
}

public enum LiftMethod
{
    NaturalFlow,
    Esp,
    GasLift,
    SuckerRodPump
}

public enum ReportStatus
{
    Draft,
    Submitted,
    Approved,
    Rejected
}

public enum DowntimeCategory
{
    PlannedMaintenance,
    EquipmentFailure,
    PowerFailure,
    WellIntervention,
    SurfaceFacility,
    Other
}

public static class Roles
{
    public const string Admin = "Admin";
    public const string Supervisor = "Supervisor";
    public const string Operator = "Operator";

    public static readonly string[] All = [Admin, Supervisor, Operator];
}
