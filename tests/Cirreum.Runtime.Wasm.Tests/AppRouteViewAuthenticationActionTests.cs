namespace Cirreum.Runtime.Wasm.Tests;

using Cirreum.Components;

/// <summary>
/// The route view recognises an authentication route by its path alone. An identity provider
/// returns to the callback routes with its response in the query string or the fragment, and
/// that must not hide which route it is.
/// </summary>
public sealed class AppRouteViewAuthenticationActionTests {

	private const string BasePath = "authentication";

	[Theory]
	[InlineData("authentication/login", "login")]
	[InlineData("authentication/logout", "logout")]
	[InlineData("authentication/login-callback", "login-callback")]
	[InlineData("authentication/logged-out", "logged-out")]
	[InlineData("Authentication/Login", "Login")]
	public void A_route_under_the_base_path_gives_its_action(string relativePath, string expected) {
		AppRouteView.GetAuthenticationAction(relativePath, BasePath).Should().Be(expected);
	}

	[Theory]
	[InlineData("authentication/login-callback?code=abc&state=xyz", "login-callback")]
	[InlineData("authentication/login-callback#code=abc&state=xyz", "login-callback")]
	[InlineData("authentication/logout-callback?state=xyz", "logout-callback")]
	[InlineData("authentication/login-failed?message=denied", "login-failed")]
	[InlineData("authentication/login?returnUrl=%2Forders%2F5", "login")]
	[InlineData("authentication/login?returnUrl=/authentication/logout", "login")]
	public void The_query_string_and_fragment_are_not_part_of_the_action(string relativePath, string expected) {
		AppRouteView.GetAuthenticationAction(relativePath, BasePath).Should().Be(expected);
	}

	[Theory]
	[InlineData("authentication")]
	[InlineData("authentication/")]
	[InlineData("authentication?x=1")]
	public void The_base_path_itself_has_an_empty_action(string relativePath) {
		AppRouteView.GetAuthenticationAction(relativePath, BasePath).Should().BeEmpty();
	}

	[Theory]
	[InlineData("")]
	[InlineData("orders")]
	[InlineData("authentication-settings")]
	[InlineData("authentication-settings/login")]
	[InlineData("orders?returnUrl=authentication/login")]
	[InlineData("orders/authentication/login")]
	public void A_route_outside_the_base_path_has_no_action(string relativePath) {
		AppRouteView.GetAuthenticationAction(relativePath, BasePath).Should().BeNull();
	}

	[Theory]
	[InlineData("authentication/")]
	[InlineData("/authentication")]
	[InlineData("/authentication/")]
	public void Slashes_around_the_base_path_do_not_matter(string basePath) {
		AppRouteView.GetAuthenticationAction("authentication/login", basePath).Should().Be("login");
	}

	[Fact]
	public void A_base_path_of_more_than_one_segment_is_matched_whole() {
		AppRouteView.GetAuthenticationAction("account/auth/login-callback?code=abc", "account/auth")
			.Should().Be("login-callback");
		AppRouteView.GetAuthenticationAction("account/authentication", "account/auth")
			.Should().BeNull();
	}

}
