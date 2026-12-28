using System.Diagnostics.CodeAnalysis;

using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Http;
using Microsoft.Extensions.Options;

namespace LoreSoft.Blazor.Controls;

/// <summary>
/// Extension methods for showing the progress of <see cref="HttpClient"/> requests in the <see cref="ProgressBar"/>.
/// </summary>
/// <remarks>
/// <see cref="IHttpClientFactory"/> creates message handlers in a scope of their own and shares them between users.
/// These methods create the <see cref="ProgressBarHandler"/> in the scope that requests the client instead,
/// so that progress is only shown to the user that sent the request.
/// </remarks>
public static class ProgressBarExtensions
{
    /// <summary>
    /// Shows the progress of requests sent by the typed client <typeparamref name="TClient"/> in the <see cref="ProgressBar"/>.
    /// </summary>
    /// <typeparam name="TClient">The type of the typed client, as passed to <c>AddHttpClient</c>.</typeparam>
    /// <param name="builder">The HTTP client builder returned by <c>AddHttpClient</c>.</param>
    /// <returns>The updated <see cref="IHttpClientBuilder"/>.</returns>
    /// <example>
    /// <code>
    /// services
    ///     .AddHttpClient&lt;GitHubClient&gt;()
    ///     .AddProgressBar&lt;GitHubClient&gt;();
    /// </code>
    /// </example>
    public static IHttpClientBuilder AddProgressBar<[DynamicallyAccessedMembers(DynamicallyAccessedMemberTypes.PublicConstructors)] TClient>(this IHttpClientBuilder builder)
        where TClient : class
        => AddProgressBar<TClient, TClient>(builder);

    /// <summary>
    /// Shows the progress of requests sent by the typed client <typeparamref name="TClient"/> in the <see cref="ProgressBar"/>.
    /// </summary>
    /// <typeparam name="TClient">The type of the typed client, as passed to <c>AddHttpClient</c>.</typeparam>
    /// <typeparam name="TImplementation">The implementation type of the typed client, as passed to <c>AddHttpClient</c>.</typeparam>
    /// <param name="builder">The HTTP client builder returned by <c>AddHttpClient</c>.</param>
    /// <returns>The updated <see cref="IHttpClientBuilder"/>.</returns>
    public static IHttpClientBuilder AddProgressBar<TClient, [DynamicallyAccessedMembers(DynamicallyAccessedMemberTypes.PublicConstructors)] TImplementation>(this IHttpClientBuilder builder)
        where TClient : class
        where TImplementation : class, TClient
    {
        ArgumentNullException.ThrowIfNull(builder);

        var name = builder.Name;

        builder.Services.AddProgressBar();

        // the last registration wins, this replaces the typed client registered by AddHttpClient
        builder.Services.AddTransient<TClient>(services => services
            .GetRequiredService<ITypedHttpClientFactory<TImplementation>>()
            .CreateClient(services.CreateProgressBarClient(name))
        );

        return builder;
    }

    /// <summary>
    /// Creates the named <see cref="HttpClient"/> with the progress of its requests shown in the <see cref="ProgressBar"/>.
    /// Use in place of <see cref="IHttpClientFactory.CreateClient(string)"/>.
    /// </summary>
    /// <param name="services">The service provider of the current user's scope.</param>
    /// <param name="name">The name of the client, as passed to <c>AddHttpClient</c>.</param>
    /// <returns>A new <see cref="HttpClient"/> configured for the specified <paramref name="name"/>.</returns>
    /// <example>
    /// <code>
    /// services.AddScoped(sp => sp.CreateProgressBarClient("default"));
    /// </code>
    /// </example>
    public static HttpClient CreateProgressBarClient(this IServiceProvider services, string name)
    {
        ArgumentNullException.ThrowIfNull(services);
        ArgumentNullException.ThrowIfNull(name);

        // created here instead of resolved, the scope would hold on to every disposable transient until it ends
        var progressHandler = new ProgressBarHandler(services.GetRequiredService<ProgressBarState>())
        {
            InnerHandler = services.GetRequiredService<IHttpMessageHandlerFactory>().CreateHandler(name)
        };

        // same steps as the default IHttpClientFactory, which owns the lifetime of the inner handler
        var client = new HttpClient(progressHandler, disposeHandler: false);

        var options = services.GetRequiredService<IOptionsMonitor<HttpClientFactoryOptions>>().Get(name);
        foreach (var configure in options.HttpClientActions)
            configure(client);

        return client;
    }
}
