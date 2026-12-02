namespace UniversityManagement.Api.Features.Students;

public class Student
{
    public int Id { get; set; }
    public string FirstName { get; set; } = string.Empty;
    public string LastName { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string RecordBookNumber { get; set; } = string.Empty;
    public DateOnly BirthDate { get; set; }
}