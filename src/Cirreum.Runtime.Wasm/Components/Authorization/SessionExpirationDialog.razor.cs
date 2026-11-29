namespace Cirreum.Components.Authorization;

using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Routing;
using Microsoft.AspNetCore.Components.WebAssembly.Authentication;

/// <summary>
/// Prompts the user when their session is about to end, and signs them out when it has.
/// </summary>
/// <remarks>
/// <para>
/// Place one instance in the application's root component. It follows
/// <see cref="ISessionManager.Status"/> and requires session monitoring to be registered.
/// </para>
/// <para>
/// A warning for <see cref="SessionLimit.Idle"/> must be answered with one of the buttons.
/// A warning for <see cref="SessionLimit.Absolute"/> is a notice the user can dismiss.
/// </para>
/// <para>
/// When the session expires the user is sent to <see cref="SessionOptions.LogoutUrl"/>, unless
/// <see cref="SessionOptions.ExpiryBehavior"/> is <see cref="SessionExpiryBehavior.AllowContinue"/>
/// and the session expired for <see cref="SessionLimit.Idle"/>, in which case they are offered
/// the choice to continue.
/// </para>
/// </remarks>
public partial class SessionExpirationDialog : ComponentBase, IDisposable {

	[Inject] private NavigationManager NavigationManager { get; set; } = default!;
	[Inject] private SessionOptions Options { get; set; } = default!;
	[Inject] private ISessionManager SessionManager { get; set; } = default!;

	/// <summary>
	/// Gets or sets the message shown when the session is about to end because of inactivity.
	/// </summary>
	[Parameter] public string IdleWarningMessage { get; set; } = "You will be signed out soon because of inactivity.";

	/// <summary>
	/// Gets or sets the message shown when the session is about to reach its absolute limit.
	/// </summary>
	[Parameter] public string AbsoluteWarningMessage { get; set; } = "Your session is about to reach its maximum length. Save your work.";

	/// <summary>
	/// Gets or sets the message shown when the session has expired and can be continued.
	/// </summary>
	[Parameter] public string ExpiredMessage { get; set; } = "Your session has expired.";

	/// <summary>
	/// Gets or sets the text of the button that extends or continues the session.
	/// </summary>
	[Parameter] public string ContinueButtonText { get; set; } = "Stay signed in";

	/// <summary>
	/// Gets or sets the text of the button that signs the user out.
	/// </summary>
	[Parameter] public string LogoutButtonText { get; set; } = "Sign out";

	/// <summary>
	/// Gets or sets the text of the button that dismisses the absolute-limit notice.
	/// </summary>
	[Parameter] public string DismissButtonText { get; set; } = "OK";

	/// <summary>
	/// Occurs when the user chooses to extend or continue their session.
	/// </summary>
	[Parameter] public EventCallback OnSessionContinued { get; set; }

	/// <summary>
	/// Occurs when the user is about to be signed out, by their choice or because the session expired.
	/// </summary>
	[Parameter] public EventCallback OnSessionEnded { get; set; }

	private static readonly DialogOptions DialogOptions = new() {
		Animation = DialogAnimation.FadeIn(.25),
		Modal = true,
		BackgroundCancel = false,
		HideCloseButton = true
	};

	private Dialog? _dialogRef;
	private bool _rendered;
	private bool _wantOpen;
	private bool _signingOut;
	private bool _absoluteDismissed;
	private IDisposable? _promptHold;
	private Timer? _ticker;

	// What the dialog is showing, captured when it was last brought in line with the session.
	private SessionStatus _status;
	private SessionLimit _limit;
	private TimeSpan _remaining;

	private bool ShowsIdleWarning => this._status == SessionStatus.Warning && this._limit == SessionLimit.Idle;
	private bool ShowsAbsoluteWarning => this._status == SessionStatus.Warning && this._limit == SessionLimit.Absolute;
	private bool ShowsExpired => this._status == SessionStatus.Expired;

	private string Message =>
		this.ShowsExpired ? this.ExpiredMessage
		: this.ShowsAbsoluteWarning ? this.AbsoluteWarningMessage
		: this.IdleWarningMessage;

	private string Countdown =>
		$"{(int)this._remaining.TotalMinutes}:{this._remaining.Seconds:00}";

	// -------------------------------------------------------------------------
	// Lifecycle
	// -------------------------------------------------------------------------

	protected override void OnInitialized() {
		this.SessionManager.StatusChanged += this.OnStatusChanged;
		this.SessionManager.SessionStarted += this.OnSessionStarted;
		this.NavigationManager.LocationChanged += this.OnLocationChanged;
	}

	protected override async Task OnAfterRenderAsync(bool firstRender) {
		if (firstRender) {
			// The session may already be warning or expired: after a reload, for example.
			this._rendered = true;
			await this.SyncAsync();
		}
	}

	public void Dispose() {
		this.SessionManager.StatusChanged -= this.OnStatusChanged;
		this.SessionManager.SessionStarted -= this.OnSessionStarted;
		this.NavigationManager.LocationChanged -= this.OnLocationChanged;
		this.StopTicker();
		this.ReleasePrompt();
	}

	// -------------------------------------------------------------------------
	// Following the session
	// -------------------------------------------------------------------------

	// A session can start without the status passing through Inactive: another user signing
	// in over the first, or a session continued after expiry. What the user dismissed or was
	// sent to do belonged to the session before.
	private void OnSessionStarted() {
		this._absoluteDismissed = false;
		this._signingOut = false;
	}

