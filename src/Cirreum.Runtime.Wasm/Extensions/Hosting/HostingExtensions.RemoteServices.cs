namespace Cirreum.Runtime;

using Cirreum.RemoteServices;
using Microsoft.AspNetCore.Components.WebAssembly.Authentication;
using Microsoft.Extensions.DependencyInjection;

public static partial class HostingExtensions {

	// Keyed by the service collection: the registry exists to dedupe named-client
	// registration and refuse conflicting options WITHIN one application's composition.
	// A process-wide registry would make a second container in the same process (a test
	// host, a second builder) silently skip its own registrations because the first
	// container already claimed the name.
	static readonly System.Runtime.CompilerServices.ConditionalWeakTable<
		IServiceCollection,
		Dictionary<string, (IHttpClientBuilder Builder, RemoteServiceOptions Options)>> NamedBuildersByCollection = [];

	private static Dictionary<string, (IHttpClientBuilder Builder, RemoteServiceOptions Options)> GetNamedBuilders(
		IServiceCollection services) =>
		NamedBuildersByCollection.GetValue(
			services,
			static _ => new(StringComparer.OrdinalIgnoreCase));


	/// <summary>
	/// Adds the <see cref="IHttpClientFactory"/> and related services to the <see cref="IServiceCollection"/>
	/// and configures a binding between the <typeparamref name="TClient"/> and a named <see cref="HttpClient"/>.
	/// The client name will be set to the type name of <typeparamref name="TClient"/>.
	/// </summary>
	/// <typeparam name="TClient"></typeparam>
	/// <param name="builder">The current <see cref="IClientDomainApplicationBuilder"/></param>
	/// <param name="configure">A delegate that is used to configure the <see cref="RemoteServiceOptions"/>.</param>
	/// <param name="clientName">
	/// The logical name of the <see cref="HttpClient"/> to configure.
	/// Defaults to the type name of <typeparamref name="TClient"/>.
	/// </param>
	/// <param name="applicationName">The name of the application calling the remote service.</param>
	/// <returns>The provided <see cref="IClientDomainApplicationBuilder"/></returns>
	/// <remarks>
	/// <see cref="HttpClient"/> instances that apply the provided configuration can
	/// be retrieved using <see cref="IHttpClientFactory.CreateClient(string)"/>
	/// and providing the matching name.
	///
	/// <typeparamref name="TClient"/> instances constructed with the appropriate <see cref="HttpClient"/>
	/// can be retrieved from <see cref="IServiceProvider.GetService(Type)"/> (and related
	/// methods) by providing <typeparamref name="TClient"/> as the service type.
	/// </remarks>
	public static IClientDomainApplicationBuilder AddRemoteClient<TClient>(
		this IClientDomainApplicationBuilder builder,
		Action<RemoteServiceOptions> configure,
		string? clientName = null,
		string? applicationName = null)
		where TClient : class {

		ArgumentNullException.ThrowIfNull(builder);
		clientName ??= typeof(TClient).Name;

		RemoteServiceOptions options = applicationName is null ? new() : new(applicationName);
		configure.Invoke(options);

		builder.Services
			.AddRemoteServiceHttpClient(clientName, options)
			.AddTypedClient<TClient>();

		return builder;

	}

