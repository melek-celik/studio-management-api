using Microsoft.AspNetCore.Mvc;
using StudioManagement.DTOs;
using StudioManagement.Services;

namespace StudioManagement.Controllers;

[ApiController]
[Route("api/rooms")]
public class RoomsController(CatalogService service) : ControllerBase
{
    [HttpGet]
    public ActionResult<IReadOnlyList<RoomDto>> GetRooms()
    {
        return Ok(service.GetRooms());
    }

    [HttpPost]
    public ActionResult<RoomDto> Create(RoomRequest request)
    {
        var room = service.AddRoom(request);
        return Created($"/api/rooms/{room.Id}", room);
    }

    [HttpPut("{id:int}")]
    public ActionResult<RoomDto> Update(int id, RoomRequest request) => Ok(service.UpdateRoom(id, request));

    [HttpDelete("{id:int}")]
    public IActionResult Delete(int id)
    {
        service.DeleteRoom(id);
        return NoContent();
    }
}
