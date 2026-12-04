using Microsoft.AspNetCore.Mvc;
using SchoolResources.AdoNet.Api.Data;
using SchoolResources.AdoNet.Api.Models;
using Microsoft.AspNetCore.Authorization;
namespace SchoolResources.AdoNet.Api.Controllers;
[Authorize(Roles = "Student,Teacher")]
[ApiController]
[Route("api/materials")]
public class MaterialsController(IStudyMaterialRepository repository) : ControllerBase
{
    [HttpGet]
    public async Task<IActionResult> Get(CancellationToken cancellationToken)
    {
        var materials = await repository.GetAllAsync(cancellationToken);
        return Ok(materials);
    }
    [Authorize(Roles = "Teacher")]
    [HttpPost]
    public async Task<IActionResult> Post(
    [FromBody] StudyMaterialInput input, CancellationToken cancellationToken)
    {
        var material = await repository.CreateAsync(input, cancellationToken);
        return StatusCode(StatusCodes.Status201Created, material);
    }
    [Authorize(Roles = "Teacher")]
    [HttpPut("{id:int}")]
    public async Task<IActionResult> Put(
    int id, [FromBody] StudyMaterialInput input, CancellationToken cancellationToken)
    {
        var updated = await repository.UpdateAsync(id, input, cancellationToken);
        return updated ? NoContent() : NotFound();
    }
    [Authorize(Roles = "Teacher")]
    [HttpDelete("{id:int}")]
    public async Task<IActionResult> Delete(int id, CancellationToken cancellationToken)
    {
        var deleted = await repository.DeleteAsync(id, cancellationToken);
        return deleted ? NoContent() : NotFound();
    }
}