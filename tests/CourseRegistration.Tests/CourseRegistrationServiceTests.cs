using CourseRegistration;

namespace CourseRegistration.Tests;

public sealed class CourseRegistrationServiceTests
{
    [Fact]
    public void EnrollsEligibleLearnerWhenCapacityIsAvailable()
    {
        var service = new CourseRegistrationService(2);

        var result = service.Enroll("learner-1", meetsPrerequisites: true);

        Assert.Equal(EnrollmentStatus.Enrolled, result.Status);
        Assert.Equal(new[] { "learner-1" }, service.GetSnapshot().EnrolledLearnerIds);
    }

    [Fact]
    public void FullCourseAddsEligibleLearnerToWaitlistOnce()
    {
        var service = new CourseRegistrationService(1);
        service.Enroll("learner-1", true);

        var first = service.Enroll("learner-2", true);
        var duplicate = service.Enroll("LEARNER-2", true);

        Assert.Equal(EnrollmentStatus.Waitlisted, first.Status);
        Assert.Equal(EnrollmentStatus.AlreadyWaitlisted, duplicate.Status);
        Assert.Equal(new[] { "learner-2" }, service.GetSnapshot().WaitlistedLearnerIds);
    }

    [Fact]
    public void DuplicateEnrollmentDoesNotCreateSecondEnrollment()
    {
        var service = new CourseRegistrationService(2);
        service.Enroll("learner-1", true);

        var duplicate = service.Enroll("LEARNER-1", true);

        Assert.Equal(EnrollmentStatus.AlreadyEnrolled, duplicate.Status);
        Assert.Single(service.GetSnapshot().EnrolledLearnerIds);
    }

    [Fact]
    public void DropPromotesEarliestEligibleLearnerAndRetainsSkippedIneligibleLearner()
    {
        var service = new CourseRegistrationService(1);
        service.Enroll("learner-1", true);
        service.Enroll("learner-2", false);
        service.Enroll("learner-3", true);
        service.Enroll("learner-4", true);

        var result = service.Drop("learner-1");
        var snapshot = service.GetSnapshot();

        Assert.Equal(DropStatus.DroppedAndPromoted, result.Status);
        Assert.Equal("learner-3", result.PromotedLearnerId);
        Assert.Equal(new[] { "learner-3" }, snapshot.EnrolledLearnerIds);
        Assert.Equal(new[] { "learner-2", "learner-4" }, snapshot.WaitlistedLearnerIds);
    }

    [Fact]
    public void PrerequisiteFailureWithOpenSeatDoesNotEnrollLearner()
    {
        var service = new CourseRegistrationService(1);

        var result = service.Enroll("learner-1", meetsPrerequisites: false);

        Assert.Equal(EnrollmentStatus.PrerequisiteNotMet, result.Status);
        Assert.Empty(service.GetSnapshot().EnrolledLearnerIds);
        Assert.Empty(service.GetSnapshot().WaitlistedLearnerIds);
    }

    [Fact]
    public void IneligibleWaitlistEntryIsRetainedWhenNoEligibleLearnerCanBePromoted()
    {
        var service = new CourseRegistrationService(1);
        service.Enroll("learner-1", true);
        service.Enroll("learner-2", false);

        var result = service.Drop("learner-1");
        var snapshot = service.GetSnapshot();

        Assert.Equal(DropStatus.DroppedSeatOpen, result.Status);
        Assert.Empty(snapshot.EnrolledLearnerIds);
        Assert.Equal(new[] { "learner-2" }, snapshot.WaitlistedLearnerIds);
    }

    [Fact]
    public void InvalidAndRepeatedDropsReturnClearResultsWithoutChangingState()
    {
        var service = new CourseRegistrationService(1);
        service.Enroll("learner-1", true);

        var invalid = service.Drop(" ");
        var dropped = service.Drop("learner-1");
        var repeated = service.Drop("learner-1");

        Assert.Equal(DropStatus.InvalidLearnerId, invalid.Status);
        Assert.Equal(DropStatus.DroppedSeatOpen, dropped.Status);
        Assert.Equal(DropStatus.NotEnrolled, repeated.Status);
        Assert.Empty(service.GetSnapshot().EnrolledLearnerIds);
    }

    [Fact]
    public void ConcurrentEnrollmentsNeverExceedCapacity()
    {
        const int capacity = 3;
        const int requestCount = 40;
        var service = new CourseRegistrationService(capacity);

        Parallel.For(0, requestCount, index => service.Enroll($"learner-{index}", true));

        var snapshot = service.GetSnapshot();
        Assert.Equal(capacity, snapshot.EnrolledLearnerIds.Count);
        Assert.Equal(requestCount - capacity, snapshot.WaitlistedLearnerIds.Count);
        Assert.Equal(capacity, snapshot.EnrolledLearnerIds.Distinct(StringComparer.OrdinalIgnoreCase).Count());
    }

    [Fact]
    public void RejectsNonPositiveCapacity()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => new CourseRegistrationService(0));
    }
}
