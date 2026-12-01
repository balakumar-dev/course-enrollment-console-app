namespace CourseRegistration;

public enum EnrollmentStatus
{
    Enrolled,
    Waitlisted,
    AlreadyEnrolled,
    AlreadyWaitlisted,
    PrerequisiteNotMet,
    InvalidLearnerId
}

public sealed record EnrollmentResult(EnrollmentStatus Status, string Message);

public enum DropStatus
{
    DroppedAndPromoted,
    DroppedSeatOpen,
    NotEnrolled,
    InvalidLearnerId
}

public sealed record DropResult(DropStatus Status, string? PromotedLearnerId, string Message);

public sealed record RegistrationSnapshot(
    int Capacity,
    IReadOnlyList<string> EnrolledLearnerIds,
    IReadOnlyList<string> WaitlistedLearnerIds);
