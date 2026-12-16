using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc;
using PetroOps.Api.DTOs;
using PetroOps.Api.Services;

namespace PetroOps.Api.Controllers;

[ApiController]
[Route("api/dashboard")]
public class DashboardController(DashboardService service) : ControllerBase
{
    [HttpGet]
    public Task<DashboardResponse> Get(
        int? fieldId, DateOnly? from, DateOnly? to, CancellationToken ct) =>
        service.GetAsync(fieldId, from, to, ct);

    [HttpGet("rate-drops")]
    public Task<List<RateDrop>> GetRateDrops(
        CancellationToken ct,
        int? fieldId = null,
        [Range(1, 100)] decimal thresholdPercent = 15) =>
        service.GetRateDropsAsync(fieldId, thresholdPercent, ct);
}
