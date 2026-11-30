namespace Cirreum.Demo.Client.Samples;

using Cirreum.Runtime.Security;
using Cirreum.Security;
using Cirreum.State;
using System.Security.Claims;

/// <summary>
/// Signs the demo's user in and out without an identity provider.
/// </summary>
/// <remarks>
/// Does what the framework's claims factory does when a real sign-in completes: sets the
/// user, then tells everything that follows the user that it changed.
/// </remarks>
internal static class DemoSignIn {

	public static void SignIn(ClientUser user, IStateManager stateManager) {
		user.SetEnrichmentCompleted();
		user.SetAuthenticatedPrincipal(new ClaimsPrincipal(new ClaimsIdentity(
			[
				new Claim(ClaimTypes.NameIdentifier, "demo-user-1"),
				new Claim(ClaimTypes.Name, "John Doe"),
				new Claim(ClaimTypes.Email, "j.d@example.com")
			],
			"FakeAuth")));
		stateManager.NotifySubscribers<IUserState>(user);
	}

	public static void SignOut(ClientUser user, IStateManager stateManager) {
		user.SetAnonymous();
		stateManager.NotifySubscribers<IUserState>(user);
	}

}