	/// <summary>
	/// Adds the <see cref="IHttpClientFactory"/> and related services to the <see cref="IServiceCollection"/>
	/// and configures a binding between the <typeparamref name="TClient"/> and a named <see cref="HttpClient"/>.
	/// The client name will be set to the type name of <typeparamref name="TClient"/>.
	/// </summary>
	/// <typeparam name="TClient"></typeparam>
	/// <param name="builder">The current <see cref="IClientDomainApplicationBuilder"/></param>
	/// <param name="configure">A delegate that is used to configure the <see cref="RemoteServiceOptions"/>.</param>
	/// <param name="clientName">
	/// The logical name of the <see cref="HttpClient"/> to configure.
	/// Defaults to the type name of <typeparamref name="TClient"/>.
	/// </param>
	/// <returns>The provided <see cref="IClientDomainApplicationBuilder"/></returns>
	/// <remarks>
	/// <see cref="HttpClient"/> instances that apply the provided configuration can
	/// be retrieved using <see cref="IHttpClientFactory.CreateClient(string)"/>
	/// and providing the matching name.
	///
	/// <typeparamref name="TClient"/> instances constructed with the appropriate <see cref="HttpClient"/>
	/// can be retrieved from <see cref="IServiceProvider.GetService(Type)"/> (and related
	/// methods) by providing <typeparamref name="TClient"/> as the service type.
	/// </remarks>
	public static IClientDomainApplicationBuilder AddRemoteClient<TClient>(
		this IClientDomainApplicationBuilder builder,
		Action<RemoteServiceOptions> configure,
		string? clientName = null)
		where TClient : class {

		ArgumentNullException.ThrowIfNull(builder);
		clientName ??= typeof(TClient).Name;

		RemoteServiceOptions options = new();
		configure.Invoke(options);

		builder.Services
			.AddRemoteServiceHttpClient(clientName, options)
			.AddTypedClient<TClient>();

		return builder;

	}

	/// <summary>
	/// Adds the <see cref="IHttpClientFactory"/> and related services to the <see cref="IServiceCollection"/>
	/// and configures a binding between the <typeparamref name="TClient"/> and a named <see cref="HttpClient"/>.
	/// The client name will be set to the type name of <typeparamref name="TClient"/>.
	/// </summary>
	/// <typeparam name="TClient"></typeparam>
	/// <param name="builder">The current <see cref="IClientDomainApplicationBuilder"/></param>
	/// <param name="options">The <see cref="RemoteServiceOptions"/>.</param>
	/// <param name="clientName">
	/// The optional name of the <see cref="HttpClient"/> to configure.
	/// Defaults to the type name of <typeparamref name="TClient"/>.
	/// </param>
	/// <returns>The provided <see cref="IClientDomainApplicationBuilder"/></returns>
	/// <remarks>
	/// <see cref="HttpClient"/> instances that apply the provided configuration can
	/// be retrieved using <see cref="IHttpClientFactory.CreateClient(string)"/>
	/// and providing the matching name.
	///
	/// <typeparamref name="TClient"/> instances constructed with the appropriate <see cref="HttpClient"/>
	/// can be retrieved from <see cref="IServiceProvider.GetService(Type)"/> (and related
	/// methods) by providing <typeparamref name="TClient"/> as the service type.
	/// </remarks>
	public static IClientDomainApplicationBuilder AddRemoteClient<TClient>(
		this IClientDomainApplicationBuilder builder,
		RemoteServiceOptions options,
		string? clientName = null)
		where TClient : class {

		ArgumentNullException.ThrowIfNull(builder);
		ArgumentNullException.ThrowIfNull(options);
		clientName ??= typeof(TClient).Name;

		builder.Services
			.AddRemoteServiceHttpClient(clientName, options)
			.AddTypedClient<TClient>();

		return builder;

	}

