namespace LmsApi.Domain.Entities;

public class Enrollment
{
    public Guid Id { get; set; }
    public Guid UserId { get; set; }
    public Guid CourseId { get; set; }
    public DateTime EnrolledAtUtc { get; set; }
    public EnrollmentStatus Status { get; set; } = EnrollmentStatus.Active;

    public User User { get; set; } = null!;
    public Course Course { get; set; } = null!;
}

public enum EnrollmentStatus
{
    Active = 0,
    Completed = 1,
    Withdrawn = 2
}
