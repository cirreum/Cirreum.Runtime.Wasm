namespace Cirreum.Runtime.Wasm.Tests;

using Cirreum.Authorization;
using Cirreum.Runtime;
using Cirreum.State;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.WebAssembly.Hosting;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.JSInterop;

/// <summary>
/// The container an application ends up with can be built: every service the runtime
/// registers is constructible from what the runtime and the browser host register, whichever
/// optional features the application did or did not ask for.
/// </summary>
/// <remarks>
/// The browser host validates its container on build in Development, so a registration that
/// cannot be constructed stops the application before it renders. These tests build the same
/// registrations where there is no browser, with stand-ins for the services the host supplies.
/// </remarks>
public sealed class ApplicationCompositionTests {

	private interface IApplicationCounter : IApplicationState;

	private sealed class ApplicationCounter : IApplicationCounter;

	private sealed class StubNavigationManager : NavigationManager {
		public StubNavigationManager() {
			this.Initialize("http://localhost/", "http://localhost/");
		}
		protected override void NavigateToCore(string uri, bool forceLoad) { }
	}

	private static readonly ServiceProviderOptions Validating = new() {
		ValidateOnBuild = true,
		ValidateScopes = true
	};

	// What WebAssemblyHostBuilder.CreateDefault and DomainApplication.CreateBuilder register
	// before the application's own Program.cs runs.
	private static ServiceCollection HostServices() {
		var services = new ServiceCollection();
		services.AddLogging();
		// The browser's runtime is in-process, and the runtime's interop relies on that.
		services.AddSingleton(Substitute.For<IJSRuntime, IJSInProcessRuntime>());
		services.AddSingleton<NavigationManager, StubNavigationManager>();
		services.AddSingleton(HostEnvironment());
		services.AddSingleton<IDomainEnvironment, DomainEnvironment>();
		return services;
	}

	private static IWebAssemblyHostEnvironment HostEnvironment() {
		var environment = Substitute.For<IWebAssemblyHostEnvironment>();
		environment.Environment.Returns("Development");
		environment.BaseAddress.Returns("http://localhost/");
		return environment;
	}

	private static ServiceCollection Composed(Action<IClientDomainApplicationBuilder>? application = null) {
		var services = HostServices();
		var builder = Substitute.For<IClientDomainApplicationBuilder>();
		builder.Services.Returns(services);

		application?.Invoke(builder);

		DomainApplicationBuilder.ComposeServices(builder, new ConfigurationBuilder().Build(), null);
		return services;
	}

	[Fact]
	public async Task An_application_that_registers_nothing_builds() {
		var services = Composed();

		var build = async () => {
			await using var provider = services.BuildServiceProvider(Validating);
		};

		await build.Should().NotThrowAsync();
	}

	[Fact]
	public async Task An_application_with_session_monitoring_builds() {
		var services = Composed(app => app.Services.AddSessionMonitoring());

		var build = async () => {
			await using var provider = services.BuildServiceProvider(Validating);
		};

		await build.Should().NotThrowAsync();
	}

	[Fact]
	public async Task The_runtime_supplies_client_state_to_an_application_that_registers_none() {
		await using var provider = Composed().BuildServiceProvider(Validating);
		await using var scope = provider.CreateAsyncScope();

		scope.ServiceProvider.GetService<IStateManager>().Should().NotBeNull();
		scope.ServiceProvider.GetService<IThemeState>().Should().NotBeNull();
	}

	[Fact]
	public async Task State_the_application_registered_is_kept() {
		var services = Composed(app =>
			Cirreum.HostingExtensions.AddClientState(app.Services, state =>
				state.RegisterState<IApplicationCounter, ApplicationCounter>()));

		services.Should().ContainSingle(d => d.ServiceType == typeof(IStateManager));
		services.Should().ContainSingle(d => d.ServiceType == typeof(IThemeState));

		await using var provider = services.BuildServiceProvider(Validating);
		await using var scope = provider.CreateAsyncScope();
		scope.ServiceProvider.GetService<IApplicationCounter>().Should().BeOfType<ApplicationCounter>();
	}

	// The check on the checks above: take away one thing the session manager is constructed
	// with, as 2.0.0 of the services package did for an application without session
	// monitoring, and the build must fail. If this passes without throwing, the tests above
	// prove nothing.
	[Fact]
	public void A_missing_dependency_of_the_session_manager_fails_the_build() {
		var services = Composed();
		var recordStore = services.Single(d => d.ServiceType.Name == "ISessionRecordStore");
		services.Remove(recordStore);

		var build = () => services.BuildServiceProvider(Validating);

		build.Should().Throw<AggregateException>().WithMessage("*ISessionRecordStore*");
	}

	[Fact]
	public async Task The_session_manager_is_inactive_without_session_monitoring() {
		await using var provider = Composed().BuildServiceProvider(Validating);
		await using var scope = provider.CreateAsyncScope();

		scope.ServiceProvider.GetRequiredService<ISessionManager>()
			.Status.Should().Be(SessionStatus.Inactive);
	}

}
