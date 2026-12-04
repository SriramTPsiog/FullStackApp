using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Moq;
using SchoolResources.AdoNet.Api.Controllers;
using SchoolResources.AdoNet.Api.Data;
using SchoolResources.AdoNet.Api.Models;
using Xunit;

namespace SchoolResources.AdoNet.Tests;

public class MaterialsControllerTests
{
    private readonly Mock<IStudyMaterialRepository> _repository = new();

    private static StudyMaterialInput ValidInput() => new()
    {
        Title = "SQL Joins",
        Subject = "Databases",
        Description = "INNER JOIN examples."
    };

    [Fact]
    public async Task Get_ReturnsMaterialsFromRepository()
    {
        IReadOnlyList<StudyMaterial> rows =
            new[] { new StudyMaterial(1, "SQL Joins", "Databases", "Notes") };
        _repository.Setup(r => r.GetAllAsync(CancellationToken.None))
            .ReturnsAsync(rows);
        var controller = new MaterialsController(_repository.Object);

        var result = await controller.Get(CancellationToken.None);

        var response = Assert.IsType<OkObjectResult>(result);
        Assert.Same(rows, response.Value);
    }

    [Fact]
    public async Task Post_Returns201WithCreatedMaterial()
    {
        var input = ValidInput();
        var created = new StudyMaterial(2, input.Title, input.Subject, input.Description);
        _repository.Setup(r => r.CreateAsync(input, CancellationToken.None))
            .ReturnsAsync(created);
        var controller = new MaterialsController(_repository.Object);

        var result = await controller.Post(input, CancellationToken.None);

        var response = Assert.IsType<ObjectResult>(result);
        Assert.Equal(StatusCodes.Status201Created, response.StatusCode);
        Assert.Equal(created, response.Value);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task Put_ReturnsStatusBasedOnWhetherRowExists(bool rowExists)
    {
        var input = ValidInput();
        _repository.Setup(r => r.UpdateAsync(2, input, CancellationToken.None))
            .ReturnsAsync(rowExists);
        var controller = new MaterialsController(_repository.Object);

        var result = await controller.Put(2, input, CancellationToken.None);

        if (rowExists)
            Assert.IsType<NoContentResult>(result);
        else
            Assert.IsType<NotFoundResult>(result);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task Delete_ReturnsStatusBasedOnWhetherRowExists(bool rowExists)
    {
        _repository.Setup(r => r.DeleteAsync(2, CancellationToken.None))
            .ReturnsAsync(rowExists);
        var controller = new MaterialsController(_repository.Object);

        var result = await controller.Delete(2, CancellationToken.None);

        if (rowExists)
            Assert.IsType<NoContentResult>(result);
        else
            Assert.IsType<NotFoundResult>(result);
    }

    [Fact]
    public void StudyMaterialInput_RejectsBlankTitle()
    {
        var input = ValidInput();
        input.Title = "";
        var errors = new List<ValidationResult>();

        var valid = Validator.TryValidateObject(
            input, new ValidationContext(input), errors, validateAllProperties: true);

        Assert.False(valid);
        Assert.Contains(errors, error => error.MemberNames.Contains(nameof(input.Title)));
    }

    [Fact]
    public async Task Get_PropagatesRepositoryFailure()
    {
        var failure = new TimeoutException("Simulated database timeout.");
        _repository.Setup(r => r.GetAllAsync(CancellationToken.None))
            .ThrowsAsync(failure);
        var controller = new MaterialsController(_repository.Object);

        var thrown = await Assert.ThrowsAsync<TimeoutException>(
            () => controller.Get(CancellationToken.None));

        Assert.Same(failure, thrown);
    }
}