	/// <summary>
	/// Adds the <see cref="IHttpClientFactory"/> and related services to the <see cref="IServiceCollection"/>
	/// and configures a binding between <typeparamref name="TClient"/>, implemented by
	/// <typeparamref name="TImplementation"/>, and a named <see cref="HttpClient"/>.
	/// </summary>
	/// <typeparam name="TClient">The service type resolved from the container, typically an interface.</typeparam>
	/// <typeparam name="TImplementation">The concrete client constructed with the configured <see cref="HttpClient"/>.</typeparam>
	/// <param name="builder">The current <see cref="IClientDomainApplicationBuilder"/></param>
	/// <param name="configure">A delegate that is used to configure the <see cref="RemoteServiceOptions"/>.</param>
	/// <param name="clientName">
	/// The logical name of the <see cref="HttpClient"/> to configure.
	/// Defaults to the type name of <typeparamref name="TImplementation"/>.
	/// </param>
	/// <param name="applicationName">The name of the application calling the remote service.</param>
	/// <returns>The provided <see cref="IClientDomainApplicationBuilder"/></returns>
	/// <remarks>
	/// <para>
	/// <typeparamref name="TImplementation"/> instances constructed with the appropriate
	/// <see cref="HttpClient"/> are retrieved from <see cref="IServiceProvider.GetService(Type)"/>
	/// (and related methods) by providing <typeparamref name="TClient"/> as the service type.
	/// </para>
	/// <para>
	/// The client name defaults to <typeparamref name="TImplementation"/> rather than
	/// <typeparamref name="TClient"/>, so a client registered concretely and one registered
	/// behind an interface resolve the same named <see cref="HttpClient"/>.
	/// </para>
	/// </remarks>
	public static IClientDomainApplicationBuilder AddRemoteClient<TClient, TImplementation>(
		this IClientDomainApplicationBuilder builder,
		Action<RemoteServiceOptions> configure,
		string? clientName = null,
		string? applicationName = null)
		where TClient : class
		where TImplementation : class, TClient {

		ArgumentNullException.ThrowIfNull(builder);
		ArgumentNullException.ThrowIfNull(configure);
		clientName ??= typeof(TImplementation).Name;

		RemoteServiceOptions options = applicationName is null ? new() : new(applicationName);
		configure.Invoke(options);

		builder.Services
			.AddRemoteServiceHttpClient(clientName, options)
			.AddTypedClient<TClient, TImplementation>();

		return builder;

	}

	/// <summary>
	/// Adds the <see cref="IHttpClientFactory"/> and related services to the <see cref="IServiceCollection"/>
	/// and configures a binding between <typeparamref name="TClient"/>, implemented by
	/// <typeparamref name="TImplementation"/>, and a named <see cref="HttpClient"/>.
	/// </summary>
	/// <typeparam name="TClient">The service type resolved from the container, typically an interface.</typeparam>
	/// <typeparam name="TImplementation">The concrete client constructed with the configured <see cref="HttpClient"/>.</typeparam>
	/// <param name="builder">The current <see cref="IClientDomainApplicationBuilder"/></param>
	/// <param name="options">The <see cref="RemoteServiceOptions"/>.</param>
	/// <param name="clientName">
	/// The optional name of the <see cref="HttpClient"/> to configure.
	/// Defaults to the type name of <typeparamref name="TImplementation"/>.
	/// </param>
	/// <returns>The provided <see cref="IClientDomainApplicationBuilder"/></returns>
	/// <remarks>
	/// <para>
	/// <typeparamref name="TImplementation"/> instances constructed with the appropriate
	/// <see cref="HttpClient"/> are retrieved from <see cref="IServiceProvider.GetService(Type)"/>
	/// (and related methods) by providing <typeparamref name="TClient"/> as the service type.
	/// </para>
	/// <para>
	/// The client name defaults to <typeparamref name="TImplementation"/> rather than
	/// <typeparamref name="TClient"/>, so a client registered concretely and one registered
	/// behind an interface resolve the same named <see cref="HttpClient"/>.
	/// </para>
	/// </remarks>
	public static IClientDomainApplicationBuilder AddRemoteClient<TClient, TImplementation>(
		this IClientDomainApplicationBuilder builder,
		RemoteServiceOptions options,
		string? clientName = null)
		where TClient : class
		where TImplementation : class, TClient {

		ArgumentNullException.ThrowIfNull(builder);
		ArgumentNullException.ThrowIfNull(options);
		clientName ??= typeof(TImplementation).Name;

		builder.Services
			.AddRemoteServiceHttpClient(clientName, options)
			.AddTypedClient<TClient, TImplementation>();

		return builder;

	}