	// An expired session is acted on when it expires. If that sign-out did not complete — it
	// failed, or the session was already expired on a page the sign-out passes through — the
	// next page the user reaches is where it is acted on again.
	private void OnLocationChanged(object? sender, LocationChangedEventArgs e) {
		_ = this.InvokeAsync(async () => {
			if (!this.IsOnSignOutPath()) {
				this._signingOut = false;
			}
			await this.SyncAsync();
		});
	}

	private void OnStatusChanged(SessionStatus status) {
		// Declared before anything else can run, so that input arriving while the dialog is
		// still opening does not answer the warning for the user.
		this.HoldOrReleasePrompt();
		_ = this.InvokeAsync(this.SyncAsync);
	}

	/// <summary>
	/// Brings the dialog in line with the session.
	/// </summary>
	private async Task SyncAsync() {

		if (!this._rendered) {
			return;
		}

		this._status = this.SessionManager.Status;
		this._limit = this.SessionManager.Limit;
		this._remaining = this.SessionManager.TimeRemaining;
		this.HoldOrReleasePrompt();

		switch (this._status) {

			case SessionStatus.Warning:
				if (this._limit == SessionLimit.Absolute && this._absoluteDismissed) {
					await this.CloseAsync();
				} else {
					await this.OpenAsync();
				}
				// The limit being warned of can change without the status changing, so the
				// ticker keeps reading it for as long as the session is warning.
				this.StartTicker();
				break;

			case SessionStatus.Expired:
				this.StopTicker();
				// Continuing answers an idle expiry only. Past the absolute limit the user
				// signs in again, whatever the application allows.
				if (this.Options.ExpiryBehavior == SessionExpiryBehavior.AllowContinue
					&& this._limit == SessionLimit.Idle) {
					await this.OpenAsync();
				} else {
					await this.CloseAsync();
					await this.SignOutAsync();
				}
				break;

			default:
				this.StopTicker();
				if (this._status == SessionStatus.Inactive) {
					this._absoluteDismissed = false;
					this._signingOut = false;
				}
				await this.CloseAsync();
				break;
		}

		this.StateHasChanged();
	}

	private void HoldOrReleasePrompt() {
		var idleWarning =
			this.SessionManager.Status == SessionStatus.Warning
			&& this.SessionManager.Limit == SessionLimit.Idle;
		if (idleWarning) {
			this._promptHold ??= this.SessionManager.BeginWarningPrompt();
		} else {
			this.ReleasePrompt();
		}
	}

	private void ReleasePrompt() {
		this._promptHold?.Dispose();
		this._promptHold = null;
	}

	private async Task OpenAsync() {
		this._wantOpen = true;
		if (this._dialogRef is not null) {
			await this._dialogRef.ShowAsync();
		}
	}

	private async Task CloseAsync() {
		this._wantOpen = false;
		if (this._dialogRef is not null) {
			await this._dialogRef.HideAsync();
		}
	}

	// The dialog component hides itself when Escape is pressed inside it. This prompt is
	// answered with its buttons, and while it shows, activity does not answer for the user —
	// so a prompt hidden any other way is shown again at once.
	private async Task OnDialogVisibleChanged(bool visible) {
		if (!visible && this._wantOpen && this._dialogRef is not null) {
			await this._dialogRef.ShowAsync();
		}
	}

	// -------------------------------------------------------------------------
	// Countdown
	// -------------------------------------------------------------------------

	private void StartTicker() {
		this._ticker ??= new Timer(
			_ => this.InvokeAsync(this.SyncAsync),
			null,
			TimeSpan.FromSeconds(1),
			TimeSpan.FromSeconds(1));
	}

	private void StopTicker() {
		this._ticker?.Dispose();
		this._ticker = null;
	}

	// -------------------------------------------------------------------------
	// Buttons
	// -------------------------------------------------------------------------

	private async Task HandleContinue() {
		this.SessionManager.ExtendSession();
		await this.OnSessionContinued.InvokeAsync();
		// Extending an idle warning can leave the session warned of its absolute limit, which
		// raises no status change.
		await this.SyncAsync();
	}

	private async Task HandleDismiss() {
		this._absoluteDismissed = true;
		await this.SyncAsync();
	}

	private async Task HandleLogout() {
		await this.CloseAsync();
		await this.SignOutAsync();
	}

	private async Task SignOutAsync() {

		// The dialog is part of every page, including the ones the sign-out itself passes
		// through, where the session is still expired.
		if (this._signingOut || this.IsOnSignOutPath()) {
			return;
		}
		this._signingOut = true;
		this.StopTicker();
		this.ReleasePrompt();

		try {
			await this.OnSessionEnded.InvokeAsync();
		} finally {
			// The user is signed out whatever the application's callback did.
			this.NavigationManager.NavigateToLogout(this.Options.LogoutUrl, this.NavigationManager.BaseUri);
		}
	}

	private bool IsOnSignOutPath() {
		var logoutUrl = this.Options.LogoutUrl;
		if (Uri.TryCreate(logoutUrl, UriKind.Absolute, out _)) {
			return this.NavigationManager.Uri.StartsWith(logoutUrl, StringComparison.OrdinalIgnoreCase);
		}
		// "authentication/logout" is followed by "authentication/logout-callback", and ends at
		// "authentication/logged-out" or "authentication/logout-failed". The sign-in pages
		// beside them are not part of it.
		var path = logoutUrl.TrimStart('/');
		var slash = path.LastIndexOf('/');
		var loggedOut = (slash > 0 ? path[..(slash + 1)] : "") + "logged-out";
		var current = this.NavigationManager.ToBaseRelativePath(this.NavigationManager.Uri);
		return current.StartsWith(path, StringComparison.OrdinalIgnoreCase)
			|| current.StartsWith(loggedOut, StringComparison.OrdinalIgnoreCase);
	}

}
