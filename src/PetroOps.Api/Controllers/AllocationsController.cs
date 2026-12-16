using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using PetroOps.Api.Common;
using PetroOps.Api.DTOs;
using PetroOps.Api.Models;
using PetroOps.Api.Services;

namespace PetroOps.Api.Controllers;

[ApiController]
[Route("api/allocations")]
public class AllocationsController(AllocationService service) : ControllerBase
{
    [HttpGet]
    public Task<List<AllocationResponse>> GetAll(
        int? fieldId, DateOnly? from, DateOnly? to, CancellationToken ct) =>
        service.GetAsync(fieldId, from, to, ct);

    [HttpPost]
    [Authorize(Roles = Roles.Supervisor)]
    public Task<AllocationResponse> Run(RunAllocationRequest request, CancellationToken ct) =>
        service.RunAsync(request, User.GetUserId(), ct);
}
