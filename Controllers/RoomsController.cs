using Microsoft.AspNetCore.Mvc;
using StudioManagement.DTOs;
using StudioManagement.Services;

namespace StudioManagement.Controllers;

[ApiController]
[Route("api/rooms")]
public class RoomsController(CatalogService service) : ControllerBase
{
    [HttpGet]
    public ActionResult<IReadOnlyList<LookupDto>> GetRooms()
    {
        return Ok(service.GetRooms());
    }

    [HttpPost]
    public ActionResult<LookupDto> Create(NamedRequest request)
    {
        var room = service.AddRoom(request);
        return Created($"/api/rooms/{room.Id}", room);
    }

    [HttpDelete("{id:int}")]
    public IActionResult Delete(int id)
    {
        service.DeleteRoom(id);
        return NoContent();
    }
}
