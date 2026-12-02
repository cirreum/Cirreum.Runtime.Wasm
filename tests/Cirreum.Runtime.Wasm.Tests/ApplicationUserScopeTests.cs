namespace Cirreum.Runtime.Wasm.Tests;

using Cirreum.RemoteServices;
using Cirreum.Runtime;
using Cirreum.Runtime.Security;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.WebAssembly.Authentication;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using System.Net;

/// <summary>
/// The application-user call requests its access token for the scopes the app's own
/// authenticated remote clients state for the same service, and an app whose clients disagree
/// does not build.
/// </summary>
public sealed class ApplicationUserScopeTests {

	private const string ApiScope = "api://orders/access";

	private static readonly Uri ServiceUri = new("https://api.example.com/");
	private static readonly Uri OtherServiceUri = new("https://other.example.com/");

	private sealed class TestUser : IApplicationUser {
		public bool IsEnabled => true;
		public IReadOnlyList<string> Roles => [];
	}

	private sealed class StubDomainEnvironment : IDomainEnvironment {
		public string ApplicationName => "tests";
		public string EnvironmentName => "Development";
		public DomainRuntimeType RuntimeType => default;
	}

	private sealed class StubNavigationManager : NavigationManager {
		public StubNavigationManager() {
			this.Initialize("http://localhost/", "http://localhost/");
		}
		protected override void NavigateToCore(string uri, bool forceLoad) { }
	}

	private sealed class RecordingAccessTokenProvider : IAccessTokenProvider {

		public List<string[]?> Requests { get; } = [];

		public ValueTask<AccessTokenResult> RequestAccessToken() {
			this.Requests.Add(null);
			return ValueTask.FromResult(Token());
		}

		public ValueTask<AccessTokenResult> RequestAccessToken(AccessTokenRequestOptions options) {
			this.Requests.Add(options.Scopes?.ToArray());
			return ValueTask.FromResult(Token());
		}

		private static AccessTokenResult Token() => new(
			AccessTokenResultStatus.Success,
			new AccessToken { Value = "token", Expires = DateTimeOffset.UtcNow.AddHours(1) },
			null,
			null);

	}

