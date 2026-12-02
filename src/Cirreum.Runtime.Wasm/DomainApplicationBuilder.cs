namespace Cirreum.Runtime;

using Cirreum.Conductor.Configuration;
using Cirreum.Logging.Deferred;
using Cirreum.RemoteServices.Connections;
using Cirreum.Runtime.Authentication;
using Cirreum.Runtime.Security;
using Cirreum.Runtime.State;
using Microsoft.AspNetCore.Components.Authorization;
using Microsoft.AspNetCore.Components.WebAssembly.Hosting;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Logging;

/// <summary>
/// A builder for Blazor WebAssembly applications that integrates domain services,
/// authorization, validation, and CQRS features.
/// </summary>
/// <remarks>
/// <para>
/// This builder extends the standard WebAssemblyHostBuilder with additional features
/// for domain-driven client applications. It configures core services, authentication state,
/// and client-specific infrastructure.
/// </para>
/// <para>
/// Use the <see cref="DomainApplication.CreateBuilder(string[])"/>
/// method to create a pre-configured instance of this builder. Then, configure additional services and
/// root components as needed before calling one of the <see cref="BuildAndRunAsync()"/> methods.
/// </para>
/// <para>
/// The builder supports specifying additional assemblies containing domain services,
/// validators, and authorization handlers through the <see cref="DomainServicesBuilder"/>.
/// </para>
/// </remarks>
/// <example>
/// <code>
/// var builder = DomainApplication.CreateBuilder(args);
/// 
/// builder.RootComponents.Add&lt;HeadOutlet&gt;("head::after");
/// builder.RootComponents.Add&lt;App&gt;("#app");
/// 
/// // services
/// builder.Services.AddScoped&lt;IDataService, ApiDataService&gt;();
/// builder.Services.AddScoped&lt;IUserProfileService, UserProfileService&gt;();
/// 
/// // Run the application
/// await builder.BuildAndRunAsync&lt;MyDomainType&gt;();
/// </code>
/// </example>
public sealed class DomainApplicationBuilder : IClientDomainApplicationBuilder {

	internal static DomainApplicationBuilder CreateAndConfigureBuilder(string[] args) {

		var webAppBuilder = new DomainApplicationBuilder(WebAssemblyHostBuilder.CreateDefault(args));

		webAppBuilder.Services.AddSingleton<IDomainEnvironment, DomainEnvironment>();

		return webAppBuilder;

	}

	private readonly WebAssemblyHostBuilder _innerBuilder;
	private Action<ConductorOptionsBuilder>? _conductorConfiguration;

	/// <inheritdoc/>
	public ILoggingBuilder Logging => this._innerBuilder.Logging;

	/// <inheritdoc/>
	public IServiceCollection Services => this._innerBuilder.Services;


	/// <summary>
	/// Gets the collection of root component mappings configured for the application.
	/// </summary>
	public RootComponentMappingCollection RootComponents => this._innerBuilder.RootComponents;

	/// <summary>
	/// Gets an <see cref="WebAssemblyHostConfiguration"/> that can be used to customize the application's
	/// configuration sources and read configuration attributes.
	/// </summary>
	public WebAssemblyHostConfiguration Configuration => this._innerBuilder.Configuration;

	/// <summary>
	/// Gets information about the app's host environment.
	/// </summary>
	public IWebAssemblyHostEnvironment HostEnvironment => this._innerBuilder.HostEnvironment;

	/// <summary>
	/// Constructor
	/// </summary>
	/// <param name="innerBuilder"></param>
	private DomainApplicationBuilder(WebAssemblyHostBuilder innerBuilder) {
		this._innerBuilder = innerBuilder;
	}

	/// <inheritdoc/>
	public IDomainApplicationBuilder ConfigureConductor(Action<ConductorOptionsBuilder> configure) {
		ArgumentNullException.ThrowIfNull(configure);

		var previousConfig = this._conductorConfiguration;
		this._conductorConfiguration = options => {
			previousConfig?.Invoke(options);
			configure(options);
		};

		return this;
	}