	/// <summary>
	/// Adds the <see cref="IHttpClientFactory"/> and related services to the <see cref="IServiceCollection"/>
	/// and configures a named <see cref="HttpClient"/>.
	/// </summary>
	/// <param name="builder">The current <see cref="IClientDomainApplicationBuilder"/></param>
	/// <param name="clientName">
	/// The logical name of the <see cref="HttpClient"/> to configure.
	/// </param>
	/// <param name="configure">
	/// A delegate that is used to configure the <see cref="RemoteServiceOptions"/>.
	/// </param>
	/// <returns>The provided <see cref="IClientDomainApplicationBuilder"/></returns>
	/// <remarks>
	/// <see cref="HttpClient"/> instances that apply the provided configuration can
	/// be retrieved using <see cref="IHttpClientFactory.CreateClient(string)"/>
	/// and providing the matching name.
	/// </remarks>
	public static IClientDomainApplicationBuilder AddRemoteClient(
		this IClientDomainApplicationBuilder builder,
		string clientName,
		Action<RemoteServiceOptions> configure) {

		ArgumentNullException.ThrowIfNull(builder);
		ArgumentNullException.ThrowIfNull(configure);
		ArgumentException.ThrowIfNullOrWhiteSpace(clientName);

		RemoteServiceOptions options = new();
		configure.Invoke(options);

		builder.Services
			.AddRemoteServiceHttpClient(clientName, options);

		return builder;

	}

	/// <summary>
	/// Adds the <see cref="IHttpClientFactory"/> and related services to the <see cref="IServiceCollection"/>
	/// and configures a named <see cref="HttpClient"/>.
	/// </summary>
	/// <param name="builder">The current <see cref="IClientDomainApplicationBuilder"/></param>
	/// <param name="applicationName">The name of the application calling the remote service.</param>
	/// <param name="clientName">
	/// The logical name of the <see cref="HttpClient"/> to configure.
	/// </param>
	/// <param name="configure">
	/// A delegate that is used to configure the <see cref="RemoteServiceOptions"/>.
	/// </param>
	/// <returns>The provided <see cref="IClientDomainApplicationBuilder"/></returns>
	/// <remarks>
	/// <see cref="HttpClient"/> instances that apply the provided configuration can
	/// be retrieved using <see cref="IHttpClientFactory.CreateClient(string)"/>
	/// and providing the matching name.
	/// </remarks>
	public static IClientDomainApplicationBuilder AddRemoteClient(
		this IClientDomainApplicationBuilder builder,
		string applicationName,
		string clientName,
		Action<RemoteServiceOptions> configure) {

		ArgumentNullException.ThrowIfNull(builder);
		ArgumentNullException.ThrowIfNull(configure);
		ArgumentException.ThrowIfNullOrWhiteSpace(applicationName);
		ArgumentException.ThrowIfNullOrWhiteSpace(clientName);

		RemoteServiceOptions options = new(applicationName);
		configure.Invoke(options);

		builder.Services
			.AddRemoteServiceHttpClient(clientName, options);

		return builder;

	}

	/// <summary>
	/// Adds the <see cref="IHttpClientFactory"/> and related services to the <see cref="IServiceCollection"/>
	/// and configures a named <see cref="HttpClient"/>.
	/// </summary>
	/// <param name="builder">The current <see cref="IClientDomainApplicationBuilder"/></param>
	/// <param name="clientName">
	/// The logical name of the <see cref="HttpClient"/> to configure.
	/// </param>
	/// <param name="options">
	/// The <see cref="RemoteServiceOptions"/> instance.
	/// </param>
	/// <returns>The provided <see cref="IClientDomainApplicationBuilder"/></returns>
	/// <remarks>
	/// <see cref="HttpClient"/> instances that apply the provided configuration can
	/// be retrieved using <see cref="IHttpClientFactory.CreateClient(string)"/>
	/// and providing the matching name.
	/// </remarks>
	public static IClientDomainApplicationBuilder AddRemoteClient(
		this IClientDomainApplicationBuilder builder,
		string clientName,
		RemoteServiceOptions options) {

		ArgumentNullException.ThrowIfNull(builder);
		ArgumentNullException.ThrowIfNull(options);
		ArgumentException.ThrowIfNullOrWhiteSpace(clientName);

		builder.Services
			.AddRemoteServiceHttpClient(clientName, options);

		return builder;

	}


