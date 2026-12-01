# Course registration assessment

This repository implements one in-memory course offering with enrollment, dropping, and waitlist promotion. It uses the assessment's minimal service/CLI fallback because no starter project was found in the accessible local folders.

## Requirements

- .NET 8 SDK

## Run the CLI

From this directory:

```powershell
dotnet run --project src/CourseRegistration -- 2
```

The final argument is the offering capacity. Use `e` to enroll, `d` to drop, `s` to inspect state, and `q` to quit. The CLI asks whether each learner meets the prerequisite.

## Run the tests

```powershell
dotnet test tests/CourseRegistration.Tests/CourseRegistration.Tests.csproj
```

The tests cover available and full capacity, duplicate enrollment, FIFO promotion, prerequisite failures, invalid and repeated drops, non-positive capacity, and concurrent enrollment requests.

## Design and assumptions

See [DESIGN.md](DESIGN.md) for the service boundary, invariants, queue policy, and concurrency tradeoffs. See [AI-USE-RECORD.md](AI-USE-RECORD.md) for the prompt and AI-use record and verification plan.

## Limitations

State is in memory and is lost when the CLI exits. The service handles one offering only. Prerequisite eligibility is captured when a learner first requests enrollment and is not refreshed while queued. There is no authentication, persistence, multi-course support, or frontend.