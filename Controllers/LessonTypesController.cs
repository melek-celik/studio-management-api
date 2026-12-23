using Microsoft.AspNetCore.Mvc;
using StudioManagement.DTOs;
using StudioManagement.Services;

namespace StudioManagement.Controllers;

[ApiController]
[Route("api/lesson-types")]
public class LessonTypesController(CatalogService service) : ControllerBase
{
    [HttpGet]
    public ActionResult<IReadOnlyList<LookupDto>> GetLessonTypes()
    {
        return Ok(service.GetLessonTypes());
    }

    [HttpPost]
    public ActionResult<LookupDto> Create(NamedRequest request)
    {
        var lessonType = service.AddLessonType(request);
        return Created($"/api/lesson-types/{lessonType.Id}", lessonType);
    }

    [HttpPut("{id:int}")]
    public ActionResult<LookupDto> Update(int id, NamedRequest request) => Ok(service.UpdateLessonType(id, request));

    [HttpDelete("{id:int}")]
    public IActionResult Delete(int id)
    {
        service.DeleteLessonType(id);
        return NoContent();
    }
}
