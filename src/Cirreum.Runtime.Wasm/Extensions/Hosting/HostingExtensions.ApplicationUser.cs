namespace Cirreum.Runtime;

using Cirreum.RemoteServices;
using Cirreum.Runtime.Security;
using Microsoft.Extensions.DependencyInjection;

/// <summary>
/// Provides extension methods for configuring the application user in the dependency injection container.
/// </summary>
public static partial class HostingExtensions {

	/// <summary>
	/// Registers the app's application-user type and the service that hosts the framework
	/// bootstrap endpoint. During initialization the framework fetches the caller's own
	/// application user from <c>GET /_cirreum/application-user</c> on
	/// <paramref name="serviceUri"/> — replacing the client-side
	/// <c>IApplicationUserResolver</c> an app previously wrote and registered itself.
	/// </summary>
	/// <typeparam name="TUser">
	/// The app's <see cref="IApplicationUser"/> implementation — the type the server-side
	/// resolver returns, which the endpoint serializes against its runtime type.
	/// </typeparam>
	/// <param name="builder">The <see cref="IClientDomainApplicationBuilder"/>.</param>
	/// <param name="serviceUri">
	/// The base URI of the Cirreum server hosting the app's domain (the same service the
	/// app's remote clients call). The framework owns the route; the app supplies only what
	/// is genuinely its own — the type and the service.
	/// </param>
	/// <returns>The provided <see cref="IClientDomainApplicationBuilder"/>.</returns>
	/// <remarks>
	/// <para>
	/// The call rides the standard remote-service pipeline: the default
	/// <c>AuthorizationMessageHandler</c> attaches the caller's access token. The token is
	/// requested for the <see cref="RemoteServiceOptions.ServiceScopes"/> of the app's
	/// authenticated remote clients registered for the same <paramref name="serviceUri"/>, in
	/// whichever order they and this method are called. When no such client states any scopes,
	/// the app's configured default scopes are used.
	/// </para>
	/// <para>
	/// Those clients must agree: if two of them state different scopes for
	/// <paramref name="serviceUri"/>, building the application throws an
	/// <see cref="InvalidOperationException"/>.
	/// </para>
	/// <para>
	/// The bootstrap endpoint requires authentication and nothing else — it is never
	/// dispatched through the server's operation pipeline — so the record arrives even for a
	/// disabled caller, letting the router render the disabled experience instead of falling
	/// through to "not provisioned".
	/// </para>
	/// <para>
	/// Cirreum WASM hosts follow the <strong>single-IdP-client invariant</strong>: calling
	/// this method twice throws rather than silently overriding the first registration.
	/// </para>
	/// </remarks>
	/// <exception cref="InvalidOperationException">
	/// Thrown when an application user has already been registered.
	/// </exception>
	public static IClientDomainApplicationBuilder AddApplicationUser<TUser>(
		this IClientDomainApplicationBuilder builder,
		Uri serviceUri)
		where TUser : class, IApplicationUser {

		ArgumentNullException.ThrowIfNull(builder);
		builder.Services.AddApplicationUser<TUser>(serviceUri);
		return builder;

	}

	/// <summary>
	/// Registers the app's application-user type and the service that hosts the framework
	/// bootstrap endpoint. The <see cref="IServiceCollection"/>-level core of
	/// <see cref="AddApplicationUser{TUser}(IClientDomainApplicationBuilder, Uri)"/> —
	/// the surface the IdP composition wrappers (Msal / Oidc) forward to.
	/// </summary>
	/// <typeparam name="TUser">
	/// The app's <see cref="IApplicationUser"/> implementation — the type the server-side
	/// resolver returns, which the endpoint serializes against its runtime type.
	/// </typeparam>
	/// <param name="services">The <see cref="IServiceCollection"/> to add services to.</param>
	/// <param name="serviceUri">
	/// The base URI of the Cirreum server hosting the app's domain.
	/// </param>
	/// <returns>The provided <see cref="IServiceCollection"/>.</returns>
	/// <exception cref="InvalidOperationException">
	/// Thrown when an application user has already been registered.
	/// </exception>
	public static IServiceCollection AddApplicationUser<TUser>(
		this IServiceCollection services,
		Uri serviceUri)
		where TUser : class, IApplicationUser {

		ArgumentNullException.ThrowIfNull(services);
		ArgumentNullException.ThrowIfNull(serviceUri);

		ThrowIfApplicationUserAlreadyRegistered(services);

		// AuthorizationHeader stays null so the default OIDC/OAuth token-acquisition branch
		// wires the AuthorizationMessageHandler — the endpoint requires authentication.
		var options = new RemoteServiceOptions {
			ServiceUri = serviceUri
		};

		// The bootstrap endpoint lives on the service the app's own clients call, so its token
		// is requested for the scopes those clients state. Resolved when the handler is built:
		// the app may register its remote clients before or after this call.
		var namedBuilders = GetNamedBuilders(services);

		services
			.AddRemoteServiceHttpClient(
				ApplicationUserClient.ClientName,
				options,
				() => ResolveApplicationUserScopes(namedBuilders, serviceUri))
			.AddTypedClient<ApplicationUserClient, InternalApplicationUserClient<TUser>>();

		return services;

	}

	/// <summary>
	/// Throws when the application user is registered and the app's authenticated remote
	/// clients for its service state different scopes.
	/// </summary>
	internal static void ValidateApplicationUserScopes(IServiceCollection services) {
		var namedBuilders = GetNamedBuilders(services);
		if (namedBuilders.TryGetValue(ApplicationUserClient.ClientName, out var registration)) {
			ResolveApplicationUserScopes(namedBuilders, registration.Options.ServiceUri);
		}
	}

	// The scopes stated by the app's authenticated remote clients for serviceUri: empty when
	// none states any, and an exception when they disagree. A client with a pre-configured or
	// suppressed Authorization header requests no token and is not consulted.
	private static List<string> ResolveApplicationUserScopes(
		Dictionary<string, (IHttpClientBuilder Builder, RemoteServiceOptions Options)> namedBuilders,
		Uri serviceUri) {

		string? sourceName = null;
		HashSet<string>? sourceScopes = null;

		foreach (var (clientName, (_, clientOptions)) in namedBuilders) {

			if (clientOptions.AuthorizationHeader is not null
				|| clientOptions.ServiceScopes.Count == 0
				|| !clientOptions.ServiceUri.Equals(serviceUri)) {
				continue;
			}

			if (sourceScopes is null) {
				sourceName = clientName;
				sourceScopes = clientOptions.ServiceScopes.ToHashSet(StringComparer.OrdinalIgnoreCase);
				continue;
			}

			if (!sourceScopes.SetEquals(clientOptions.ServiceScopes)) {
				throw new InvalidOperationException(
					$"The remote clients '{sourceName}' and '{clientName}' are registered for " +
					$"'{serviceUri}' with different ServiceScopes. The application-user call to " +
					"that service requests its access token for the scopes those clients state, " +
					"so they must state the same scopes.");
			}

		}

		return sourceScopes is null ? [] : [.. sourceScopes];

	}

	private static void ThrowIfApplicationUserAlreadyRegistered(IServiceCollection services) {
		if (services.Any(d => d.ServiceType == typeof(ApplicationUserClient))) {
			throw new InvalidOperationException(
				"AddApplicationUser has already been called. Cirreum WASM hosts follow the " +
				"single-IdP-client invariant — each client binds to one IdP and one " +
				"application-user type, so the application user may only be registered once.");
		}
	}

}
