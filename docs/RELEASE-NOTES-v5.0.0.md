# Cirreum.Runtime.Wasm 5.0.0 — A session warning the user has to answer

## Why this release exists

`Cirreum.Services.Wasm` 2.0.0 rebuilt session monitoring so that an idle timeout holds in a
suspended tab, across a reload, and against an absolute limit. This release brings the two
session components in this package in line with it.

## What's new

### One component instead of two

`SessionActivityMonitor` is removed. Calling `AddSessionMonitoring()` is now the whole of turning
session monitoring on: it watches the page for activity itself. Previously an application that
enabled session monitoring but did not place the component had no input counted at all.

```razor
<SessionExpirationDialog />
```

### The dialog warns before the session ends

It used to open once the session had expired, and count down to a sign-out. It now opens when
the session enters its warning period, shows the time that remains, and signs the user out when
the session expires.

### An idle warning has to be answered

While the dialog shows an idle warning, moving the pointer, typing, and HTTP calls do not extend
the session. "Stay signed in" does. The dialog cannot be closed with Escape, by clicking outside
it, or from its header.

### A notice for the absolute limit

A session about to reach its absolute limit cannot be extended, so the dialog shows a notice —
the time remaining, and a reminder to save work — that the user can close and carry on.

### It acts on the session as it finds it

After a reload into a session that is already warning or expired, the dialog shows the warning
or signs the user out. If a sign-out does not complete, the next page the user reaches sends
them to it again.

## Parameters

| Parameter | Default |
|---|---|
| `IdleWarningMessage` | "You will be signed out soon because of inactivity." |
| `AbsoluteWarningMessage` | "Your session is about to reach its maximum length. Save your work." |
| `ExpiredMessage` | "Your session has expired." |
| `ContinueButtonText` | "Stay signed in" |
| `LogoutButtonText` | "Sign out" |
| `DismissButtonText` | "OK" |
| `OnSessionContinued`, `OnSessionEnded` | — |

`ShowCountdown`, `AutoLogoutSeconds`, `CustomTimeoutMessage`, `ShowDialog()`, and `HideDialog()`
are removed. The length of the countdown is the limit's `Warning` in `SessionOptions`.

## Compatibility

Breaking for applications that use session monitoring: a component is removed, and the dialog's
parameters and timing change. Nothing outside session monitoring changes.

## See also

- [MIGRATION-v5.md](MIGRATION-v5.md)
- [CHANGELOG.md](CHANGELOG.md)