	/// <summary>
	/// Builds and Runs the application after registering and configuring domain services including
	/// authorization evaluators, documenters, and CQRS features.
	/// </summary>
	/// <returns>A <see cref="Task"/> which represents exit of the application.</returns>
	/// <remarks>
	/// This method registers core domain services without specifying additional assemblies
	/// that should be scanned. If your domain services are in separate assemblies, consider using 
	/// the overloads that allow you to specify assemblies to scan.
	/// </remarks>
	public async Task BuildAndRunAsync() {

		// ******************************************************************************
		// Build the Domain
		//
		var domain = this.BuildDomainCore();

		// ******************************************************************************
		// Initialize the application
		//
		await domain.Services.InitializeApplicationAsync();

		// ******************************************************************************
		// Run the application
		//
		await domain.RunAsync();

	}

	/// <summary>
	/// Builds and Runs the application after registering and configuring domain services with custom
	/// assembly configuration.
	/// </summary>
	/// <param name="configureDomainServices">A callback to configure domain service assemblies.</param>
	/// <returns>A <see cref="Task"/> which represents exit of the application.</returns>
	/// <remarks>
	/// This method allows you to specify additional assemblies that should be scanned for domain services,
	/// validators, and authorization handlers. Use the provided <see cref="DomainServicesBuilder"/>
	/// to register assemblies containing your domain components.
	/// </remarks>
	/// <example>
	/// <code>
	/// await builder.RunAsync(domain => {
	///     domain.AddAssemblyContaining&lt;Asm1.GetOrders&gt;()
	///           .AddAssemblyContaining&lt;Asm2.GetUsers&gt;();
	/// });
	/// </code>
	/// </example>
	public async Task BuildAndRunAsync(Action<DomainServicesBuilder> configureDomainServices) {

		// Build domain services if any...
		var domainBuilder = new DomainServicesBuilder();
		configureDomainServices(domainBuilder);

		// ******************************************************************************
		// Run the application
		//
		await this.BuildAndRunAsync();

	}

	/// <summary>
	/// Builds and Runs the application after registering and configuring domain services, including
	/// the assembly containing the specified marker type.
	/// </summary>
	/// <typeparam name="TDomainMarker">A type from the assembly containing domain services to register.</typeparam>
	/// <returns>A <see cref="Task"/> which represents exit of the application.</returns>
	/// <remarks>
	/// This is a convenience method that allows you to include an additional assembly containing the specified type.
	/// Use this method when your domain services are in a single separate assembly from your API.
	/// </remarks>
	/// <example>
	/// <code>
	/// await builder.RunAsync&lt;SomeDomainType&gt;();
	/// </code>
	/// </example>
	public Task BuildAndRunAsync<TDomainMarker>() {
		return this.BuildAndRunAsync(domain => domain.AddAssemblyContaining<TDomainMarker>());
	}

	private WebAssemblyHost BuildDomainCore() {

		// ******************************************************************************
		// Register what every application gets
		//
		ComposeServices(this, this.Configuration, this._conductorConfiguration);

		// ******************************************************************************
		// Ensure no build issues
		//
		ValidateDeferredLogs();


		// ******************************************************************************
		// Build the app!
		//
		return this._innerBuilder.Build();

	}

