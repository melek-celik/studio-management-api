using Microsoft.AspNetCore.Mvc;
using StudioManagement.DTOs;
using StudioManagement.Services;

namespace StudioManagement.Controllers;

[ApiController]
[Route("api")]
public class RegistrationsController(SessionService service) : ControllerBase
{
    [HttpGet("registrations")]
    public ActionResult<IReadOnlyList<RegistrationDto>> GetAll() => Ok(service.GetRegistrations());

    [HttpPost("registrations")]
    public ActionResult<RegistrationDto> Create(RegistrationRequest request)
    {
        var registration = service.Register(request);
        return Created($"/api/sessions/{registration.SessionId}/members/{registration.MemberId}", registration);
    }

    // Yalnızca üye-oturum bağı silinir; üye, oturum ve diğer kayıtlar kalır.
    [HttpDelete("sessions/{sessionId:int}/members/{memberId:int}")]
    public IActionResult Delete(int sessionId, int memberId)
    {
        service.Unregister(sessionId, memberId);
        return NoContent();
    }
}
