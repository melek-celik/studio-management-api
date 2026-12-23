using Microsoft.AspNetCore.Mvc;
using StudioManagement.DTOs;
using StudioManagement.Services;

namespace StudioManagement.Controllers;

[ApiController]
[Route("api")]
public class OperationsController(OperationsService service) : ControllerBase
{
    [HttpGet("equipment")]
    public ActionResult<IReadOnlyList<EquipmentDto>> GetEquipment() => Ok(service.GetEquipment());

    [HttpPost("equipment")]
    public ActionResult<EquipmentDto> CreateEquipment(EquipmentRequest request)
    {
        var item = service.CreateEquipment(request);
        return Created($"/api/equipment/{item.Id}", item);
    }

    [HttpPut("equipment/{id:int}")]
    public ActionResult<EquipmentDto> UpdateEquipment(int id, EquipmentRequest request) => Ok(service.UpdateEquipment(id, request));

    [HttpDelete("equipment/{id:int}")]
    public IActionResult DeleteEquipment(int id) { service.DeleteEquipment(id); return NoContent(); }

    [HttpGet("announcements")]
    public ActionResult<IReadOnlyList<AnnouncementDto>> GetAnnouncements() => Ok(service.GetAnnouncements());

    [HttpPost("announcements")]
    public ActionResult<AnnouncementDto> CreateAnnouncement(AnnouncementRequest request)
    {
        var item = service.CreateAnnouncement(request);
        return Created($"/api/announcements/{item.Id}", item);
    }

    [HttpPut("announcements/{id:int}")]
    public ActionResult<AnnouncementDto> UpdateAnnouncement(int id, AnnouncementRequest request) => Ok(service.UpdateAnnouncement(id, request));

    [HttpDelete("announcements/{id:int}")]
    public IActionResult DeleteAnnouncement(int id) { service.DeleteAnnouncement(id); return NoContent(); }

    [HttpGet("reports/occupancy")]
    public ActionResult<IReadOnlyList<OccupancyDto>> GetOccupancy() => Ok(service.GetOccupancy());
}
