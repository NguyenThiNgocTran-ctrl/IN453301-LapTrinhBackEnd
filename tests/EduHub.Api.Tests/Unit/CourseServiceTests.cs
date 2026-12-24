using EduHub.Api.Data;
using EduHub.Api.Domain;
using EduHub.Api.Dtos;
using EduHub.Api.Services;
using Microsoft.Extensions.Logging.Abstractions;
using Moq;

namespace EduHub.Api.Tests.Unit;

public class CourseServiceTests
{
    private readonly Mock<ICourseRepository> _repo = new();
    private readonly CourseService _service;

    public CourseServiceTests() => _service = new CourseService(_repo.Object, NullLogger<CourseService>.Instance);

    private static CreateCourseRequest NewCourse(string title) => new() { Title = title, Capacity = 10, Fee = 500_000 };

    [Fact]
    public async Task Create_NewTitle_AddsAndSavesOnce()
    {
        // Arrange
        _repo.Setup(r => r.TitleExistsAsync("Docker 101", It.IsAny<int?>())).ReturnsAsync(false);
        _repo.Setup(r => r.SaveChangesAsync()).ReturnsAsync(1);

        // Act
        var result = await _service.CreateAsync(NewCourse("Docker 101"));

        // Assert: the outcome, then the interactions with the repository
        Assert.Equal(ErrorKind.None, result.Error);
        Assert.Equal("Docker 101", result.Value!.Title);
        _repo.Verify(r => r.Add(It.Is<Course>(c => c.Title == "Docker 101" && c.Capacity == 10)), Times.Once);
        _repo.Verify(r => r.SaveChangesAsync(), Times.Once);
    }

    [Fact]
    public async Task Create_DuplicateTitle_ReturnsConflict_AndSavesNothing()
    {
        // Arrange
        _repo.Setup(r => r.TitleExistsAsync("Docker 101", It.IsAny<int?>())).ReturnsAsync(true);

        // Act
        var result = await _service.CreateAsync(NewCourse("Docker 101"));

        // Assert
        Assert.Equal(ErrorKind.Conflict, result.Error);
        _repo.Verify(r => r.Add(It.IsAny<Course>()), Times.Never);
        _repo.Verify(r => r.SaveChangesAsync(), Times.Never);
    }

    [Theory]
    [InlineData("  Web  ", "Web")]
    [InlineData("\tAPI\n", "API")]
    [InlineData("  Docker 101", "Docker 101")]
    public async Task Create_TrimsTheTitle(string input, string expected)
    {
        // Arrange
        _repo.Setup(r => r.TitleExistsAsync(expected, It.IsAny<int?>())).ReturnsAsync(false);
        _repo.Setup(r => r.SaveChangesAsync()).ReturnsAsync(1);

        // Act
        var result = await _service.CreateAsync(NewCourse(input));

        // Assert
        Assert.Equal(ErrorKind.None, result.Error);
        Assert.Equal(expected, result.Value!.Title);
        _repo.Verify(r => r.TitleExistsAsync(expected, It.IsAny<int?>()), Times.Once);
        _repo.Verify(r => r.Add(It.Is<Course>(c => c.Title == expected)), Times.Once);
    }

    [Fact]
    public async Task Update_MissingCourse_ReturnsNotFound_WithoutCheckingTheTitle()
    {
        // Arrange
        _repo.Setup(r => r.GetByIdAsync(99)).ReturnsAsync((Course?)null);
        var req = new UpdateCourseRequest { Title = "New Title", Capacity = 20, Fee = 100_000 };

        // Act
        var result = await _service.UpdateAsync(99, req);

        // Assert
        Assert.Equal(ErrorKind.NotFound, result.Error);
        _repo.Verify(r => r.TitleExistsAsync(It.IsAny<string>(), It.IsAny<int?>()), Times.Never);
        _repo.Verify(r => r.SaveChangesAsync(), Times.Never);
    }

    [Fact]
    public async Task Update_TitleOfAnotherCourse_ReturnsConflict()
    {
        // Arrange
        var existing = new Course { Id = 5, Title = "Old", Capacity = 10, Fee = 100_000 };
        _repo.Setup(r => r.GetByIdAsync(5)).ReturnsAsync(existing);
        _repo.Setup(r => r.TitleExistsAsync("Taken", 5)).ReturnsAsync(true);
        var req = new UpdateCourseRequest { Title = "Taken", Capacity = 10, Fee = 100_000 };

        // Act
        var result = await _service.UpdateAsync(5, req);

        // Assert
        Assert.Equal(ErrorKind.Conflict, result.Error);
        _repo.Verify(r => r.SaveChangesAsync(), Times.Never);
    }

    [Fact]
    public async Task Delete_CourseWithRegistrations_ReturnsConflict_AndRemovesNothing()
    {
        // Arrange
        var course = new Course { Id = 3, Title = "Busy Course", Capacity = 10 };
        _repo.Setup(r => r.GetByIdAsync(3)).ReturnsAsync(course);
        _repo.Setup(r => r.HasRegistrationsAsync(3)).ReturnsAsync(true);

        // Act
        var result = await _service.DeleteAsync(3);

        // Assert
        Assert.Equal(ErrorKind.Conflict, result.Error);
        _repo.Verify(r => r.Remove(It.IsAny<Course>()), Times.Never);
        _repo.Verify(r => r.SaveChangesAsync(), Times.Never);
    }

    [Fact]
    public async Task Delete_CourseWithoutRegistrations_RemovesAndSaves()
    {
        // Arrange
        var course = new Course { Id = 4, Title = "Empty Course", Capacity = 10 };
        _repo.Setup(r => r.GetByIdAsync(4)).ReturnsAsync(course);
        _repo.Setup(r => r.HasRegistrationsAsync(4)).ReturnsAsync(false);
        _repo.Setup(r => r.SaveChangesAsync()).ReturnsAsync(1);

        // Act
        var result = await _service.DeleteAsync(4);

        // Assert
        Assert.Equal(ErrorKind.None, result.Error);
        Assert.True(result.Value);
        _repo.Verify(r => r.Remove(course), Times.Once);
        _repo.Verify(r => r.SaveChangesAsync(), Times.Once);
    }
}