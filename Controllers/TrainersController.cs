using Microsoft.AspNetCore.Mvc;
using StudioManagement.DTOs;
using StudioManagement.Services;

namespace StudioManagement.Controllers;

[ApiController]
[Route("api/trainers")]
public class TrainersController(CatalogService service) : ControllerBase
{
    [HttpGet]
    public ActionResult<IReadOnlyList<LookupDto>> GetTrainers()
    {
        return Ok(service.GetTrainers());
    }

    [HttpGet("{id:int}/fee")]
    public ActionResult<TrainerFeeDto> GetFee(int id)
    {
        return Ok(service.GetTrainerFee(id));
    }

    [HttpPut("{id:int}/fee")]
    public ActionResult<TrainerFeeDto> UpdateFee(int id, TrainerFeeRequest request)
    {
        return Ok(service.UpdateTrainerFee(id, request));
    }

    [HttpPost]
    public ActionResult<LookupDto> Create(TrainerRequest request)
    {
        var trainer = service.AddTrainer(request);
        return Created($"/api/trainers/{trainer.Id}", trainer);
    }

    [HttpPut("{id:int}")]
    public ActionResult<LookupDto> Update(int id, NamedRequest request) => Ok(service.UpdateTrainer(id, request));

    [HttpDelete("{id:int}")]
    public IActionResult Delete(int id)
    {
        service.DeleteTrainer(id);
        return NoContent();
    }
}
