using LoreSoft.Blazor.Controls.Events;

using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.JSInterop;

using TestContext = Xunit.TestContext;

namespace LoreSoft.Blazor.Controls.Tests;

/// <summary>
/// Blazor Server creates one service scope per circuit from a shared root provider.
/// These tests use two scopes to stand in for two connected users.
/// </summary>
public class ServiceScopeTests : IAsyncLifetime
{
    private readonly StubServer _server = new();
    private readonly ServiceProvider _provider;
    private readonly Circuit _first;
    private readonly Circuit _second;

    public ServiceScopeTests()
    {
        var services = new ServiceCollection();
        services.AddLogging(); // added by every Blazor host
        services.AddBlazorControls();
        services.AddScoped<NavigationManager, StubNavigationManager>();
        services.AddScoped<IJSRuntime, StubJSRuntime>();

        services.AddHttpClient<TypedClient>().AddProgressBar<TypedClient>();
        services.AddHttpClient<ITypedClient, TypedClient>().AddProgressBar<ITypedClient, TypedClient>();
        services.AddHttpClient("named");
        services.ConfigureHttpClientDefaults(builder => builder
            .ConfigureHttpClient(client => client.BaseAddress = new Uri("http://localhost/api/"))
            .ConfigurePrimaryHttpMessageHandler(() => _server)
        );

        // same validation ASP.NET Core uses in development, fails when a singleton consumes a scoped service
        _provider = services.BuildServiceProvider(new ServiceProviderOptions { ValidateScopes = true, ValidateOnBuild = true });

        _first = new Circuit(_provider);
        _second = new Circuit(_provider);
    }

    public ValueTask InitializeAsync() => ValueTask.CompletedTask;

    public async ValueTask DisposeAsync()
    {
        await _first.DisposeAsync();
        await _second.DisposeAsync();
        await _provider.DisposeAsync();

        GC.SuppressFinalize(this);
    }

    [Fact]
    public async Task Modal_Renders_Only_In_Requesting_Scope()
    {
        await _first.RenderAsync<ModalContainer>();
        await _second.RenderAsync<ModalContainer>();

        await _first.Services.GetRequiredService<ModalService>()
            .Show<AlertModal>(ModalService.CreateParameters("for the first user"));

        Assert.Contains("for the first user", await _first.GetHtmlAsync());
        Assert.DoesNotContain("<dialog", await _second.GetHtmlAsync());
    }

    [Fact]
    public async Task Modal_Renders_In_Each_Scope_Independently()
    {
        await _first.RenderAsync<ModalContainer>();
        await _second.RenderAsync<ModalContainer>();

        await _first.Services.GetRequiredService<ModalService>()
            .Show<AlertModal>(ModalService.CreateParameters("for the first user"));

        await _second.Services.GetRequiredService<ModalService>()
            .Show<AlertModal>(ModalService.CreateParameters("for the second user"));

        var first = await _first.GetHtmlAsync();
        Assert.Contains("for the first user", first);
        Assert.DoesNotContain("for the second user", first);

        var second = await _second.GetHtmlAsync();
        Assert.Contains("for the second user", second);
        Assert.DoesNotContain("for the first user", second);
    }

    [Fact]
    public async Task Toast_Renders_Only_In_Requesting_Scope()
    {
        await _first.RenderAsync<ToastContainer>();
        await _second.RenderAsync<ToastContainer>();

        _first.Services.GetRequiredService<IToaster>().ShowSuccess("for the first user");

        Assert.Contains("for the first user", await _first.GetHtmlAsync());
        Assert.DoesNotContain("for the first user", await _second.GetHtmlAsync());
    }

    [Fact]
    public async Task Toast_Clear_Does_Not_Affect_Other_Scope()
    {
        await _first.RenderAsync<ToastContainer>();
        await _second.RenderAsync<ToastContainer>();

        _first.Services.GetRequiredService<IToaster>().ShowSuccess("for the first user");
        _second.Services.GetRequiredService<IToaster>().Clear();

        Assert.Contains("for the first user", await _first.GetHtmlAsync());
    }

    [Theory]
    [InlineData(typeof(EventBus))]
    [InlineData(typeof(ModalService))]
    [InlineData(typeof(IToaster))]
    [InlineData(typeof(ProgressBarState))]
    public void Service_Is_Shared_Within_Scope_Only(Type serviceType)
    {
        var first = _first.Services.GetRequiredService(serviceType);

        Assert.Same(first, _first.Services.GetRequiredService(serviceType));
        Assert.NotSame(first, _second.Services.GetRequiredService(serviceType));
    }

    [Fact]
    public async Task Progress_Renders_Only_In_Requesting_Scope()
    {
        await _first.RenderAsync<ProgressBar>();
        await _second.RenderAsync<ProgressBar>();

        _first.Services.GetRequiredService<ProgressBarState>().Start();

        Assert.Contains("opacity: 1", await _first.GetHtmlAsync());
        Assert.Contains("opacity: 0", await _second.GetHtmlAsync());
    }

