using System.Net;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.Features;

namespace AroniaSite.Tests;

/// <summary>A response feature that records OnStarting callbacks and runs them once, as the server does on WriteAsync.</summary>
internal sealed class TestResponseFeature : IHttpResponseFeature
{
    private readonly List<(Func<object, Task> Callback, object State)> _starting = [];

    public int StatusCode { get; set; } = (int)HttpStatusCode.OK;

    public string? ReasonPhrase { get; set; }

    public IHeaderDictionary Headers { get; set; } = new HeaderDictionary();

    public Stream Body { get; set; } = Stream.Null;

    public bool HasStarted { get; private set; }

    public void OnStarting(Func<object, Task> callback, object state) => _starting.Add((callback, state));

    public void OnCompleted(Func<object, Task> callback, object state) { }

    public async Task StartAsync()
    {
        if (HasStarted)
        {
            return;
        }
        HasStarted = true;
        foreach (var (callback, state) in _starting)
        {
            await callback(state);
        }
    }
}
