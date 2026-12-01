using CourseRegistration;

if (args.Length != 1 || !int.TryParse(args[0], out var capacity) || capacity <= 0)
{
    Console.WriteLine("Usage: dotnet run --project src/CourseRegistration -- <positive-capacity>");
    return 1;
}

var service = new CourseRegistrationService(capacity);
Console.WriteLine($"Course registration started (capacity {capacity}).");

while (true)
{
    Console.WriteLine();
    Console.Write("Choose: [e]nroll, [d]rop, [s]tate, [q]uit: ");
    var command = Console.ReadLine()?.Trim().ToLowerInvariant();

    switch (command)
    {
        case "e":
        case "enroll":
            Console.Write("Learner ID: ");
            var learnerId = Console.ReadLine();
            Console.Write("Meets prerequisites? [y/n]: ");
            var eligibility = Console.ReadLine()?.Trim().ToLowerInvariant();
            if (eligibility is not ("y" or "yes" or "n" or "no"))
            {
                Console.WriteLine("Enter y or n for prerequisite eligibility.");
                break;
            }

            Console.WriteLine(service.Enroll(learnerId, eligibility is "y" or "yes").Message);
            break;

        case "d":
        case "drop":
            Console.Write("Learner ID to drop: ");
            Console.WriteLine(service.Drop(Console.ReadLine()).Message);
            break;

        case "s":
        case "state":
            var snapshot = service.GetSnapshot();
            Console.WriteLine($"Enrolled ({snapshot.EnrolledLearnerIds.Count}/{snapshot.Capacity}): " +
                              (snapshot.EnrolledLearnerIds.Count == 0 ? "none" : string.Join(", ", snapshot.EnrolledLearnerIds)));
            Console.WriteLine("Waitlist (FIFO): " +
                              (snapshot.WaitlistedLearnerIds.Count == 0 ? "empty" : string.Join(" -> ", snapshot.WaitlistedLearnerIds)));
            break;

        case "q":
        case "quit":
            return 0;

        case null or "":
            Console.WriteLine("Enter e, d, s, or q.");
            break;

        default:
            Console.WriteLine("Unknown command. Enter e, d, s, or q.");
            break;
    }
}