    [Theory]
    [InlineData("typed")]
    [InlineData("interface")]
    [InlineData("named")]
    public async Task HttpClient_Progress_Renders_Only_In_Requesting_Scope(string kind)
    {
        await _first.RenderAsync<ProgressBar>();
        await _second.RenderAsync<ProgressBar>();

        var request = GetClient(_first, kind).GetAsync("items", TestContext.Current.CancellationToken);

        // the factory configuration is applied to the client
        Assert.Equal("http://localhost/api/items", (await _server.Received.Task).RequestUri?.ToString());

        Assert.Contains("opacity: 1", await _first.GetHtmlAsync());
        Assert.Contains("opacity: 0", await _second.GetHtmlAsync());

        _server.Response.SetResult(new HttpResponseMessage());
        using var response = await request;

        Assert.False(_first.Services.GetRequiredService<ProgressBarState>().Loading);
    }

    [Fact]
    public async Task HttpClient_Progress_Follows_Scope_When_Handler_Is_Shared()
    {
        var first = _first.Services.GetRequiredService<ProgressBarState>();
        var second = _second.Services.GetRequiredService<ProgressBarState>();

        // both scopes are given the same pooled handler by the factory
        var requests = new[]
        {
            GetClient(_first, "typed").GetAsync("1", TestContext.Current.CancellationToken),
            GetClient(_first, "typed").GetAsync("2", TestContext.Current.CancellationToken),
            GetClient(_second, "typed").GetAsync("3", TestContext.Current.CancellationToken),
        };

        Assert.Equal(2, first.Count);
        Assert.Equal(1, second.Count);

        _server.Response.SetResult(new HttpResponseMessage());
        await Task.WhenAll(requests);

        Assert.Equal(0, first.Count);
        Assert.Equal(0, second.Count);
    }

    [Fact]
    public async Task HttpClient_Progress_Completes_When_Request_Fails()
    {
        _server.Response.SetException(new HttpRequestException("failed"));

        await Assert.ThrowsAsync<HttpRequestException>(()
            => GetClient(_first, "typed").GetAsync("items", TestContext.Current.CancellationToken));

        Assert.Equal(0, _first.Services.GetRequiredService<ProgressBarState>().Count);
    }

    private static HttpClient GetClient(Circuit circuit, string kind) => kind switch
    {
        "typed" => circuit.Services.GetRequiredService<TypedClient>().Http,
        "interface" => circuit.Services.GetRequiredService<ITypedClient>().Http,
        _ => circuit.Services.CreateProgressBarClient(kind)
    };

    // a service scope with its own renderer, like a Blazor Server circuit
    private sealed class Circuit : IAsyncDisposable
    {
        private readonly AsyncServiceScope _scope;
        private readonly HtmlRenderer _renderer;
        private Microsoft.AspNetCore.Components.Web.HtmlRendering.HtmlRootComponent _root;

        public Circuit(IServiceProvider provider)
        {
            _scope = provider.CreateAsyncScope();
            _renderer = new HtmlRenderer(_scope.ServiceProvider, NullLoggerFactory.Instance);
        }

        public IServiceProvider Services => _scope.ServiceProvider;

        public Task RenderAsync<TComponent>() where TComponent : IComponent
            => _renderer.Dispatcher.InvokeAsync(async () => _root = await _renderer.RenderComponentAsync<TComponent>());

        public Task<string> GetHtmlAsync()
            => _renderer.Dispatcher.InvokeAsync(() => _root.ToHtmlString());

        public async ValueTask DisposeAsync()
        {
            await _renderer.DisposeAsync();
            await _scope.DisposeAsync();
        }
    }

    private interface ITypedClient
    {
        HttpClient Http { get; }
    }

    private sealed class TypedClient(HttpClient http) : ITypedClient
    {
        public HttpClient Http { get; } = http;
    }

    // holds requests open until the test provides the response
    private sealed class StubServer : HttpMessageHandler
    {
        public TaskCompletionSource<HttpRequestMessage> Received { get; } = new();

        public TaskCompletionSource<HttpResponseMessage> Response { get; } = new();

        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            Received.TrySetResult(request);
            return Response.Task;
        }
    }

    private sealed class StubNavigationManager : NavigationManager
    {
        public StubNavigationManager() => Initialize("http://localhost/", "http://localhost/");
    }

    private sealed class StubJSRuntime : IJSRuntime
    {
        public ValueTask<TValue> InvokeAsync<TValue>(string identifier, object?[]? args)
            => ValueTask.FromResult<TValue>(default!);

        public ValueTask<TValue> InvokeAsync<TValue>(string identifier, CancellationToken cancellationToken, object?[]? args)
            => ValueTask.FromResult<TValue>(default!);
    }
}
