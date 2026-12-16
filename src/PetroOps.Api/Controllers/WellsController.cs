using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using PetroOps.Api.Common;
using PetroOps.Api.DTOs;
using PetroOps.Api.Models;
using PetroOps.Api.Services;

namespace PetroOps.Api.Controllers;

[ApiController]
[Route("api/wells")]
public class WellsController(WellService service) : ControllerBase
{
    [HttpGet("/api/fields")]
    public Task<List<FieldResponse>> GetFields(CancellationToken ct) =>
        service.GetFieldsAsync(ct);

    [HttpGet]
    public Task<List<WellResponse>> GetAll(
        int? fieldId, WellStatus? status, CancellationToken ct) =>
        service.GetWellsAsync(fieldId, status, ct);

    [HttpGet("{id:int}")]
    public Task<WellResponse> GetById(int id, CancellationToken ct) =>
        service.GetByIdAsync(id, ct);

    [HttpPost]
    [Authorize(Roles = Roles.Admin)]
    public async Task<ActionResult<WellResponse>> Create(SaveWellRequest request, CancellationToken ct)
    {
        var well = await service.CreateAsync(request, User.GetUserId(), ct);
        return CreatedAtAction(nameof(GetById), new { id = well.Id }, well);
    }

    [HttpPut("{id:int}")]
    [Authorize(Roles = Roles.Admin)]
    public Task<WellResponse> Update(int id, SaveWellRequest request, CancellationToken ct) =>
        service.UpdateAsync(id, request, User.GetUserId(), ct);
}
