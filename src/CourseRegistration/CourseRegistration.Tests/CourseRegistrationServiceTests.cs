using CourseRegistration;
using System.Collections.Concurrent;
using Xunit;

namespace CourseRegistration.Tests;

public sealed class CourseRegistrationServiceTests
{
    [Fact]
    public void Constructor_RejectsZeroCapacity()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => new CourseRegistrationService(0));
    }

    [Fact]
    public void Enroll_EligibleLearnerWithCapacity_Enrolls()
    {
        var service = new CourseRegistrationService(1);

        var result = service.Enroll("learner-1", meetsPrerequisites: true);

        Assert.Equal(EnrollmentStatus.Enrolled, result.Status);
        AssertState(service, 1, ["learner-1"], []);
    }

    [Fact]
    public void Enroll_FullCourse_AddsEligibleLearnerToWaitlist()
    {
        var service = EnrollOneLearner();

        var result = service.Enroll("learner-2", meetsPrerequisites: true);

        Assert.Equal(EnrollmentStatus.Waitlisted, result.Status);
        AssertState(service, 1, ["learner-1"], ["learner-2"]);
    }

    [Fact]
    public void Enroll_DuplicateEnrolledLearner_DoesNotChangeState()
    {
        var service = EnrollOneLearner();

        var result = service.Enroll(" LEARNER-1 ", meetsPrerequisites: true);

        Assert.Equal(EnrollmentStatus.AlreadyEnrolled, result.Status);
        AssertState(service, 1, ["learner-1"], []);
    }

    [Fact]
    public void Enroll_DuplicateWaitlistedLearner_DoesNotChangeState()
    {
        var service = EnrollOneLearner();
        service.Enroll("learner-2", meetsPrerequisites: true);

        var result = service.Enroll(" LEARNER-2 ", meetsPrerequisites: true);

        Assert.Equal(EnrollmentStatus.AlreadyWaitlisted, result.Status);
        AssertState(service, 1, ["learner-1"], ["learner-2"]);
    }

    [Fact]
    public void Enroll_IneligibleLearnerWithCapacity_IsRejected()
    {
        var service = new CourseRegistrationService(1);

        var result = service.Enroll("learner-1", meetsPrerequisites: false);

        Assert.Equal(EnrollmentStatus.PrerequisiteNotMet, result.Status);
        AssertState(service, 1, [], []);
    }

    [Fact]
    public void Enroll_FullCourse_RetainsIneligibleLearnerOnWaitlist()
    {
        var service = EnrollOneLearner();

        var result = service.Enroll("learner-2", meetsPrerequisites: false);

        Assert.Equal(EnrollmentStatus.Waitlisted, result.Status);
        AssertState(service, 1, ["learner-1"], ["learner-2"]);
    }

    [Fact]
    public void Drop_PromotesEarliestEligibleLearner_AndSkipsIneligibleEntries()
    {
        var service = EnrollOneLearner();
        service.Enroll("ineligible", meetsPrerequisites: false);
        service.Enroll("first-eligible", meetsPrerequisites: true);
        service.Enroll("second-eligible", meetsPrerequisites: true);

        var result = service.Drop("learner-1");

        Assert.Equal(DropStatus.DroppedAndPromoted, result.Status);
        Assert.Equal("first-eligible", result.PromotedLearnerId);
        AssertState(service, 1, ["first-eligible"], ["ineligible", "second-eligible"]);
    }

    [Fact]
    public void Drop_WithNoEligibleWaitlistedLearner_LeavesSeatOpen()
    {
        var service = EnrollOneLearner();
        service.Enroll("ineligible", meetsPrerequisites: false);

        var result = service.Drop("learner-1");

        Assert.Equal(DropStatus.DroppedSeatOpen, result.Status);
        Assert.Null(result.PromotedLearnerId);
        AssertState(service, 1, [], ["ineligible"]);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void Enroll_InvalidLearnerId_ReturnsClearResult(string? learnerId)
    {
        var service = new CourseRegistrationService(1);

        var result = service.Enroll(learnerId, meetsPrerequisites: true);

        Assert.Equal(EnrollmentStatus.InvalidLearnerId, result.Status);
        Assert.Equal("Learner ID is required.", result.Message);
        AssertState(service, 1, [], []);
    }

    [Fact]
    public void Drop_InvalidOrRepeatedRequest_ReturnsClearResultWithoutChangingState()
    {
        var service = EnrollOneLearner();

        var invalid = service.Drop(" ");
        var dropped = service.Drop("learner-1");
        var repeated = service.Drop("learner-1");

        Assert.Equal(DropStatus.InvalidLearnerId, invalid.Status);
        Assert.Equal(DropStatus.DroppedSeatOpen, dropped.Status);
        Assert.Equal(DropStatus.NotEnrolled, repeated.Status);
        Assert.Contains("not currently enrolled", repeated.Message, StringComparison.OrdinalIgnoreCase);
        AssertState(service, 1, [], []);
    }

    [Fact]
    public void Enroll_AfterDroppingLearner_AllowsReEnrollment()
    {
        var service = EnrollOneLearner();
        service.Drop("learner-1");

        var result = service.Enroll("learner-1", meetsPrerequisites: true);

        Assert.Equal(EnrollmentStatus.Enrolled, result.Status);
        AssertState(service, 1, ["learner-1"], []);
    }

    [Fact]
    public void Enroll_ConcurrentRequests_PreservesCapacityAndUniqueLearnerInvariants()
    {
        var service = new CourseRegistrationService(10);
        var results = new ConcurrentBag<EnrollmentStatus>();

        Parallel.For(0, 50, learnerNumber =>
        {
            results.Add(service.Enroll($"learner-{learnerNumber}", meetsPrerequisites: true).Status);
        });

        var snapshot = service.GetSnapshot();
        Assert.Equal(10, results.Count(status => status == EnrollmentStatus.Enrolled));
        Assert.Equal(40, results.Count(status => status == EnrollmentStatus.Waitlisted));
        Assert.Equal(10, snapshot.EnrolledLearnerIds.Count);
        Assert.Equal(40, snapshot.WaitlistedLearnerIds.Count);
        Assert.InRange(snapshot.EnrolledLearnerIds.Count, 0, snapshot.Capacity);
        Assert.Equal(
            50,
            snapshot.EnrolledLearnerIds.Concat(snapshot.WaitlistedLearnerIds)
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .Count());
    }

    private static CourseRegistrationService EnrollOneLearner()
    {
        var service = new CourseRegistrationService(1);
        var result = service.Enroll("learner-1", meetsPrerequisites: true);
        Assert.Equal(EnrollmentStatus.Enrolled, result.Status);
        return service;
    }

    private static void AssertState(
        CourseRegistrationService service,
        int expectedCapacity,
        string[] expectedEnrolled,
        string[] expectedWaitlisted)
    {
        var snapshot = service.GetSnapshot();

        Assert.Equal(expectedCapacity, snapshot.Capacity);
        Assert.Equal(expectedEnrolled, snapshot.EnrolledLearnerIds);
        Assert.Equal(expectedWaitlisted, snapshot.WaitlistedLearnerIds);
        Assert.InRange(snapshot.EnrolledLearnerIds.Count, 0, snapshot.Capacity);
        Assert.Equal(
            snapshot.EnrolledLearnerIds.Count + snapshot.WaitlistedLearnerIds.Count,
            snapshot.EnrolledLearnerIds.Concat(snapshot.WaitlistedLearnerIds)
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .Count());
    }
}
