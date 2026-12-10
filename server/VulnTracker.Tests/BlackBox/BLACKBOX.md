# Black-box tests

Run only this suite: `dotnet test --filter "Technique=BlackBox"`

All tests go through HTTP with `WebApplicationFactory` (in-memory database, fake login).

---

## 1. Set SLA target: `PUT /api/sla`

**Requirement.** A PM sets the number of days within which a finding of a given severity must be handled. Severity is Low, Medium, High or Critical. Days is 1 to 365.

The two inputs are independent, so the simple procedure from the videos applies: one invalid input at a time, the other kept valid.

### ECT

| Input | Valid classes | Invalid classes |
|---|---|---|
| Severity | V1: one of Low, Medium, High, Critical | I1: unknown word, I2: a number that is not a severity |
| Days | V2: 1 to 365 | I3: below 1, I4: above 365 |

### BVT (days)

| Test case | Days | Class | Expected |
|---|---|---|---|
| 1 | 0 | I3, just below min | 400 |
| 2 | 1 | V2, min | 200 |
| 3 | 365 | V2, max | 200 |
| 4 | 366 | I4, just above max | 400 |

### Severity test cases

| Test case | Severity | Class | Expected |
|---|---|---|---|
| 5 | High | V1 | 200 |
| 6 | urgent | I1 | 400 |
| 7 | 99 | I2 | 400 |

Test case 7 is expected to fail until the bug is fixed. A numeric severity is accepted by the parser and then crashes the service (500). It was found by thinking of "a number" as its own equivalence class.

Implemented in `SlaApiTests`: `Days_BoundaryValues` (1-4), `Severity_EquivalenceClasses` (5-7), plus one behaviour test (new value is returned by the list, other severities keep defaults).

---

## 2. Create finding: `POST /api/findings`

**Requirement.** Title is required, at most 200 characters. Description and affected asset are required. CVSS score is optional, between 0.0 and 10.0. Severity is one of the four values.

### ECT and BVT

| Input | Valid | Invalid | Boundary test values |
|---|---|---|---|
| Title length | 1 to 200 | 0 (empty), more than 200 | 0, 1, 200, 201 |
| CVSS score | 0.0 to 10.0, or omitted | below 0.0, above 10.0 | -0.1, 0.0, 10.0, 10.1, omitted |
| Description | not empty | empty | empty |
| Affected asset | not empty | empty | not tested separately, it uses the same required-field check as description |

Implemented in `CreateFindingApiTests`: `Title_LengthBoundaries`, `CvssScore_Boundaries`, `MissingDescription_ReturnsBadRequest`, plus `ValidFinding_CanBeCreatedAndFetched` and `UnknownId_ReturnsNotFound`.

---

## 3. Who may do what

**Requirement** (README role table).

| Role | Rights |
|---|---|
| analyst | view, create, update and assign findings |
| developer | view findings, update the ones assigned to them |
| pm | everything an analyst can, plus set SLA targets and view the audit log |
| auditor | read only, including the audit log |

### Decision table: update a finding

| Rule | R1 | R2 | R3 | R4 | R5 | R6 |
|---|---|---|---|---|---|---|
| Caller | analyst | pm | developer | developer | auditor | not logged in |
| Finding assigned to caller | n/a | n/a | yes | no | n/a | n/a |
| **Result** | 200 | 200 | 200 | 403 | 403 | 401 |

One test case per rule: `PermissionsDecisionTableApiTests.UpdateFinding` (6 rows).

### Decision table: other actions

Analyst and PM have the same rights on create and assign, and developer and auditor are both denied, so one allowed and one denied role is enough per action (one test per equivalence class of roles).

| Action | Allowed role used | Denied role used |
|---|---|---|
| Create finding | analyst (201) | developer (403) |
| Assign finding | pm (200) | auditor (403) |
| Set SLA | pm (200) | analyst (403) |
| View audit log | auditor (200) | developer (403) |

Implemented in `OtherActions` (8 rows) and `Anonymous_IsRejected` (not logged in gets 401 on the findings list).

---

## Limits

- The ranges (1 to 365 days, 200 characters) are written down in the API contract, not in a separate requirements document.
- Search filters (`?text=`, `?asset=`) are not tested here. They use a Postgres-only function, so they need a real database.
