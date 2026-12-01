namespace CourseRegistration;

/// <summary>
/// Thread-safe in-memory enrollment for one course offering.
/// Prerequisite eligibility is captured when a learner first requests enrollment.
/// </summary>
public sealed class CourseRegistrationService
{
    private readonly object _gate = new();
    private readonly HashSet<string> _enrolled = new(StringComparer.OrdinalIgnoreCase);
    private readonly List<WaitlistEntry> _waitlist = [];

    public CourseRegistrationService(int capacity)
    {
        if (capacity <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(capacity), "Capacity must be greater than zero.");
        }

        Capacity = capacity;
    }

    public int Capacity { get; }

    public EnrollmentResult Enroll(string? learnerId, bool meetsPrerequisites)
    {
        if (string.IsNullOrWhiteSpace(learnerId))
        {
            return new(EnrollmentStatus.InvalidLearnerId, "Learner ID is required.");
        }

        var normalizedId = learnerId.Trim();

        lock (_gate)
        {
            if (_enrolled.Contains(normalizedId))
            {
                return new(EnrollmentStatus.AlreadyEnrolled, $"{normalizedId} is already enrolled.");
            }

            if (_waitlist.Any(entry => SameId(entry.LearnerId, normalizedId)))
            {
                return new(EnrollmentStatus.AlreadyWaitlisted, $"{normalizedId} is already on the waitlist.");
            }

            if (_enrolled.Count < Capacity)
            {
                if (!meetsPrerequisites)
                {
                    return new(EnrollmentStatus.PrerequisiteNotMet,
                        $"{normalizedId} does not meet the prerequisite and was not enrolled.");
                }

                _enrolled.Add(normalizedId);
                return new(EnrollmentStatus.Enrolled, $"{normalizedId} was enrolled.");
            }

            _waitlist.Add(new WaitlistEntry(normalizedId, meetsPrerequisites));
            return new(EnrollmentStatus.Waitlisted,
                meetsPrerequisites
                    ? $"{normalizedId} was added to the waitlist."
                    : $"{normalizedId} does not currently meet the prerequisite and was retained on the waitlist.");
        }
    }

    public DropResult Drop(string? learnerId)
    {
        if (string.IsNullOrWhiteSpace(learnerId))
        {
            return new(DropStatus.InvalidLearnerId, null, "Learner ID is required.");
        }

        var normalizedId = learnerId.Trim();

        lock (_gate)
        {
            if (!_enrolled.Remove(normalizedId))
            {
                return new(DropStatus.NotEnrolled, null, $"{normalizedId} is not currently enrolled.");
            }

            var eligibleIndex = _waitlist.FindIndex(entry => entry.MeetsPrerequisites);
            if (eligibleIndex < 0)
            {
                return new(DropStatus.DroppedSeatOpen, null,
                    $"{normalizedId} was dropped. No eligible learner was available; the seat is open.");
            }

            var promoted = _waitlist[eligibleIndex];
            _waitlist.RemoveAt(eligibleIndex);
            _enrolled.Add(promoted.LearnerId);
            return new(DropStatus.DroppedAndPromoted, promoted.LearnerId,
                $"{normalizedId} was dropped; {promoted.LearnerId} was promoted from the waitlist.");
        }
    }

    public RegistrationSnapshot GetSnapshot()
    {
        lock (_gate)
        {
            return new RegistrationSnapshot(
                Capacity,
                _enrolled.Order(StringComparer.OrdinalIgnoreCase).ToArray(),
                _waitlist.Select(entry => entry.LearnerId).ToArray());
        }
    }

    private static bool SameId(string left, string right) =>
        StringComparer.OrdinalIgnoreCase.Equals(left, right);

    private sealed record WaitlistEntry(string LearnerId, bool MeetsPrerequisites);
}
