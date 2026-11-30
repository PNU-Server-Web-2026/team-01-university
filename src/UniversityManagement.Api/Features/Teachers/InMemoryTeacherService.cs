using System.Collections.Concurrent;

namespace UniversityManagement.Api.Features.Teachers;

public class InMemoryTeacherService : ITeacherService
{
    private sealed record Teacher(
        int Id,
        string FirstName,
        string LastName,
        string Email,
        AcademicTitle AcademicTitle);

    private readonly ConcurrentDictionary<int, Teacher> _teachers = new();

    private int _currentId = 0;

    private static TeacherResponse ToResponse(Teacher teacher)
    {
        return new TeacherResponse(
            teacher.Id,
            teacher.FirstName,
            teacher.LastName,
            teacher.Email,
            teacher.AcademicTitle);
    }

    public Task<IEnumerable<TeacherResponse>> GetAllAsync(CancellationToken cancellationToken)
    {
        return Task.FromResult<IEnumerable<TeacherResponse>>(
            _teachers.Values.Select(ToResponse).ToArray());
    }

    public Task<TeacherResponse?> GetByIdAsync(int id, CancellationToken cancellationToken)
    {
        return Task.FromResult<TeacherResponse?>(
            _teachers.TryGetValue(id, out var teacher)
                ? ToResponse(teacher)
                : null);
    }

    public Task<TeacherResponse> CreateAsync(CreateTeacherRequest request, CancellationToken cancellationToken)
    {
        var id = Interlocked.Increment(ref _currentId);

        var teacher = new Teacher(
            id,
            request.FirstName,
            request.LastName,
            request.Email,
            request.AcademicTitle);

        _teachers.TryAdd(id, teacher);

        return Task.FromResult(ToResponse(teacher));
    }

    public Task<bool> UpdateAsync(int id, UpdateTeacherRequest request, CancellationToken cancellationToken)
    {
        while (_teachers.TryGetValue(id, out var current))
        {
            cancellationToken.ThrowIfCancellationRequested();

            var updatedTeacher = new Teacher(
                id,
                request.FirstName,
                request.LastName,
                request.Email,
                request.AcademicTitle);

            if (_teachers.TryUpdate(id, updatedTeacher, current))
                return Task.FromResult(true);
        }

        return Task.FromResult(false);
    }

    public Task<bool> DeleteAsync(int id, CancellationToken cancellationToken)
    {
        return Task.FromResult(_teachers.TryRemove(id, out _));
    }
}