	// resolveScopes, when given, supplies the token scopes in place of options.ServiceScopes. It
	// runs when the client's handler is built, after every registration has been made.
	private static IHttpClientBuilder AddRemoteServiceHttpClient(
		this IServiceCollection services,
		string clientName,
		RemoteServiceOptions options,
		Func<IEnumerable<string>>? resolveScopes = null) {

		if (string.IsNullOrWhiteSpace(options.ServiceUri.OriginalString)) {
			throw new InvalidOperationException("Missing the 'ServiceUri'.");
		}
		if (!options.ServiceUri.IsAbsoluteUri) {
			throw new InvalidOperationException($"ServiceUri must be an absolute URI. Unsupported: {options.ServiceUri}");
		}

		var namedBuilders = GetNamedBuilders(services);
		if (namedBuilders.TryGetValue(clientName, out var value)) {
			(var registeredHttpBuilder, var registeredOptions) = value;
			if (registeredOptions.Equals(options)) {
				// no need to re-register the same named instance with the same options
				return registeredHttpBuilder;
			}
			throw new Exception("Cannot register an HttpClient with the same Name and different options.");
		}

		// check for optional pre-configured Authorization Header
		if (options.AuthorizationHeader is { HasValue: true }) {

			var namedBuilderWithToken = services.AddHttpClient(clientName, (client) => {
				client.BaseAddress = options.ServiceUri;
				if (options.ApplicationName.HasValue()) {
					client.DefaultRequestHeaders.Add(RemoteIdentityConstants.AppNameHeader, options.ApplicationName);
				}
				client.DefaultRequestHeaders.Authorization =
					new System.Net.Http.Headers.AuthenticationHeaderValue(
						options.AuthorizationHeader.Scheme,
						options.AuthorizationHeader.Value);
			});

			namedBuilders.Add(clientName, (namedBuilderWithToken, options));

			return namedBuilderWithToken;

		}

		// Explicit no auth (public API)
		if (options.AuthorizationHeader is not null) {
			var namedBuilderNoAuth = services.AddHttpClient(clientName, (client) => {
				client.BaseAddress = options.ServiceUri;
				if (options.ApplicationName.HasValue()) {
					client.DefaultRequestHeaders.Add(RemoteIdentityConstants.AppNameHeader, options.ApplicationName);
				}
			});

			namedBuilders.Add(clientName, (namedBuilderNoAuth, options));
			return namedBuilderNoAuth;
		}

		// Default: OIDC/OAuth via AuthorizationMessageHandler
		var namedBuilderWithAuth = services
			.AddHttpClient(clientName, (client) => {
				client.BaseAddress = options.ServiceUri;
				if (options.ApplicationName.HasValue()) {
					client.DefaultRequestHeaders.Add(RemoteIdentityConstants.AppNameHeader, options.ApplicationName);
				}
			})
			.RedactLoggedHeaders(options.RedactedHeaders)
			.AddHttpMessageHandler(sp => {
				return sp.GetRequiredService<AuthorizationMessageHandler>()
					.ConfigureHandler(
						authorizedUrls: [options.ServiceUri.OriginalString],
						scopes: resolveScopes?.Invoke() ?? options.ServiceScopes);
			});

		namedBuilders.Add(clientName, (namedBuilderWithAuth, options));

		return namedBuilderWithAuth;

	}

}