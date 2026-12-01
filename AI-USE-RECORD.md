# AI prompt and use record

## Prompt used

The implementation request was to complete the attached course-registration assessment locally and include the required documents. The assessment asks for a bounded enrollment/drop/waitlist feature, explicit prerequisite and ineligible-waitlist assumptions, focused automated tests, a proportionate design specification, run instructions, and an AI-use record.

## AI contribution

AI was used to inspect the assessment requirements, identify that no supplied starter project was available in the accessible local folders, and draft the minimal in-memory .NET service/CLI, tests, and documentation in this repository.

## Suggestions and decisions

| Suggestion or decision | Outcome | Reason |
|---|---|---|
| Use the assessment's minimal service/CLI fallback when no starter is available | Accepted | No starter project was found in the accessible local locations. |
| Protect the in-memory state with one lock | Accepted | It keeps each enrollment/drop/promotion operation atomic in this single-service prototype. |
| Scan past ineligible waitlist entries while preserving their positions | Accepted | This defines a consistent policy and retains FIFO ordering among eligible learners. |
| Capture prerequisite eligibility when a learner first requests enrollment | Accepted | The fallback has no learner profile store or eligibility-refresh interface; the limitation is documented. |

## Files informed

The AI-assisted design informed `CourseRegistrationService.cs`, `Program.cs`, the focused test suite, `DESIGN.md`, and this record.

## Verification evidence

The test project includes cases for available capacity, full capacity, duplicate enrollment and waitlisting, FIFO promotion, ineligible queue handling, prerequisite failure, invalid and repeated drops, and concurrent enrollment requests.

The application project compiled as part of the test build. A CLI smoke run with one seat enrolled a learner, added another to the waitlist, dropped the first learner, and showed the waitlisted learner promoted into the open seat. The `dotnet test` runner built the test assembly and discovered the test DLL, but it did not return test results in this environment; the run was stopped after it remained unresponsive. Therefore, the automated test cases are present but are not recorded as passing.

Run the independent test check from the repository root with:

```powershell
dotnet test tests/CourseRegistration.Tests/CourseRegistration.Tests.csproj
```

Run this command in the submission environment and record its actual result before submitting. Do not describe the tests as passing unless that command completes successfully.
