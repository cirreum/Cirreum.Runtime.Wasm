# Backlog

Deferred work for **Cirreum.Runtime.Wasm**. Items here are tracked but not yet ready
to ship — either because the cost outweighs the benefit in isolation, or
because they're waiting on a forcing function (a related change, a consumer
upgrade, a coordinated multi-repo rollout).

## How this file works

- Each item is a `###` heading so it can be linked to and parsed.
- Each item declares **`SemVer:`** (`Patch` | `Minor` | `Major` | `Unspecified`),
  **`Trigger:`** (the human-readable condition that will make it ready), and
  **`Noted:`** (the date the item was added). Write them one per line, with or
  without a leading `- ` bullet — both parse:

  ```markdown
  ### A short imperative title

  **SemVer:** Patch
  **Trigger:** What will make this ready.
  **Noted:** 2026-01-01

  What the work is and why it was deferred.
  ```
- The Cirreum DevOps release scripts (`PatchRelease`, `MinorRelease`,
  `MajorRelease`) surface items at-or-below the requested bump level so the
  operator can decide whether to fold them in before tagging.
- Items that ship: move from this file to `docs/CHANGELOG.md` under
  `[Unreleased]`. Items that grow into design discussions: promote to an ADR.
- **File cross-repo work in the repo where it *starts*** — the lowest layer in the
  chain — not only where the symptom is felt. Releases climb bottom-up, so an item
  filed only at the top surfaces after every rung it depends on has already shipped.

## Queued

_No queued items._

### Empty the deferred log when validation fails

**SemVer:** Patch
**Trigger:** The next release of this package, on `Cirreum.Logging.Deferred` 1.0.123 or later.
**Noted:** 2026-12-19

`ValidateDeferredLogs` throws and leaves its messages in the queue, which the whole process shares. Another application
built in the same process, as in a test run, then fails because of them. Build the error text, empty the queue with
`NullLogger.Instance.FlushDeferredLogs()`, then throw.

### Take Cirreum.Services.Wasm 2.0.3

**SemVer:** Patch
**Trigger:** The Runtime layer of the .NET 11 move, or the next release of this package.
**Noted:** 2026-12-19

2.0.3 updates the presence as soon as a user signs in, instead of up to a minute later. Confirmed on 2026-12-19 with a copy of
the sample application, a real Entra redirect and Graph: the presence was set 0.3 to 0.8 seconds after the sign-in.

`Cirreum.Runtime.Wasm.Msal` needs a patch afterwards, for the applications to get the fix.

### Move to Domain 6.0

**SemVer:** Major
**Trigger:** The Runtime.Wasm .NET 11 branch.
**Noted:** 2026-12-19

- `ApplicationUserClient` passes `activitySource: null` to `RemoteClient`, which no longer has that parameter.
- A request timeout arrives as a failed result with a `TimeoutException`. Check how the application user load reports it.
- `ClientUser` and `InitializationOrchestrator` need the read-only profiles of `Cirreum.Kernel` 3.0.
