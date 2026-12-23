using Microsoft.AspNetCore.Mvc;
using StudioManagement.DTOs;
using StudioManagement.Services;

namespace StudioManagement.Controllers;

[ApiController]
[Route("api")]
public class ReportsController(MemberService service) : ControllerBase
{
    [HttpGet("dues/{period}")]
    public ActionResult<IReadOnlyList<DueListItemDto>> GetDues(string period) => Ok(service.GetDues(period));

    [HttpGet("reports/collections")]
    public ActionResult<CollectionReportDto> GetCollections([FromQuery] string type = "monthly", [FromQuery] DateOnly? date = null)
        => Ok(service.GetCollections(type, date));
}
