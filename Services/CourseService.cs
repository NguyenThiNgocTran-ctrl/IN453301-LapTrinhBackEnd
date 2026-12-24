using EduHub.Api.Data;
using EduHub.Api.Dtos;
using EduHub.Api.Mapping;

namespace EduHub.Api.Services;

public class CourseService : ICourseService
{
    private readonly ICourseRepository _courses;
    public CourseService(ICourseRepository courses) => _courses = courses;

    public async Task<IReadOnlyList<CourseDetailDto>> GetAllAsync(string? search, int page, int size)
    {
        var list = await _courses.SearchAsync(search, page, size);
        return list.Select(s => s.ToDto()).ToList();
    }

    public async Task<CourseDetailDto?> GetAsync(int id)
    {
        var summary = await _courses.GetSummaryAsync(id);
        return summary?.ToDto();
    }

    public async Task<ServiceResult<CourseDto>> CreateAsync(CreateCourseRequest request)
    {
        var title = request.Title.Trim();
        if (await _courses.TitleExistsAsync(title))
            return ServiceResult<CourseDto>.Conflict($"Course title '{title}' already exists.");

        var entity = request.ToEntity();
        _courses.Add(entity);
        await _courses.SaveChangesAsync();
        return ServiceResult<CourseDto>.Ok(entity.ToDto());
    }

    public async Task<ServiceResult<CourseDto>> UpdateAsync(int id, UpdateCourseRequest request)
    {
        var entity = await _courses.GetByIdAsync(id);
        if (entity is null)
            return ServiceResult<CourseDto>.NotFound($"Course {id} not found.");

        var title = request.Title.Trim();
        if (await _courses.TitleExistsAsync(title, exceptId: id))
            return ServiceResult<CourseDto>.Conflict($"Course title '{title}' already exists.");

        request.ApplyTo(entity);
        await _courses.SaveChangesAsync();
        return ServiceResult<CourseDto>.Ok(entity.ToDto());
    }

    public async Task<ServiceResult<bool>> DeleteAsync(int id)
    {
        var entity = await _courses.GetByIdAsync(id);
        if (entity is null)
            return ServiceResult<bool>.NotFound($"Course {id} not found.");

        if (await _courses.HasRegistrationsAsync(id))
            return ServiceResult<bool>.Conflict($"Course {id} still has registrations and cannot be deleted.");

        _courses.Remove(entity);
        await _courses.SaveChangesAsync();
        return ServiceResult<bool>.Ok(true);
    }
}