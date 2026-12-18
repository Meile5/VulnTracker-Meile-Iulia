# White-box tests

Run only this suite: `dotnet test --filter "Technique=WhiteBox"`

Coverage numbers for each suite: `dotnet test --filter "Technique=WhiteBox" --collect:"XPlat Code Coverage"`

These are unit tests. They call the classes directly, with no HTTP and no database. Dependencies are mocked with Moq.

| Unit under test | Technique shown | Test class |
|---|---|---|
| `FindingAuthorizationHandler.HandleRequirementAsync` | node/edge coverage, MCC, cyclomatic complexity | `FindingAuthorizationHandlerTests` |
| `FieldEncryptor` constructor and `Decrypt` | loop coverage, edge coverage | `FieldEncryptorTests` |
| `FindingService.UpdateAsync` | MCC on repeated compound conditions, path explosion | `FindingServiceUpdateTests` |

---

## 1. FindingAuthorizationHandler

```csharp
if (req.Name != FindingOperations.Update.Name) return Task.CompletedTask;       // node 1
var userId = ctx.User.FindFirstValue("sub") ?? ...NameIdentifier;                // node 3

if (ctx.User.IsInRole(Roles.Analyst) || ctx.User.IsInRole(Roles.PM))             // nodes 4, 5
    ctx.Succeed(req);                                                            // node 6
else if (ctx.User.IsInRole(Roles.Developer) && userId is not null                // nodes 7, 8
         && finding.AssigneeId == userId)                                        // node 9
    ctx.Succeed(req);                                                            // node 10
return Task.CompletedTask;                                                       // node 11
```

### Program graph

Every condition is its own node, because MCC needs them separate.

```mermaid
flowchart TD
    N1{"1: other operation?"} -->|true| N2["2: return"]
    N1 -->|false| N3["3: userId = sub ?? NameIdentifier"]
    N3 --> N4{"4: Analyst?"}
    N4 -->|true| N6["6: Succeed"]
    N4 -->|false| N5{"5: PM?"}
    N5 -->|true| N6
    N5 -->|false| N7{"7: Developer?"}
    N7 -->|true| N8{"8: userId not null?"}
    N7 -->|false| N11["11: return"]
    N8 -->|true| N9{"9: assignee == userId?"}
    N8 -->|false| N11
    N9 -->|true| N10["10: Succeed"]
    N9 -->|false| N11
    N6 --> N11
    N10 --> N11
    N2 --> X(("exit"))
    N11 --> X
```

### Cyclomatic complexity

- Nodes N = 12 (11 plus the exit), edges E = 17.
- V(G) = E - N + 2 = 17 - 12 + 2 = **7**.
- Check: 6 conditions (1, 4, 5, 7, 8, 9) + 1 = 7.
- If each `if` counts as one decision regardless of `||`/`&&`, the result is 4. If the `??` on node 3 also counts, it is 8 (that fallback is not tested here). Use the convention the teacher uses.

So 7 independent paths are needed, and the test set below has exactly 7 (P1 to P7).

### Test cases and coverage

| Test | Input | Edges covered | Result |
|---|---|---|---|
| P1 | other operation | 1-2, 2-X | not succeeded |
| P2 | analyst | 1-3, 3-4, 4-6, 6-11, 11-X | succeeded |
| P3 | pm | 4-5, 5-6 | succeeded |
| P4 | auditor | 5-7, 7-11 | not succeeded |
| P5 | developer, no id, finding unassigned | 7-8, 8-11 | not succeeded |
| P6 | developer, finding is someone else's | 8-9, 9-11 | not succeeded |
| P7 | developer, own finding | 9-10, 10-11 | succeeded |

- **Node coverage:** P1 to P7 visit all 12 nodes.
- **Edge coverage:** P1 to P7 cover all 17 edges.
- **Loop coverage:** not applicable, there is no loop.

### MCC

Node 4-5: `Analyst || PM`

| Analyst | PM | Outcome | Covered by |
|---|---|---|---|
| T | T | true | same path as T/F (PM is never evaluated), no separate test |
| T | F | true | P2 |
| F | T | true | P3 |
| F | F | false | P4 |

Node 7-9: `Developer && userId not null && assignee == userId`

