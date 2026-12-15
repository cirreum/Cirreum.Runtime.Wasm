# Changelog

All notable changes to this project will be documented in this file.

The format is based on [Keep a Changelog](https://keepachangelog.com/en/1.1.0/),
and this project adheres to [Semantic Versioning](https://semver.org/spec/v2.0.0.html).

## [Unreleased]

## [5.1.0] - 2026-12-14

### Added

- The package adds a global using to the consuming application for `Cirreum.Runtime`. It takes
  effect when the application has `ImplicitUsings` enabled.

## [5.0.6] - 2026-12-14

### Updated

- Updated NuGet packages (.NET 10.0.16 security servicing wave).

## [5.0.5] - 2026-12-02

### Fixed

- **The application-user call could be sent with a token for the wrong resource.**
  `AddApplicationUser<TUser>(serviceUri)` requested its access token with no scopes of its own,
  so the identity provider's defaults decided the audience. Under MSAL those defaults include
  Microsoft Graph's `User.Read`, the token came back for Graph, and the service answered `401`
  on every sign-in. The token is now requested for the `ServiceScopes` of the app's
  authenticated remote clients registered for the same `ServiceUri`, in whichever order they
  and `AddApplicationUser` are called. An app with no such client, or none stating scopes,
  behaves as before.

  Those clients have to agree. If two authenticated clients for that service state different
  scopes, building the application throws an `InvalidOperationException` naming both. Scopes
  are compared as a set, ignoring case and order. A client with a pre-configured or suppressed
  `Authorization` header requests no token and is not part of the comparison.

## [5.0.4] - 2026-11-30

### Updated

- `Cirreum.Components.WebAssembly` 2.5.0 → 2.5.1. A `NavListItemDivider` that follows the
  navbar has the same padding on a wide page as one with `IsReactive="false"`.

## [5.0.3] - 2026-11-30

### Fixed

- **`ThemeModeSelector` and `ThemeNameSelector` did not follow a change made elsewhere.** When
  anything other than the selector changed the theme — a control on a settings page calling
  `IThemeStateManager` — the selector kept its old icon and its check mark on the old item. Both
  read the theme state without subscribing to it, so they re-rendered only on their own clicks.
  They now subscribe. The check mark also needed the dropdown fix in
  `Cirreum.Components.WebAssembly` 2.4.0.
- **`AppRouteView` did not recognise an authentication route that carried a query string or a
  fragment.** It read the route's action from the whole address, so `login-callback?code=…`
  was not `login-callback`. An identity provider returns to the callback routes with its
  response in one or the other, so those routes kept the "Starting application..." splash
  text instead of "Signing in..." or "Logging out...", and a route a flow finishes at would not
  have ended the splash if it carried a query string. The action is now read from the path alone.
- **README: theme controls.** The Theme Management section showed a `ThemeSelector` component
  that does not exist. It now shows `ThemeModeSelector` and `ThemeNameSelector`, says that
  they are navbar items, and shows how to build theme controls for a settings or profile page
  from `IThemeState`, `IThemeStateManager`, `ThemeMode`, and `ColorSchemes`.

### Updated

- `Cirreum.Components.WebAssembly` 2.3.0 → 2.5.0.

## [5.0.2] - 2026-11-30

### Fixed

- **An application that never called `AddClientState` could not start.** The runtime's own
  services — theming, the initialization orchestrator, the document state, the session manager —
  are built on client state, and only the application's `AddClientState` call registered it.
  Without that call the host failed with a list of services it could not construct. The runtime
  now registers client state itself. Every registration is a try-add, so what an application
  registers through its own `AddClientState`, before or after, stands; an application that
  calls it only to register its own state is unaffected.

### Updated

- The registrations every application receives are now made in one internal method, so the test
  suite can build and validate an application's container with and without optional features
  such as session monitoring.

## [5.0.1] - 2026-11-30

### Updated

- **`Cirreum.Services.Wasm`** — `2.0.0` → `2.0.1`. Take this if you took 5.0.0: on 2.0.0 an
  application that does not call `AddSessionMonitoring` failed to start, because the session
  manager the startup scan registers could not be constructed.

## [5.0.0] - 2026-11-29

### Breaking

- **`SessionActivityMonitor` is removed.** `AddSessionMonitoring()` now watches the page for
  activity itself (`Cirreum.Services.Wasm` 2.0.0), so there is nothing for the component to do.
  Remove `<SessionActivityMonitor />` from the root component. Its parameters — `AutoStart`, the
  throttle settings, `UseStageBasedThrottling`, and the `OnActivityDetected`,
  `OnMonitorStarted`, and `OnMonitorStopped` callbacks — go with it; whether input counts is
  `SessionOptions.Idle.TrackUserActivity`.
- **`SessionExpirationDialog` warns before the session ends, not after.** It opened when the
  session expired and counted down `AutoLogoutSeconds` to a sign-out. It now opens when the
  session enters its warning period, counts down the time that remains, and signs the user out
  when the session expires. `ShowCountdown`, `AutoLogoutSeconds`, `CustomTimeoutMessage`, and the
  public `ShowDialog()` and `HideDialog()` methods are removed; the length of the countdown is
  the limit's `Warning` in `SessionOptions`.
- **The dialog's button texts default to "Stay signed in" and "Sign out".** They were
  "Continue" and "Logout". `ContinueButtonText` and `LogoutButtonText` keep their names.
- **Session options changed shape** in `Cirreum.Services.Wasm` 2.0.0: limits are configured as
  `SessionOptions.Idle` and `SessionOptions.Absolute`. See that package's migration guide.

### Added

- **`SessionExpirationDialog` messages** — `IdleWarningMessage`, `AbsoluteWarningMessage`, and
  `ExpiredMessage`, one for each thing the dialog can be telling the user.
- **A notice for the absolute limit.** A session about to reach its absolute limit shows a notice
  with the time remaining that the user can dismiss (`DismissButtonText`, default "OK") and
  carry on working, since nothing they do extends it.

- **`CSP0014` — a template with no placeholder.** A custom `staticwebapp.config.template.json`
  that does not carry the `__CSP__` placeholder gives the generated policy nowhere to go: the
  build passed and the site deployed with the template's own header, or with none. Generation
  now warns, saying which of the two will happen. As with the other codes, `NoWarn` accepts it
  and `WarningsAsErrors` makes it fatal.

### Changed

- **An idle warning has to be answered.** While the dialog shows an idle warning, moving the
  pointer, typing, and HTTP calls do not extend the session; "Stay signed in" does. The dialog
  cannot be closed with Escape, by clicking outside it, or from its header.
- **The dialog acts on the session as it finds it.** A dialog created while the session is
  already warning or expired — after a reload, for example — shows the warning or signs the user
  out, where it previously waited for an event that had already been raised.
- **An expired session is acted on until the user is signed out.** If the sign-out does not
  complete, the next page the user reaches sends them to it again.
- **Continuing after expiry is offered for an idle expiry only.** With
  `ExpiryBehavior = AllowContinue`, a session that reached its absolute limit signs the user out.

### Fixed

- **`FluentValidationValidator` threw when a field of another object changed.** Field validation
  handed whatever object the changed field belonged to to the validator for the form's model,
  which throws for any other type (`Cannot validate instances of type …`). Two ordinary forms
  reached it: an input bound to an object inside the model — a nested object, or a row in a
  list (`@bind-Value="entry.On"`) — and an input given `Value` and `ValueChanged` with no
  `ValueExpression`, whose field is on the input itself.
- **Fields of objects inside the model are validated as they are edited.** When such a field
  changes, the model is validated with its own validator and the field shows what that found for
  it: the rules the model declares for a nested object or for each item of a list. A field those
  rules do not reach, or one that belongs to no part of the model, gets no message.
- **A failure on a nested property is shown on its input.** Validating the whole form filed a
  failure such as `Owner.Email` or `Options[1].Label` on the form's model under that path, where
  no input or `ValidationMessage` looks for it. It is now filed on the object that owns the
  property — the field the input identifies — so it appears beside the input, and a field shows
  the same message when it is edited as when the form is submitted. A model that implements
  `IFieldIdentifierProvider` still decides its own fields. A failure on a list element itself
  (`Tags[0]`) stays on the model under its path.

### Updated

- **`Cirreum.Services.Wasm`** — `1.1.11` → `2.0.0`.
- Updated NuGet packages (.NET 10.0.15 servicing wave).

### Migration

See [MIGRATION-v5.md](MIGRATION-v5.md).

## [4.1.0] - 2026-10-27

### Added

- **Risk-based CSP diagnostics.** An app or environment policy that materially widens the
  security posture now produces an MSBuild warning with a stable `CSP00xx` code, attributed
  to the policy file and directive that made the addition: unsafe keywords on script
  directives, broad wildcards, scheme-only sources, any widening of `object-src`, `base-uri`
  or `default-src`, third-party script origins, and static nonces. Routine additions — API
  origins, CDNs, identity-provider frames, `*.subdomain` wildcards, `data:` images — produce
  nothing, and the framework baseline's own choices are never reported. The build does not
  fail over policy content; an app suppresses an accepted warning with `NoWarn` or makes one
  fatal with `WarningsAsErrors`. The two existing overlay-selection warnings in the targets
  carry codes too (`CSP0101`, `CSP0102`), so the same mechanism covers a team that requires an
  environment overlay in CI. Codes and their triggers are listed in the README.
- **Policy syntax validation.** A keyword written without quotes (`script-src unsafe-inline`)
  fails generation (`CSP0901`): the browser reads it as a host named `unsafe-inline`, so the
  policy looks hardened and grants nothing. Unknown directive names (`CSP0010`), sources on a
  valueless directive (`CSP0011`) and unknown quoted keywords (`CSP0013`) warn, since browsers
  silently ignore all three.
- **The generated `staticwebapp.config.json` is parsed before it is written** (`CSP0902` on
  failure). Static Web Apps rejects a config it cannot parse at deployment time, long after the
  build that produced it has passed.
- **Generator test suite.** `tests\Cirreum.Runtime.Wasm.Tests\Swa` drives the shipped script
  under every PowerShell on the machine (`pwsh` and Windows PowerShell 5.1 where present) and
  covers merging, normalization, every diagnostic code, inline-script hashing, the opt-out
  path and both output guards. The generator previously had no tests; the four fixes shipped
  in 3.0.0 and 4.0.4 each went out without one.

### Fixed

- **`GetFooterHeight` reads a `double`.** The JavaScript returns `offsetHeight` plus two parsed
  margins, which is fractional for any rem-based margin, and the C# side deserialized it as an
  `int`, which throws on a fraction. `Menu` calls it on every open.
- **System theme changes are followed on a fresh browser.** The monitor's callback compared a
  value the JavaScript read from `localStorage` to `"auto"`; on a browser that had never stored
  a preference that value was `null`, so an OS theme switch while the app was open was ignored
  until the user picked a mode. The decision now rests on `IThemeState.Mode`, and the applied
  mode is recorded in state as `RefreshAppliedMode` already did.
- `ForceUpdatePopperJS` is gone with its interface member (it took an `int` where popper ids are
  strings, so it never matched; nothing called it). The three `SetElementHeight`/`SetElementMaxHeight`/`SetElementMaxHeightFromScrollHeight`
  overloads call `InvokeVoid` rather than reading an `int` from a function that returns nothing.
  The bounding-rect accessors return `DomRect?`, matching what the JavaScript always returned.

### Changed

- **Every module-scoped interop call goes through a guarded accessor.** A call made before
  `InitializeAsync` has completed now fails with a message naming the cause rather than a null
  reference, or in two cases a silent no-op.
- **Interop contract test.** `JSAppModuleContractTests` reads the exported functions of
  `cirreum-interop.ts` from the sibling `Cirreum.Components.WebAssembly` checkout and checks
  that every identifier `JSAppModule` invokes is exported with a compatible argument count, and
  that every export is invoked. It is a no-op where the sibling checkout is absent.
- **`'none'` is removed from a merged directive that gains other sources** (`CSP0009`), instead
  of being emitted alongside them. The browser ignored it in that position, so enforcement is
  unchanged; the generated header no longer reads `object-src 'none' https://…`.
- **`report-to` is replaced, not unioned** (`CSP0012` when a lower-precedence value is
  overridden). It takes a single reporting group; two values is an invalid directive.
- **The generated header is deterministic.** Sources within each directive are now sorted,
  ordinally, alongside the directive names that already were. A deployment diff shows only
  real policy changes, and two build agents with different cultures emit the same bytes.
- **Diagnostics from the generator surface as MSBuild warnings and errors.** The script writes
  them in MSBuild's canonical format, which `Exec` parses, so they appear in the error list and
  in CI annotations rather than as plain log lines. A failure now exits with a coded error
  line instead of a PowerShell stack trace.
- The baseline's comments no longer claim it is same-origin only; it names the one external
  host the framework loader fetches fonts from, and explains why it is permitted there rather
  than in every app's policy.

### Updated

- **`Cirreum.Components.WebAssembly`** — `1.0.51` → `2.0.0`. The interop contract this runtime
  implements: `IThemeModeChangedRef.ModeChanged(bool)`, nullable bounding rects,
  `ForceUpdatePopperJS` removed, and the module-side fixes to the mouse-button listener, scroll
  position, breakpoint monitor and scrollbar detection. Also carries the keyboard-activated
  `Menu` placement, the DataGrid column-chooser toggle, and links inside DataGrid rows
  navigating again.

## [4.0.4] - 2026-10-26

### Fixed

- **The framework CSP baseline now declares `connect-src 'self'` explicitly.** The baseline
  relied on `default-src 'self'` to cover the runtime's fetches of `_framework/*`. That fallback
  only applies while `connect-src` is absent: the first app or environment policy that declares
  `connect-src` for its API origin replaced the fallback outright, and because the baseline had
  no `connect-src` entry for the merge to union with, `'self'` was lost and the app could not
  download `blazor.boot.json` or its assemblies. Apps that worked around this by adding
  `connect-src 'self'` to their own `csp.policy` can remove that line.

## [4.0.3] - 2026-10-26

### Updated

- Re-pinned against the host-invocation wave: **`Cirreum.Domain`** 5.1.1, **`Cirreum.AuthenticationProvider`** 3.2.3, **`Cirreum.Services.Server`** 1.7.0, **`Cirreum.Services.Serverless`** 1.0.65, **`Cirreum.Services.Wasm`** 1.1.11 — where referenced.

## [4.0.2] - 2026-10-25

### Updated

- Updated NuGet packages.

## [4.0.1] - 2026-08-29

### Updated

- Re-pinned `Cirreum.Domain` `5.0.0` → `5.0.1`, which carries `Cirreum.Contracts` 6.0.0. That
  release renamed `RemoteConnectionTokenRequest` to `RemoteConnectionCredentialRequest`, so
  `SessionRemoteConnectionCredentialSource` names the new type. Signature and behaviour are
  otherwise unchanged; an application that implements `IRemoteConnectionCredentialSource` itself
  takes the rename from `Cirreum.Contracts` directly.

## [4.0.0] - 2026-08-25

### Breaking

* **The connection credential source requests the scopes the connection declares, and supplies
  nothing when it declares none.** In 3.0.0 the source called `RequestAccessToken()` with no
  options, which returns a token for the host's *default* scopes. On Entra those are
  `openid`, `profile`, `email`, `offline_access` and `User.Read` — all Microsoft Graph. A
  Graph-audience token is rejected by a first-party API, so the framework's own default could not
  authenticate a hub on the application's own backend, and the rejection surfaced at the server as
  an application authentication fault rather than as a credential aimed at the wrong resource.

  Adding the API scope to the host's defaults does not fix it either: a single token cannot span
  two resources, so Entra errors rather than degrading.

  A connection now names its audience, and gets a token for it:

  ```csharp
  builder.AddRemoteConnection<ChatConnection>(options => {
      options.EndpointUri = new Uri("https://api.contoso.com/hubs/chat");
      options.Scopes = ["api://contoso/access_as_user"];
  });
  ```

  A connection declaring no scopes receives no credential and a warning naming it, so the connect
  fails with a stated cause instead of presenting a token for an audience nobody asked for. An
  application that was relying on the host defaults declares them explicitly.

* **`AccessTokenRemoteConnectionTokenSource` becomes `SessionRemoteConnectionCredentialSource`**,
  implementing `IRemoteConnectionCredentialSource` (`Cirreum.Contracts` 5.0.0). The type is
  internal; applications registering their own source implement the new interface. Interaction is
  still never raised from a handshake — a token needing a redirect yields no credential and a
  warning.

### Updated

- `Cirreum.Domain` 5.0.0, `Cirreum.Services.Wasm` 1.1.8.
- Updated NuGet packages.

## [3.0.0] - 2026-08-25

### Added

* **Outbound remote connections receive the session's access token.** A
  `IRemoteConnectionTokenSource` backed by the host's `IAccessTokenProvider` is registered
  wherever the application authenticates, so a connection from `Cirreum.RemoteConnections.*`
  presents the signed-in user's credential without the application wiring one. A no-auth
  application registers nothing — there is no token provider to read — and an application
  registering its own source keeps it.

  The source returns no token when one cannot be obtained without user interaction. A
  connection resolving a credential is mid-handshake, often on a background reconnect, and a
  redirect raised from there would navigate the application away from what the user was doing.

* **`CirreumPwshExecutable`** — the PowerShell executable used to run the SWA config
  generator is now an overridable property, defaulting to `powershell` on Windows and `pwsh`
  elsewhere as before. Apps can force PowerShell 7 on Windows, or point at an absolute path
  on an agent where neither name is on `PATH`. It was previously private and unconditional,
  so an app-supplied value was discarded.
* **The SWA / CSP build feature is documented in the README** — policy file conventions, the
  environment overlay and how to select it, inline-script hashing, template replacement, and
  the full property list. The feature shipped without any README coverage.

### Breaking

* **A Content-Security-Policy is now applied to every published Blazor WebAssembly app.**
  The framework baseline previously applied only when the app had created
  `Properties\csp.policy` or a `csp.{Env}.policy` overlay; without one the header was omitted
  entirely. The baseline now always applies, with app and environment policies merging on top
  as before. **An app that publishes without a policy file and loads anything cross-origin
  will have those requests blocked after upgrading** — the baseline permits same-origin
  resources only. Declare the app's API, CDN, font host and any other third-party origin in
  `Properties\csp.policy`, or set `<CirreumGenerateCsp>false</CirreumGenerateCsp>` to emit no
  policy at all.
* **Apps that already supply a policy inherit the hardened baseline.** `object-src 'none'`
  replaces the previous fallback to `default-src 'self'`, so `<object>`, `<embed>` and
  `<applet>` are blocked, and `upgrade-insecure-requests` rewrites `http://` subresource
  requests to `https://`. An app needing objects adds `object-src` sources of its own: source
  lists union, and per the CSP specification a list containing `'none'` alongside other
  sources ignores the `'none'`.

### Changed

* **The baseline policy is hardened**, following Microsoft's published CSP guidance for
  client-side Blazor: adds `base-uri 'self'` (which does not fall back to `default-src`, so it
  was previously unrestricted), `object-src 'none'`, `img-src 'self' data:` for the inline
  images Blazor templates and component libraries emit, and `upgrade-insecure-requests`.
  Microsoft's `connect-src 'none'` is deliberately not adopted — it would block every API
  call, and Cirreum apps call APIs through `RemoteClient`. The baseline now carries comments
  explaining why `'wasm-unsafe-eval'` and `'unsafe-inline'` are present and what an app is
  expected to supply itself.

### Fixed

* **Environment CSP overlays are no longer skipped silently.** `dotnet publish` sets neither
  `EnvironmentName` nor `CspEnvironmentName`, so an app that had added `csp.{Env}.policy`
  files published with base + app policy only and no indication its overlays were ignored.
  The build now warns when overlay files are present but no environment resolved, and
  separately when an environment resolved but its overlay file is missing — the latter
  catching filename case mismatches, which pass on Windows and fail on Linux agents. An
  environment is deliberately not assumed on the app's behalf: applying the wrong overlay is
  worse than applying none.
* **The `__CSP__` placeholder no longer survives into the generated config.** When no policy
  applied, the placeholder entry was stripped by a case-sensitive pattern that also required
  the placeholder to be the entire header value. A template spelling the header
  `"content-security-policy"`, or decorating the value (`"__CSP__; report-uri /r"`), matched
  nothing — and the generator still exited successfully, so the build shipped
  `Content-Security-Policy: __CSP__`: a header that reads as configured but cannot be parsed.
  The header name is now matched case-insensitively (including `-Report-Only`) and the value
  may carry surrounding text. If the placeholder survives anyway, generation fails instead of
  writing the file. Affects apps supplying their own `staticwebapp.config.template.json`; the
  built-in template was never affected.
* **Valueless directives no longer fail the build.** `upgrade-insecure-requests` and
  `block-all-mixed-content` carry no source list, and the parser read their (absent) sources
  with an out-of-range index — a terminating error under `Set-StrictMode`, so any policy
  containing one aborted generation. They now parse, and emit as the bare directive name.
* **A comment in a `.policy` file no longer deletes the directive beneath it.** The parser
  recognised `#` and `//` comment lines, but split the file on `;` before testing for them,
  so a comment and the directive following it formed one chunk that was discarded together.
  A policy opening with a comment therefore lost its first directive silently — losing
  `default-src` this way removes the fallback for every directive not otherwise specified.
  Comment lines are now removed before the file is split. The shipped baseline policy is
  now commented, explaining why `'wasm-unsafe-eval'` and `'unsafe-inline'` are present.
* **The SWA config generator runs under Windows PowerShell 5.1 again.** The script contained
  em-dashes but no byte-order mark, so PowerShell 5.1 decoded it as ANSI, turning one of them
  into a smart quote that terminated a string literal mid-script and failed the parse. Since
  the MSBuild target invokes `powershell` on Windows, publish failed outright there while
  succeeding on `pwsh`. The script is now pure ASCII and carries a BOM.

## [2.1.0] - 2026-08-20

### Added

- **Interface-typed remote clients: `AddRemoteClient<TClient, TImplementation>`.** Registers a
  remote client resolved by service type — typically an interface — and implemented by a
  concrete typed client, so components inject `IOrdersApi` and tests substitute it without the
  manual forwarding registration. Added to the two canonical typed forms (configure and
  pre-built options); the named-only overloads register no typed client and are unchanged. The
  `HttpClient` name defaults to `TImplementation`, not `TClient`: naming it after the service
  type would rename the client the moment an app moved from a concrete registration to an
  interface-typed one, silently detaching any configuration keyed on the old name.
- **The client user state declares `SubjectKind.Human`.** A WebAssembly session always has a
  person at it — unlike the authentication boundary, that is knowable client-side without
  consulting a scheme declaration — so `IUserState.SubjectKind` now reports `Human` for an
  authenticated client user instead of `Unknown`. An anonymous client user reports `Unknown`,
  as before.

### Changed

- **`custom*` canonicalization now runs from `Cirreum.Kernel`.** The local copy relocated to
  the Kernel in 2.1.0 is deleted, and the principal factory calls
  `CustomClaimCanonicalizer.Canonicalize(identity, excludeRoles: false)` — the client posture,
  which aliases minted roles because the token is the only source of roles a browser session
  has and client role claims gate rendering rather than authorization. Behaviour is unchanged;
  the type was internal, so no application surface moves. The canonicalizer's test suite ported
  to the Kernel alongside the type.

### Updated

- Updated NuGet packages (`Cirreum.Domain` 4.2.5, `Cirreum.Services.Wasm` 1.1.6,
  `Cirreum.Components.WebAssembly` 1.0.49, `AspNetCore.SassCompiler` 1.103.0).

## [2.0.1] - 2026-08-04

### Breaking

- **`AppRouteView.NotAuthorizedContent` → `NotAuthorized`, `AuthorizingContent` →
  `Authorizing`.** The two pass-through fragments now match both the `AuthorizeRouteView`
  parameters they forward to and the bare state-name convention of the component's own
  `NotProvisioned` / `Disabled` states (Blazor's own idiom for state views:
  `Authorized` / `NotAuthorized` / `Found` / `NotFound`). Markup using the old names fails
  at compile time. Shipped in the same-day pre-adoption window as the 2.0.0 major
  (`-AllowBreakingPatch`).

### Fixed

- **`AppRouteView` still probed for the removed `IApplicationUserResolver`** to decide whether
  the application-user states apply — under the new `AddApplicationUser<TUser>` registration
  the probe always answered no, so `NotProvisioned` and `Disabled` were unreachable and the
  router went straight to `Ready` with a null application user — the exact outcome 2.0.0
  exists to fix. The probe now checks for the framework bootstrap client, via
  `IServiceProviderIsService` so no client is constructed to answer a presence question.
  A registration test suite now guards the seam.
- **The named remote-client registry was process-static.** A second service collection in the
  same process (a test host, a second builder) found names already claimed by the first and
  silently skipped its own registrations — `AddRemoteClient`/`AddApplicationUser` bound but
  reached nothing in that container, and the double-registration guard never fired. The
  registry is now keyed per service collection; within one application's composition the
  dedupe and conflicting-options refusal behave exactly as before.

## [2.0.0] - 2026-08-04

### Breaking

- **`AddApplicationUserResolver<TResolver>()` (both overloads) removed**, replaced by
  `AddApplicationUser<TUser>(Uri serviceUri)`. Apps no longer write a client-side
  `IApplicationUserResolver` at all: the framework fetches the caller's own application user
  from the server's bootstrap endpoint (`GET /_cirreum/application-user`, mapped
  automatically by `Cirreum.Runtime.Server` 1.2.0). The old client-side path called the
  app's own authorizable operations, so the disabled gate denied the very read meant to
  discover disablement — a disabled subscriber was shown the "not provisioned" screen with
  an error toast. See `MIGRATION-v2.md`.
- **`InitializationOrchestrator` resolves the framework's bootstrap client**, not
  `IApplicationUserResolver` — a hand-registered client resolver implementation no longer
  participates in initialization.

### Added

- **`AddApplicationUser<TUser>(Uri)`** — registers the app's user type and the framework
  client that calls the bootstrap endpoint. Rides the standard remote-service pipeline
  (default `AuthorizationMessageHandler`, the app's default token scopes); single
  registration enforced per the single-IdP-client invariant. `204` from the endpoint maps to
  a null application user, so "no record" and "disabled record" are finally distinct:
  `ViewState.Disabled` renders for the first time.
- **Build-time deferred-log validation.** The WASM builder now fails `Build` when
  configuration-time checks wrote Warning-or-worse deferred entries — previously the WASM
  host had no deferred-log flusher or validator, so errors like Domain's dead-operations
  check (operations that will be denied on every dispatch) were silently dropped and the app
  started looking healthy. Mirrors the server builder's identical check.

### Updated

- Re-pinned `Cirreum.Domain` `4.1.0` → `4.2.0` (the shared `ApplicationUserEndpoint.Route`
  constant + the 401/403 problem-details message fix in `RemoteClient`),
  `Cirreum.Services.Wasm` `1.1.2` → `1.1.3`, `Cirreum.Components.WebAssembly` `1.0.45` →
  `1.0.46` (Cirreum spine 4.2.0 wave).

## [1.2.4] - 2026-07-31

### Updated

- Updated NuGet packages (Cirreum spine 4.0.1 wave: `Cirreum.Domain` 4.0.1 / `Cirreum.AuthenticationProvider` 2.0.3 / `Cirreum.Services.*` repins).

## [1.2.3] - 2026-07-30

### Updated

- Updated NuGet packages — picks up the `Cirreum.Domain` 3.0.0 authorization-enforcement wave
  (fail-open operation-authorization fix + `IPolicyAuthorizer` rename) through the re-pinned
  spine/service packages; see Cirreum.Domain `MIGRATION-v3.md`.

## [1.2.2] - 2026-07-29

### Updated

- Updated NuGet packages.

## [1.2.1] - 2026-07-28

### Updated

- Updated NuGet packages.

## [1.2.0] - 2026-07-27

### Changed

- **Follows the `IPageState` → `IBrowserDocumentState` rename in `Cirreum.Contracts` 2.0.0.**
  `ConfigurePageState` becomes `ConfigureDefaultDocumentState`, and `AppPageTitle` injects
  `IBrowserDocumentState`, reading `DocumentTitlePrefix` / `DocumentTitleSeparator` /
  `DocumentTitleSuffix` in place of the `PageTitle*` members.

  **Not breaking for this package.** `ConfigureDefaultDocumentState` is `sealed class` with no
  access modifier — internal — and `AppPageTitle`'s only public member is its `ChildContent`
  parameter, which is unchanged: `<AppPageTitle>…</AppPageTitle>` renders exactly as before. The
  renamed interface is public, but it belongs to `Cirreum.Contracts`, which went **2.0.0** to
  signal it. Applications that inject `IPageState` themselves migrate against the Contracts
  migration guide, not this one.

### Updated

- Updated NuGet packages.

## [1.1.1] - 2026-07-24

### Updated

- Updated NuGet packages.

## [1.1.0] - 2026-07-24

### Fixed

- A repeated `CreateUserAsync` for the same user inside the 30-second deduplication window
  previously skipped identity mapping and claims extension entirely — but still returned that
  unprocessed principal as Blazor's authentication state. On MSAL (where role claims exist only
  through `MapIdentity`) the authentication state silently lost every role until the next call
  outside the window, and it diverged from the `IUserState` principal. The claim transforms now
  always run, and the window deduplicates only state publication (rebuilding `UserProfile` and
  re-notifying `IUserState` subscribers) — atomically, never mutating `ClientUser` without
  notifying. The deduplication key is now the user id plus a fingerprint of the processed
  claims, so an identical duplicate call skips re-publication while any content change — a
  refreshed role, different extender output — publishes in full within the window. The
  fingerprint (order-insensitive, including the identity's name/role claim-type configuration)
  records exactly what was published: a persistently failing optional transform dedupes like any
  other identical content instead of re-publishing on every duplicate call, and a later recovery
  republishes automatically because the claim content changes. An interrupted publication is
  never recorded, so the next call retries.
- A JSON `null` member on the remote user account no longer produces an empty-string claim
  (the upstream factory copy carried a dead null-check).

### Added

- Provisioned `custom*` claims are now canonicalized to their native names during authentication.
  `CommonClaimsPrincipalFactory` aliases every `custom*` token claim to its native name before any
  `IClaimsExtender` runs, splitting a `custom*` array claim (which arrives as a single JSON-array
  string) into individual claims so `IsInRole` works. `customRoles` / `customName` alias to the
  identity's configured `RoleClaimType` / `NameClaimType` (so `IsInRole` and `Identity.Name` resolve
  whatever the provider named them); every other `custom*` claim uses its derived name
  (`customTenant` → `tenant`). The
  step is purely additive and idempotent — it never removes a claim and never adds an exact
  `(type, value)` duplicate, so when both a native claim and its minted `custom*` counterpart are
  present both survive; resolving that precedence stays the application's decision in its own
  `IClaimsExtender`. An alias preserves the source claim's issuer, original issuer, and
  properties (value type pinned to String), and the value policy mirrors the provisioning
  contract — arrays are non-blank string arrays, so null, empty, and non-string entries are
  dropped and an empty scalar mints nothing. It is inert when the token carries no `custom*`
  claims. Pairs with the server-side provisioning mint in `Cirreum.IdentityProvider`
  2.0.0 and the `Cirreum.Identity.EntraExternalId` / `Cirreum.Identity.Oidc` adapters.

## [1.0.52] - 2026-07-20

### Updated

- Updated NuGet packages.

## [1.0.51] - 2026-07-19

### Updated

- Updated NuGet packages.

## [1.0.50] - 2026-07-11

### Fixed

- Corrected packaging of the Static Web Apps build assets so the `buildTransitive/Cirreum.Runtime.Wasm.targets` auto-import actually fires for consumers. The `PackagePath="buildTransitive\"` trailing separator packed the assets under a `buildTransitive//` double-slash path on the Linux packer, so NuGet did not recognize the conventionally-named `.targets` (NU5129) — consumers silently received no `staticwebapp.config.json`/CSP generation. Each asset now uses an explicit forward-slash package path. Also suppressed NU5110/NU5111 for `SwaConfig-CspGen.ps1`, which is invoked by the targets via `<Exec>` at consumer build time (not a NuGet install-time hook).

## [1.0.49] - 2026-07-11

### Fixed

- Made the `MinifyJavaScript` build task's `NUglify.dll` reference version-independent by deriving it from the NuGet-generated `$(PkgNUglify)` path property (via `GeneratePathProperty`) instead of a hardcoded package-version path. The hardcoded `1.21.17` path did not track the `NUglify` `PackageReference` when it was bumped to `1.21.18`, so the CI build failed to resolve the assembly on a clean package cache — **no NuGet artifact landed for 1.0.48**; this release (1.0.49) is the first published since 1.0.47.

## [1.0.48] - 2026-07-11

### Updated

- Updated NuGet packages (`NUglify` 1.21.17 → 1.21.18).

## [1.0.47] - 2026-07-08

### Updated

- Updated NuGet packages as part of the lower-layer changes.

## [1.0.46] - 2026-07-06

### Updated

- Updated NuGet packages.

## [1.0.45] - 2026-07-04

### Fixed

- **Dropped the `Cirreum.AuthenticationProvider` reference in favor of a direct `Cirreum.Domain` reference.** `IUserProfileEnrichmentBuilder`/`ClaimsUserProfileEnricher` (used by `HostingExtensions.ProfileEnrichment.cs`) relocated to `Cirreum.Contracts`/`Cirreum.Domain` (host-agnostic profile enrichment, not an Authentication-track concern). Referencing `Cirreum.Domain 1.2.0` directly (rather than relying transitively on `Cirreum.Services.Wasm`'s older pin) ensures the resolved version actually carries these types. No `using` changes needed — both types live in the root `Cirreum` namespace, already visible from `Cirreum.Runtime` without qualification.

## [1.0.44] - 2026-07-04

### Fixed

- **Added the missing explicit `Cirreum.AuthenticationProvider` reference.** This repo's own source (`HostingExtensions.ProfileEnrichment.cs`: `IUserProfileEnrichmentBuilder`, `ClaimsUserProfileEnricher`) has always used `Cirreum.AuthenticationProvider` types, but only ever compiled by riding transitively on legacy `Cirreum.Core` through an old `Cirreum.Services.Wasm` pin. Now that `Cirreum.Services.Wasm`/`Cirreum.Components.WebAssembly` have cut over to the foundation-reset packages (Core-free), this repo needs — and now has — its own direct reference.
- **`InitializationOrchestrator` no longer calls the removed `IUserState.Identity`.** That property was deliberately dropped from the reset's `UserStateBase`/`IUserState` in favor of casting `Principal.Identity` (documented on `IUserState.Principal`) — this repo's profile-enrichment call site hadn't been updated to the new pattern. Switched to `(ClaimsIdentity)clientUser.Principal.Identity!`.

### Updated

- Updated NuGet packages (`Cirreum.Components.WebAssembly` → 1.0.40, `Cirreum.Services.Wasm` → 1.0.27 — completes this repo's transitive Tier-2 foundation cutover; `AspNetCore.SassCompiler` → 1.101.0; `Microsoft.AspNetCore.Components.WebAssembly` → 10.0.9).

## [1.0.43] - 2026-05-10

### Updated

- Updated NuGet packages.

## [1.0.41] - 2026-05-01

Explicitly enforces the **single-IdP-client invariant** at registration
time — Cirreum WASM hosts bind to exactly one IdP, so only one
`IApplicationUserResolver` may be registered. Pairs with the
`Cirreum.Core 5.0.0` dependency bump.

Per-scheme `IApplicationUserResolver` dispatch is a server-side concern
where multi-IdP fan-in is the common case (see `Cirreum.Services.Server`
and `Cirreum.Runtime.Authorization` releases). On the client side it
would be vestigial complexity, so this release deliberately keeps WASM
resolution simple: one registration, one resolver, no dispatch.

### Fixed

- **`HostingExtensions.AddApplicationUserResolver` now fails fast on a
  second registration.** Previously `TryAddScoped` silently ignored a
  second call, leaving the first registration in effect — the kind of
  quiet bug that produces "I registered MyResolver, why is OldResolver
  firing?" debugging sessions. Both overloads (type and factory) now
  throw `InvalidOperationException` on a duplicate registration, with an
  error message naming the single-IdP-client invariant and pointing at
  the escape hatch (`o.UserOptions.AuthenticationType` + a composite
  resolver) for the rare host that genuinely needs multi-IdP dispatch on
  the client side. Hosts with exactly one registered resolver are
  unaffected.

### Updated

- **`Cirreum.Core`** — `4.0.2` → `5.0.1` (transitive major bump). Picks up
  `AuthenticationContextKeys` and `IApplicationUserResolver.Scheme`.

### Migration

**Existing single-resolver apps — no code change required.**

**Apps that previously called `AddApplicationUserResolver<T>()` twice
will now throw at startup.** Pre-5.0 the second call was silently ignored
(`TryAddScoped` semantics), so the first registration won and any
"replacement" attempt produced no error and no effect. Either remove the
duplicate registration, or — if you actually need to swap implementations
at startup based on configuration — pick the resolver type *before*
calling `AddApplicationUserResolver` rather than calling it twice.

**Resolver `Scheme` value (server hosts only):** Cirreum.Core 5.0 added
`IApplicationUserResolver.Scheme` to support per-scheme dispatch on
multi-IdP server hosts. WASM resolvers should leave it at the default
(`null`); the orchestrator no longer reads `Scheme` and the registration
extension allows only one resolver, so the property is unused on this
side.