	private sealed class OkHandler : HttpMessageHandler {
		protected override Task<HttpResponseMessage> SendAsync(
			HttpRequestMessage request,
			CancellationToken cancellationToken) =>
			Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK));
	}

	private static (IClientDomainApplicationBuilder Builder, RecordingAccessTokenProvider Tokens) NewApplication() {
		var tokens = new RecordingAccessTokenProvider();
		var services = new ServiceCollection();
		services.AddLogging();
		services.AddSingleton<IDomainEnvironment>(new StubDomainEnvironment());
		services.AddScoped(_ => new AuthorizationMessageHandler(tokens, new StubNavigationManager()));
		services
			.AddHttpClient(ApplicationUserClient.ClientName)
			.ConfigurePrimaryHttpMessageHandler(() => new OkHandler());

		var builder = Substitute.For<IClientDomainApplicationBuilder>();
		builder.Services.Returns(services);
		return (builder, tokens);
	}

	// Sends one request through the application-user client and returns the scopes its token
	// was requested for.
	private static async Task<string[]?> RequestedScopesAsync(
		IClientDomainApplicationBuilder builder,
		RecordingAccessTokenProvider tokens) {

		await using var provider = builder.Services.BuildServiceProvider();
		var client = provider
			.GetRequiredService<IHttpClientFactory>()
			.CreateClient(ApplicationUserClient.ClientName);

		using var response = await client.GetAsync("_cirreum/application-user");

		return tokens.Requests.Should().ContainSingle().Subject;
	}

	private static RemoteServiceOptions Service(Uri serviceUri, params string[] scopes) => new() {
		ServiceUri = serviceUri,
		ServiceScopes = [.. scopes]
	};

	[Fact]
	public async Task The_token_is_requested_for_the_scopes_of_the_client_for_the_same_service() {
		var (builder, tokens) = NewApplication();
		builder.AddRemoteClient("orders", Service(ServiceUri, ApiScope));
		builder.AddApplicationUser<TestUser>(ServiceUri);

		var scopes = await RequestedScopesAsync(builder, tokens);

		scopes.Should().BeEquivalentTo([ApiScope]);
	}

	[Fact]
	public async Task A_client_registered_after_the_application_user_still_supplies_the_scopes() {
		var (builder, tokens) = NewApplication();
		builder.AddApplicationUser<TestUser>(ServiceUri);
		builder.AddRemoteClient("orders", Service(ServiceUri, ApiScope));

		var scopes = await RequestedScopesAsync(builder, tokens);

		scopes.Should().BeEquivalentTo([ApiScope]);
	}

	[Fact]
	public async Task Without_a_client_for_the_service_no_scopes_are_named() {
		var (builder, tokens) = NewApplication();
		builder.AddApplicationUser<TestUser>(ServiceUri);

		var scopes = await RequestedScopesAsync(builder, tokens);

		scopes.Should().BeNullOrEmpty();
	}

	[Fact]
	public async Task A_client_for_another_service_is_not_consulted() {
		var (builder, tokens) = NewApplication();
		builder.AddRemoteClient("other", Service(OtherServiceUri, "api://other/access"));
		builder.AddApplicationUser<TestUser>(ServiceUri);

		var scopes = await RequestedScopesAsync(builder, tokens);

		scopes.Should().BeNullOrEmpty();
	}

	[Fact]
	public async Task A_client_that_requests_no_token_is_not_consulted() {
		var (builder, tokens) = NewApplication();
		var anonymous = Service(ServiceUri, "api://ignored/access");
		anonymous.AuthorizationHeader = AuthorizationHeaderSettings.None;
		builder.AddRemoteClient("public", anonymous);
		builder.AddRemoteClient("orders", Service(ServiceUri, ApiScope));
		builder.AddApplicationUser<TestUser>(ServiceUri);

		var scopes = await RequestedScopesAsync(builder, tokens);

		scopes.Should().BeEquivalentTo([ApiScope]);
	}

	[Fact]
	public async Task Clients_stating_the_same_scopes_in_another_order_or_case_agree() {
		var (builder, tokens) = NewApplication();
		builder.AddRemoteClient("orders", Service(ServiceUri, "api://orders/read", "api://orders/write"));
		builder.AddRemoteClient("billing", Service(ServiceUri, "API://orders/WRITE", "api://orders/read"));
		builder.AddApplicationUser<TestUser>(ServiceUri);

		BuildCheck(builder).Should().NotThrow();
		var scopes = await RequestedScopesAsync(builder, tokens);

		scopes.Should().BeEquivalentTo(["api://orders/read", "api://orders/write"]);
	}

	[Fact]
	public void Clients_stating_different_scopes_for_the_service_fail_the_build() {
		var (builder, _) = NewApplication();
		builder.AddRemoteClient("orders", Service(ServiceUri, ApiScope));
		builder.AddApplicationUser<TestUser>(ServiceUri);
		builder.AddRemoteClient("billing", Service(ServiceUri, "api://billing/access"));

		var compose = () => DomainApplicationBuilder.ComposeServices(
			builder, new ConfigurationBuilder().Build(), null);

		compose.Should().Throw<InvalidOperationException>()
			.WithMessage("*'orders'*'billing'*https://api.example.com/*different ServiceScopes*");
	}

	[Fact]
	public void Differing_scopes_without_an_application_user_do_not_fail_the_build() {
		var (builder, _) = NewApplication();
		builder.AddRemoteClient("orders", Service(ServiceUri, ApiScope));
		builder.AddRemoteClient("billing", Service(ServiceUri, "api://billing/access"));

		BuildCheck(builder).Should().NotThrow();
	}

	// The check the builder runs first when it composes the application's services.
	private static Action BuildCheck(IClientDomainApplicationBuilder builder) =>
		() => HostingExtensions.ValidateApplicationUserScopes(builder.Services);

}