| Developer | userId not null | assignee == userId | Outcome | Covered by |
|---|---|---|---|---|
| T | T | T | true | P7 |
| T | T | F | false | P6 |
| T | F | T | false | P5 (same path as the next row) |
| T | F | F | false | P5 |
| F | T | T | false | P4 (same path as the next three rows) |
| F | T | F | false | P4 |
| F | F | T | false | P4 |
| F | F | F | false | P4 |

Because `||` and `&&` short-circuit, 4 + 8 = 12 truth table rows collapse to 6 distinct evaluation paths (P2-P7 - P4 covers the "neither" row of both tables at once, so it is not 3 + 4 separately), plus P1 for the operation guard above, giving 7 tests - matching the cyclomatic complexity.

### What the code adds over the role table

P2, P3, P4, P6 and P7 are the same cases the black-box decision table already has. P1 and P5 only come from reading the code:

- **P5:** a developer with no id on an unassigned finding. Without the `userId is not null` check, `null == null` would let them update it.
- **P1:** the guard for other operations.

---

## 2. FieldEncryptor

### Constructor

```csharp
foreach (var k in config.GetSection("Crypto:Keys").GetChildren())   // loop
{
    var key = Convert.FromBase64String(k.Value ?? "");
    if (key.Length != 32) throw ...;                                // decision A
    _keys[k.Key] = key;
}
_currentKeyId = config["Crypto:CurrentKeyId"] ?? throw ...;         // decision B
if (!_keys.ContainsKey(_currentKeyId)) throw ...;                   // decision C
```

Decisions: loop, A, B, C. **V(G) = 4 + 1 = 5.**

| Test | Loop iterations | Decision outcome |
|---|---|---|
| `Constructor_WithNoKeys_Throws` | 0 | C true |
| `Constructor_WithOneKey_Works` | 1 | A false, B false, C false |
| `Constructor_WithSeveralKeys_Works` | 2 | same, loop repeated |
| `Constructor_WithKeyThatIsNot32Bytes_Throws` | 1 | A true |
| `Constructor_WithoutCurrentKeyId_Throws` | 1 | B true |

Loop coverage: zero, one and several iterations. Edge coverage: both outcomes of every decision.

### Decrypt

```csharp
if (!stored.StartsWith(Prefix)) return stored;                          // decision D
var parts = stored.Split(':', 3);
if (parts.Length != 3 || !_keys.TryGetValue(parts[1], out var key))    // decisions E, F
    throw ...;
... aes.Decrypt(...)                                                    // fails if the field name does not match
```

Decisions: D, E, F. **V(G) = 3 + 1 = 4.**

| Test | D | E (parts != 3) | F (key unknown) | Outcome |
|---|---|---|---|---|
| `Decrypt_PlainText_PassesThrough` | true | | | returns the input |
| `Decrypt_WithMalformedValue_Throws` | false | true | not evaluated | throws |
| `Decrypt_WithUnknownKeyId_Throws` | false | false | true | throws |
| `EncryptThenDecrypt_ReturnsTheOriginal` | false | false | false | decrypts |

`Encrypt` has no decisions, so V(G) = 1.

---

## 3. FindingService.UpdateAsync

Four fields are updated one after the other, each with the same shape:

```csharp
if (X && Y) { changes.Add(...); field = ...; }    // x4: title, description, status, severity
if (changes.Count > 0) { audit + save }           // final decision
```

Conditions: 4 x 2 + 1 = 9, so **V(G) = 10**.

Walking all paths would need 2^5 = 32 tests. MCC and edge coverage only need 3, because the four blocks are independent. Each `X && Y` has three evaluation paths: X false, X true with Y false, both true.

| Test | X (value given) | Y (differs from current) | `changes.Count > 0` |
|---|---|---|---|
| `NothingProvided_ChangesNothing` | false (all four) | not evaluated | false |
| `SameValuesProvided_ChangesNothing` | true (all four) | false | false |
| `AllFieldsChanged_...` | true | true | true |

These three tests give MCC for all four compound conditions and both outcomes of the final decision.

Moq is used to check that nothing is written when nothing changes, and that exactly one audit entry and one save happen when something does.

---

## Black-box vs white-box in this project

| Found by | What |
|---|---|
| Black-box | A numeric severity ("99") crashes the SLA endpoint. It came from treating "a number" as an equivalence class. |
| White-box | The `null == null` case for developers (P5), and the fact that `UpdateAsync` has 32 paths but needs only 3 tests. |

Black-box tests check that the app does what was asked. White-box tests check that every branch and condition in the code has been exercised.