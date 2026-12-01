# Design specification

## Service boundary

`CourseRegistrationService` owns the state and rules for one course offering. It exposes `Enroll`, `Drop`, and `GetSnapshot`. The console program is a thin interactive adapter; it does not own or mutate registration state directly.

## Data and API

- Offering capacity is a positive integer fixed at service construction.
- Enrolled learners are stored by learner ID in a case-insensitive set.
- Waitlist entries store learner ID and the prerequisite result captured at the original request, in insertion order.
- IDs are trimmed and compared case-insensitively. Empty or whitespace IDs are rejected.
- Enrollment and drop methods return explicit result enums and readable messages rather than throwing for ordinary invalid requests.

## Invariants

1. Enrolled count never exceeds capacity.
2. A learner ID occurs at most once across enrolled and waitlisted state.
3. Only learners marked prerequisite-eligible are enrolled or promoted.
4. Dropping a learner not currently enrolled never changes state.
5. A successful drop promotes the earliest eligible waitlist entry, if one exists.

## Prerequisite and waitlist policy

Eligibility is treated as a snapshot captured at the first enrollment request. An eligible learner takes an open seat or joins the queue if the offering is full. An ineligible learner is rejected when a seat is open; if the course is full, the learner may join the waitlist with an ineligible snapshot. During promotion, the service scans from the front, skips ineligible entries without removing or reordering them, and promotes the first eligible learner. This preserves skipped learners' original queue position, though eligibility changes are outside this prototype's scope.

Duplicate enrollment requests do not update a waitlist entry's eligibility or position. A repeat request returns `AlreadyEnrolled` or `AlreadyWaitlisted`.

## Concurrency and persistence

All state reads and mutations are protected by one private lock. This makes enrollment, dropping, promotion, and snapshots atomic for this single in-memory service. The lock is suitable for the bounded prototype; a production service would use a database transaction or equivalent serialization and persistent uniqueness constraints. No persistence is included.

## Tradeoffs and limitations

The service stores no learner profile or prerequisite evidence, only the eligibility decision supplied by the caller. Eligibility cannot be refreshed for queued learners. The implementation handles one offering and has no authentication, API, database, or frontend. These boundaries match the assessment's scope.
