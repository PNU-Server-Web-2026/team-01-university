namespace UniversityManagement.Api.Features.StudyGroups;

public class StudyGroup
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public int Year { get; set; }
    public string Specialty { get; set; } = string.Empty;
}