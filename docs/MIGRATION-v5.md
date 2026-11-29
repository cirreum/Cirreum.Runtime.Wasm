# Cirreum.Runtime.Wasm v5.0.0 — Migration Guide

> **From:** v4.x &nbsp;•&nbsp; **To:** v5.0.0

## Why v5

Session monitoring is the only area that changed.

`Cirreum.Services.Wasm` 2.0.0 rebuilt session monitoring: a session's status is read from the
clock, it runs under an idle limit, an absolute limit, or both, and it watches the page for
activity itself. Two components in this package sat on top of the old model. One is no longer
needed and is removed; the other is rebuilt to warn the user before the session ends, where it
previously told them after.

**If your application does not use session monitoring, nothing in this release affects it.**

Read the [`Cirreum.Services.Wasm` v2 migration guide](https://github.com/cirreum/Cirreum.Services.Wasm/blob/main/docs/MIGRATION-v2.md)
alongside this one. It covers the options, the session manager, and the behaviours that changed
by default.

---

## Breaking Changes — Find/Replace Table

### `SessionActivityMonitor`

| v4.x | v5.0 | Notes |
|---|---|---|
| `<SessionActivityMonitor />` | remove | `AddSessionMonitoring()` watches the page. |
| Not placing the component, so that input did not count | `options.Idle!.TrackUserActivity = false` | **Default changes behaviour:** input now counts without it. |
| `AutoStart`, `StartMonitoring()`, `StopMonitoring()` | removed | Monitoring follows the session. |
| `BaseCompletionThrottleMs`, `BaseEngagementThrottleMs`, `MinThrottleMs`, `MaxThrottleMs`, `UseStageBasedThrottling` | removed | Input is reported at most once every five seconds. |
| `OnActivityDetected`, `OnMonitorStarted`, `OnMonitorStopped` | removed | |

### `SessionExpirationDialog`

| v4.x | v5.0 | Notes |
|---|---|---|
| `ShowCountdown="true"` | remove | The countdown is always shown. |
| `AutoLogoutSeconds="30"` | `options.Idle!.Warning = TimeSpan.FromSeconds(30)` | The countdown is the warning period, which ends in the sign-out. At least 20 seconds. |
| `CustomTimeoutMessage` | `IdleWarningMessage`, `AbsoluteWarningMessage`, `ExpiredMessage` | One for each thing the dialog can say. |
| `SessionOptions.SessionTimeoutMessage` | the same three parameters | Removed from the options. |
| `ContinueButtonText` (default "Continue") | `ContinueButtonText` (default "Stay signed in") | |
| `LogoutButtonText` (default "Logout") | `LogoutButtonText` (default "Sign out") | |
| `dialog.ShowDialog()`, `dialog.HideDialog()` | removed | The dialog follows the session. |
| `OnSessionContinued`, `OnSessionEnded` | unchanged | |

---

## What the Dialog Does Now

| Session | Dialog |
|---|---|
| Warning of its idle limit | Opens with the time remaining, "Stay signed in", and "Sign out". It stays until one is chosen. |
| Warning of its absolute limit | Opens as a notice with the time remaining, "OK", and "Sign out". "OK" closes it and the user carries on; the session still ends at its limit. |
| Active again | Closes. |
| Expired | Signs the user out through `SessionOptions.LogoutUrl`. |
| Expired, with `ExpiryBehavior = AllowContinue`, for its idle limit | Offers "Stay signed in" and "Sign out". |

Three things follow from the first row, and are deliberate:

- **Moving the pointer over the dialog does not close it.** While it shows an idle warning,
  input and HTTP calls do not extend the session. Only "Stay signed in" does.
- **The dialog cannot be dismissed** with Escape, by clicking outside it, or from its header.
- **An unanswered warning ends in a sign-out**, whatever the user was doing behind it.

---

## Migration Walkthrough

### 1. Update the package reference

```xml
<PackageReference Include="Cirreum.Runtime.Wasm" Version="5.0.0" />
```

### 2. Update the root component

```razor
@* Before *@
<SessionActivityMonitor />
<SessionExpirationDialog ShowCountdown="true"
                         AutoLogoutSeconds="30"
                         OnSessionContinued="OnUserContinued" />

@* After *@
<SessionExpirationDialog OnSessionContinued="OnUserContinued" />
```

### 3. Move the timing to the options

The dialog no longer has its own timer. How long the user is warned is the limit's `Warning`:

```csharp
builder.AddEntraAuth(...)          // or the OIDC equivalent
    .AddSessionMonitoring(options => {
        options.Idle = new() {
            Timeout = TimeSpan.FromMinutes(30),
            Warning = TimeSpan.FromMinutes(2)
        };
    });
```

In v4 the session expired and *then* the user had `AutoLogoutSeconds` to continue. In v5 the
warning comes out of the timeout, not after it: a 30-minute timeout with a 2-minute warning
warns at minute 28 and signs out at minute 30.

### 4. Check code that read the session

Code that used `ISessionManager` directly — `CurrentStage`, `SessionStageChanged`, the
parameterless `SessionExpired` — follows the `Cirreum.Services.Wasm` guide.

### 5. Verify

```powershell
dotnet build
```

Then check by hand, with a short timeout: leave the application idle until the warning shows;
move the pointer and confirm it stays; choose "Stay signed in"; leave it again and let it sign
you out.

---

## What Didn't Change

- Everything outside session monitoring: the application bootstrap, remote clients,
  authentication, state and view models, and the Static Web Apps configuration.
- `AddSessionMonitoring(...)` on the authentication builders.
- `SessionExpirationDialog`'s place in the root component, and its two callbacks.

## Downstream Package Impact

A package that renders `SessionActivityMonitor`, or sets a removed parameter on
`SessionExpirationDialog`, follows the tables above. A package that documents or references
`SessionOptions` members follows the `Cirreum.Services.Wasm` guide.
