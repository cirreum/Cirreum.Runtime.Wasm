namespace Cirreum.Demo.Client.Samples;

using Cirreum.Security;
using System.Security.Claims;

/// <summary>
/// A stand-in for a signed-in user, so the session demo can run without an identity provider.
/// </summary>
public sealed class DemoSessionUser : UserStateBase {

	public DemoSessionUser(bool signedIn) {
		if (!signedIn) {
			return;
		}
		this._identity = new ClaimsIdentity(
			[
				new Claim("sub", "demo-user"),
				new Claim("oid", "demo-user"),
				new Claim("name", "Demo User")
			],
			authenticationType: "demo",
			nameType: "name",
			roleType: "roles");
		this._principal = new ClaimsPrincipal(this._identity);
		this._profile = new UserProfile(this._principal, TimeZoneInfo.Local.Id);
		this._isAuthenticated = true;
	}

	public override bool IsAuthenticationComplete => true;

}
