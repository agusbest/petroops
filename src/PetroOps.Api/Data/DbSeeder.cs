using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using PetroOps.Api.Common;
using PetroOps.Api.Domain;
using PetroOps.Api.Models;

namespace PetroOps.Api.Data;

/// <summary>Simulated data for demos. Field and well names are fictional.</summary>
public class DbSeeder(AppDbContext db, SiteClock clock, IConfiguration configuration)
{
    private const int DaysOfHistory = 45;

    public async Task SeedAsync()
    {
        if (await db.Users.AnyAsync())
            return;

        var password = configuration["Seed:DemoPassword"];

        if (string.IsNullOrWhiteSpace(password))
            throw new InvalidOperationException(
                "Seed:DemoPassword is required when Seed:Enabled is true.");

        var hasher = new PasswordHasher<User>();

        User NewUser(string username, string fullName, string role)
        {
            var user = new User { Username = username, FullName = fullName, Role = role };
            user.PasswordHash = hasher.HashPassword(user, password);
            return user;
        }

        var admin = NewUser("admin", "Demo Admin", Roles.Admin);
        var supervisor = NewUser("supervisor", "Demo Supervisor", Roles.Supervisor);
        var fieldOperator = NewUser("operator", "Demo Operator", Roles.Operator);
        db.Users.AddRange(admin, supervisor, fieldOperator);

        var today = clock.Today;
        var onStream = today.AddYears(-3);

        Well NewWell(string code, LiftMethod lift, decimal potential,
            WellStatus status = WellStatus.Active) => new()
            {
                Code = code,
                LiftMethod = lift,
                PotentialOilBopd = potential,
                Status = status,
                OnStreamDate = onStream
            };

        var fields = new List<Field>
        {
            new()
            {
                Code = "TBR", Name = "Tanjung Biru", Location = "Riau (simulated)",
                Wells =
                [
                    NewWell("TBR-001", LiftMethod.Esp, 420),
                    NewWell("TBR-002", LiftMethod.Esp, 365),
                    NewWell("TBR-003", LiftMethod.SuckerRodPump, 140),
                    NewWell("TBR-004", LiftMethod.GasLift, 280),
                    NewWell("TBR-005", LiftMethod.SuckerRodPump, 95),
                    NewWell("TBR-006", LiftMethod.SuckerRodPump, 60, WellStatus.ShutIn)
                ]
            },
            new()
            {
                Code = "KLT", Name = "Kalitirta", Location = "East Java (simulated)",
                Wells =
                [
                    NewWell("KLT-001", LiftMethod.NaturalFlow, 610),
                    NewWell("KLT-002", LiftMethod.GasLift, 330),
                    NewWell("KLT-003", LiftMethod.Esp, 455),
                    NewWell("KLT-004", LiftMethod.GasLift, 215)
                ]
            }
        };
        db.Fields.AddRange(fields);
        await db.SaveChangesAsync();

        // A fixed seed gives everyone the same demo data
        var random = new Random(2026);
        decimal Between(double min, double max) =>
            Math.Round((decimal)(min + random.NextDouble() * (max - min)), 2);

        var categories = Enum.GetValues<DowntimeCategory>();

        foreach (var field in fields)
        {
            var wells = field.Wells.Where(w => w.Status == WellStatus.Active).ToList();
            var baseWaterCut = wells.ToDictionary(w => w.Code, _ => Between(25, 70));

            for (var daysAgo = DaysOfHistory; daysAgo >= 1; daysAgo--)
            {
                var date = today.AddDays(-daysAgo);
                var dayReports = new List<ProductionReport>();

                foreach (var well in wells)
                {
                    // Yesterday: the last well of each field is still missing
                    if (daysAgo == 1 && well == wells[^1])
                        continue;

                    var downtime = random.NextDouble() < 0.14 ? Between(2, 12) : 0;
                    var waterCut = baseWaterCut[well.Code] + Between(-1.5, 1.5);
                    var performance = Between(0.93, 1.02);

                    // One well loses rate in the last days, so the dashboard has something to find
                    if (well.Code == "TBR-002" && daysAgo <= 4)
                        performance *= 0.68m;

                    var oil = well.PotentialOilBopd * performance * (24 - downtime) / 24;
                    var gross = Math.Round(oil / (1 - waterCut / 100), 2);
                    var split = ProductionCalculator.SplitLiquid(gross, waterCut);

                    var report = new ProductionReport
                    {
                        Well = well,
                        ReportDate = date,
                        HoursOnline = 24 - downtime,
                        GrossLiquidBbl = gross,
                        WaterCutPercent = waterCut,
                        OilBbl = split.OilBbl,
                        WaterBbl = split.WaterBbl,
                        GasMscf = Math.Round(split.OilBbl * Between(0.45, 0.6), 2),
                        TubingPressurePsi = Between(140, 260),
                        DeferredOilBbl = ProductionCalculator.DeferredOil(
                            well.PotentialOilBopd, downtime),
                        CreatedBy = fieldOperator,
                        CreatedById = fieldOperator.Id
                    };

                    if (downtime > 0)
                        report.DowntimeEvents.Add(new DowntimeEvent
                        {
                            Category = categories[random.Next(categories.Length)],
                            Hours = downtime,
                            DeferredOilBbl = report.DeferredOilBbl,
                            Description = "Simulated event"
                        });

                    var submittedAt = date.AddDays(1).ToDateTime(new TimeOnly(1, 0), DateTimeKind.Utc);
                    report.CreatedAt = submittedAt;
                    report.Submit(fieldOperator.Id, submittedAt);

                    if (daysAgo > 1)
                        report.Approve(supervisor.Id, submittedAt.AddHours(2));

                    dayReports.Add(report);
                }

                db.ProductionReports.AddRange(dayReports);

                // The two most recent days are left for the user to allocate
                if (daysAgo <= 2)
                    continue;

                var theoretical = dayReports
                    .Select(r => new WellVolume(r.Well.Id, r.OilBbl))
                    .ToList();
                var metered = Math.Round(theoretical.Sum(t => t.OilBbl) * Between(0.96, 1.01), 2);
                var result = AllocationCalculator.Allocate(metered, theoretical);

                db.FieldAllocations.Add(new FieldAllocation
                {
                    Field = field,
                    ProductionDate = date,
                    MeteredOilBbl = metered,
                    TheoreticalOilBbl = result.TheoreticalOilBbl,
                    AllocationFactor = result.Factor,
                    CalculatedBy = supervisor,
                    CalculatedAt = date.AddDays(1).ToDateTime(new TimeOnly(4, 0), DateTimeKind.Utc),
                    Lines = result.Lines.Select(l => new AllocationLine
                    {
                        WellId = l.WellId,
                        TheoreticalOilBbl = theoretical.Single(t => t.WellId == l.WellId).OilBbl,
                        AllocatedOilBbl = l.OilBbl
                    }).ToList()
                });
            }
        }

        await db.SaveChangesAsync();
    }
}