	/// <summary>
	/// Registers what every application gets on top of the browser host's own services and
	/// whatever the application registered.
	/// </summary>
	/// <remarks>
	/// Kept apart from the browser host so that the container an application ends up with can
	/// be built and validated where there is no browser.
	/// </remarks>
	internal static void ComposeServices(
		IClientDomainApplicationBuilder builder,
		IConfiguration configuration,
		Action<ConductorOptionsBuilder>? conductorConfiguration) {

		var services = builder.Services;

		// ******************************************************************************
		// Application-user scopes
		//
		// Every remote client is registered by now, so a disagreement between them fails the
		// build instead of the first sign-in.
		//
		HostingExtensions.ValidateApplicationUserScopes(services);

		// ******************************************************************************
		// Ensure we have a default authorization provider
		//
		if (!services.Any(d => d.ServiceType == typeof(AuthenticationStateProvider))) {
			builder.AddDefaultAuthorization();
		}

		// ******************************************************************************
		// Ambient credential for outbound remote connections
		//
		// Registered only where the host authenticates: a no-auth application has no access
		// token provider to read. TryAdd, so an application supplying its own source keeps it.
		//
		if (!services.Any(d => d.ServiceType == typeof(NoAuthRegistrationMarker))) {
			services
				.TryAddScoped<IRemoteConnectionCredentialSource, SessionRemoteConnectionCredentialSource>();
		}

		// ******************************************************************************
		// Client State
		//
		// The runtime's own services are built on it, so it is here whether or not the
		// application asked for it. Every registration is a TryAdd: what the application
		// registered through its own AddClientState stands.
		//
		services
			.AddClientState();

		// ******************************************************************************
		// Core (Infrastructure) Services
		//
		services
			.AddCoreServices();

		// ******************************************************************************
		// IUserState
		//
		var clientUser = new ClientUser();
		if (services.Any(d => d.ServiceType == typeof(NoAuthRegistrationMarker))) {
			clientUser.SetAnonymous();
		}
		services
			.AddSingleton(clientUser)
			.AddSingleton<IUserState>(clientUser);

		// ******************************************************************************
		// Themeing Components
		//
		services
			.AddScoped<IThemeStateManager, DefaultThemeStateManager>()
			.AddScoped<IThemeModeIconProvider, DefaultThemeModeIconProvider>();

		// ******************************************************************************
		// Runtime Services
		//
		services

			// Authentication State
			.AddCascadingAuthenticationState()

			// IJSAppModule
			.AddSingleton<JSAppModule>()
			.AddSingleton<IJSAppModule>(provider => provider.GetRequiredService<JSAppModule>())
			.AddSingleton<IBrowserCultureInterop>(provider => provider.GetRequiredService<JSAppModule>())

			// Core Blazor Components Library
			.AddCoreComponents()

			// Startup Initializers
			.AddApplicationInitializers(ServiceLifetime.Scoped)

			// Application Initialization Orchestrator
			.AddScoped<IInitializationOrchestrator, InitializationOrchestrator>()

			// Default Telemetry User Context
			.TryAddSingleton<ITelemetryUserContext, NullTelemetryUserContext>();


		// ******************************************************************************
		// Domain Authorization Related Services
		//
		services.AddDefaultAuthorizationEvaluator();


		// ******************************************************************************
		// App Domain - Conductor/FluentValidation/FluentAuthorization
		//
		services.AddDomainServices(configuration, conductorConfiguration);

	}

	/// <summary>
	/// Fails the build when configuration-time checks wrote Warning-or-worse deferred log
	/// entries. The WASM host has no deferred-log flusher, so without this check those
	/// entries — e.g. Domain's dead-operations error, whose operations will be denied on
	/// every dispatch — would be silently dropped and the app would start looking healthy.
	/// Mirrors the server builder's identical check.
	/// </summary>
	private static void ValidateDeferredLogs() {
		var issues = new[] {
			(Level: LogLevel.Warning, Logs: Logger.GetAll(LogLevel.Warning)),
			(Level: LogLevel.Error, Logs: Logger.GetAll(LogLevel.Error)),
			(Level: LogLevel.Critical, Logs: Logger.GetAll(LogLevel.Critical))
		};

		foreach (var (level, logs) in issues) {
			if (logs.Any()) {
				throw new InvalidOperationException(
					$"Configuration validation failed. The following {level} items were found:\n" +
					string.Join("\n", logs.Select(l => l.Message))
				);
			}
		}
	}

}