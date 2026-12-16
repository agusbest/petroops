using System.Text;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using PetroOps.Api.Common;
using PetroOps.Api.DTOs;
using PetroOps.Api.Models;
using PetroOps.Api.Services;

namespace PetroOps.Api.Controllers;

[ApiController]
[Route("api/production-reports")]
public class ProductionReportsController(ReportService service) : ControllerBase
{
    [HttpGet]
    public Task<PagedResult<ReportListItem>> GetAll(
        [FromQuery] ReportFilter filter,
        CancellationToken ct,
        int page = 1,
        int pageSize = 20) =>
        service.GetAsync(filter, page, pageSize, ct);

    [HttpGet("{id:int}")]
    public Task<ReportDetail> GetById(int id, CancellationToken ct) =>
        service.GetByIdAsync(id, ct);

    [HttpGet("{id:int}/history")]
    public Task<List<AuditResponse>> GetHistory(int id, CancellationToken ct) =>
        service.GetHistoryAsync(id, ct);

    [HttpGet("export")]
    public async Task<IActionResult> Export([FromQuery] ReportFilter filter, CancellationToken ct)
    {
        var csv = await service.ExportCsvAsync(filter, ct);
        return File(Encoding.UTF8.GetBytes(csv), "text/csv", "production-reports.csv");
    }

    [HttpPost]
    [Authorize(Roles = Roles.Operator)]
    public async Task<ActionResult<ReportDetail>> Create(SaveReportRequest request, CancellationToken ct)
    {
        var report = await service.CreateAsync(request, User.GetUserId(), ct);
        return CreatedAtAction(nameof(GetById), new { id = report.Id }, report);
    }

    [HttpPut("{id:int}")]
    [Authorize(Roles = Roles.Operator)]
    public Task<ReportDetail> Update(int id, SaveReportRequest request, CancellationToken ct) =>
        service.UpdateAsync(id, request, User.GetUserId(), ct);

    [HttpDelete("{id:int}")]
    [Authorize(Roles = Roles.Operator)]
    public async Task<IActionResult> Delete(int id, CancellationToken ct)
    {
        await service.DeleteAsync(id, User.GetUserId(), ct);
        return NoContent();
    }

    [HttpPost("{id:int}/submit")]
    [Authorize(Roles = Roles.Operator)]
    public Task<ReportDetail> Submit(int id, CancellationToken ct) =>
        service.SubmitAsync(id, User.GetUserId(), ct);

    [HttpPost("{id:int}/approve")]
    [Authorize(Roles = Roles.Supervisor)]
    public Task<ReportDetail> Approve(int id, CancellationToken ct) =>
        service.ApproveAsync(id, User.GetUserId(), ct);

    [HttpPost("{id:int}/reject")]
    [Authorize(Roles = Roles.Supervisor)]
    public Task<ReportDetail> Reject(int id, RejectReportRequest request, CancellationToken ct) =>
        service.RejectAsync(id, request.Reason, User.GetUserId(), ct);
}
