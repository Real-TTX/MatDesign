using System.Collections.Concurrent;
using System.Diagnostics;
using System.Net;
using System.Net.Http.Json;
using System.Net.Sockets;
using System.Net.WebSockets;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Hosting.Server;
using Microsoft.AspNetCore.Hosting.Server.Features;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace MatPlatform.Tests;

/// <summary>
/// <see cref="MatCloudBridge"/> with real sockets: a small MatCloud on Kestrel that speaks docs/BRIDGE.md, and a small app on Kestrel behind the bridge. The times are short
/// (<see cref="MatCloudBridgeTimes"/>), nothing waits for the real ones.
/// </summary>
public sealed class MatCloudBridgeTests : IAsyncLifetime
{
    private readonly string _data = Path.Combine(Path.GetTempPath(), "matcloud-bridge-" + Guid.NewGuid().ToString("N"));
    private readonly BridgeCloud _cloud = new();
    private readonly List<WebApplication> _apps = [];

    public Task InitializeAsync() => _cloud.StartAsync();

    public async Task DisposeAsync()
    {
        foreach (var app in _apps)
        {
            await app.DisposeAsync();
        }

        await _cloud.DisposeAsync();
        if (Directory.Exists(_data))
        {
            Directory.Delete(_data, recursive: true);
        }
    }

    private static MatCloudBridgeTimes Fast() => new()
    {
        Backoff = [TimeSpan.FromMilliseconds(20), TimeSpan.FromMilliseconds(50)],
        Refused = TimeSpan.FromMilliseconds(400),
        Check = TimeSpan.FromMilliseconds(50),
        Silence = TimeSpan.FromSeconds(20),
        Stable = TimeSpan.Zero,
        Connect = TimeSpan.FromSeconds(5),
        LocalConnect = TimeSpan.FromSeconds(3),
        Ask = TimeSpan.FromSeconds(5),
        Linger = TimeSpan.FromSeconds(5),
        Drain = TimeSpan.FromSeconds(10),
    };

    private async Task<WebApplication> AppAsync(Action<MatCloudBridgeOptions>? configure = null, string url = "http://127.0.0.1:0")
    {
        var builder = WebApplication.CreateBuilder();
        builder.Logging.ClearProviders();
        builder.WebHost.UseUrls(url);
        builder.Services.AddMatCloudConnection(o =>
        {
            o.App = "matdrive";
            o.AppName = "MatDrive";
            o.AppVersion = "1.2.3";
            o.DataDirectory = _data;
        });
        builder.Services.AddMatCloudBridge(o =>
        {
            o.Times = Fast();
            configure?.Invoke(o);
        });
        var app = builder.Build();
        app.UseWebSockets();
        app.MapGet("/hello", (HttpContext http) => "hello " + http.Request.Host);
        app.MapPost("/echo", async (HttpContext http) =>
        {
            http.Response.ContentType = "application/octet-stream";
            await http.Request.Body.CopyToAsync(http.Response.Body);
        });
        app.MapGet("/forever", async (HttpContext http) =>
        {
            await http.Response.WriteAsync("start");
            await http.Response.Body.FlushAsync();
            await Task.Delay(Timeout.Infinite, http.RequestAborted).ConfigureAwait(ConfigureAwaitOptions.SuppressThrowing);
        });
        _apps.Add(app);
        await app.StartAsync();
        return app;
    }

    private static MatCloudBridge Bridge(WebApplication app) => app.Services.GetRequiredService<MatCloudBridge>();

    private static MatCloudConnection Connection(WebApplication app) => app.Services.GetRequiredService<MatCloudConnection>();

    private async Task SignInAsync(WebApplication app)
    {
        await Connection(app).ConnectAsync(_cloud.Url, pollInBackground: false);
        Assert.Equal(MatCloudState.Connected, (await Connection(app).PollAsync()).State);
    }

    /// <summary>An app that is connected and whose tunnel is up.</summary>
    private async Task<WebApplication> OpenedAsync(Action<MatCloudBridgeOptions>? configure = null)
    {
        var app = await AppAsync(configure);
        await SignInAsync(app);
        await Bridge(app).OpenAsync("zuhause");
        await UntilAsync(() => Bridge(app).Current.Connected, "the tunnel is up");
        return app;
    }

    private static async Task UntilAsync(Func<bool> done, string what, int seconds = 10)
    {
        var watch = Stopwatch.StartNew();
        while (!done())
        {
            Assert.True(watch.Elapsed < TimeSpan.FromSeconds(seconds), "Waited too long until: " + what);
            await Task.Delay(10);
        }
    }

    private HttpClient Visitor() => new(new SocketsHttpHandler
    {
        ConnectCallback = async (_, ct) => new SocketStream(await _cloud.OpenStreamAsync(ct)),
    })
    { BaseAddress = new Uri("http://zuhause.bridge.example"), Timeout = TimeSpan.FromSeconds(20) };

    // ---- bytes -----------------------------------------------------------------------------------------------------------------------

    [Fact]
    public async Task A_visitor_reaches_the_app_and_megabytes_go_both_ways()
    {
        var app = await OpenedAsync();
        using var visitor = Visitor();
        Assert.Equal("hello zuhause.bridge.example", await visitor.GetStringAsync("/hello"));

        var bytes = RandomNumberGenerator.GetBytes(6 * 1024 * 1024);
        using var answer = await visitor.PostAsync("/echo", new ByteArrayContent(bytes));
        Assert.Equal(SHA256.HashData(bytes), SHA256.HashData(await answer.Content.ReadAsByteArrayAsync()));

        // The headers of the contract, on the control connection and on a stream.
        Assert.All(_cloud.TunnelHeaders, h => Assert.Equal(("Bearer " + _cloud.Token, "1", "MatDrive/1.2.3 (server)"), h));
        Assert.True(_cloud.TunnelHeaders.Count >= 2);
        Assert.Equal("https://zuhause.bridge.example", Bridge(app).Address);
    }

    [Fact]
    public async Task Many_visitors_at_once_do_not_mix()
    {
        var app = await OpenedAsync();
        using var visitor = Visitor();
        await Task.WhenAll(Enumerable.Range(0, 60).Select(async i =>
        {
            var bytes = RandomNumberGenerator.GetBytes(20_000 + i);
            using var answer = await visitor.PostAsync("/echo", new ByteArrayContent(bytes));
            Assert.Equal(bytes, await answer.Content.ReadAsByteArrayAsync());
        }));
        visitor.Dispose();
        await UntilAsync(() => Bridge(app).Current.Streams == 0, "every stream ended");
    }

    [Fact]
    public async Task The_end_of_one_direction_leaves_the_other_open()
    {
        using var listener = new TcpListener(IPAddress.Loopback, 0);
        listener.Start();
        var app = Task.Run(async () =>
        {
            using var client = await listener.AcceptTcpClientAsync();
            using var all = new MemoryStream();
            await client.GetStream().CopyToAsync(all); // returns only when the half-close arrived
            await client.GetStream().WriteAsync(Encoding.ASCII.GetBytes("got " + all.Length));
            client.Client.Shutdown(SocketShutdown.Send);
        });
        await OpenedAsync(o => o.LocalUrl = $"http://localhost:{((IPEndPoint)listener.LocalEndpoint).Port}");

        using var socket = await _cloud.OpenStreamAsync(CancellationToken.None);
        await socket.SendAsync(new byte[1000], WebSocketMessageType.Binary, true, CancellationToken.None);
        await socket.CloseOutputAsync(WebSocketCloseStatus.NormalClosure, null, CancellationToken.None);
        var (text, close) = await ReadToEndAsync(socket);
        Assert.Equal("got 1000", text);
        Assert.Equal(WebSocketCloseStatus.NormalClosure, close);
        await app.WaitAsync(TimeSpan.FromSeconds(5));
    }

    [Fact]
    public async Task The_end_of_a_download_waits_for_a_visitor_who_pauses()
    {
        using var listener = new TcpListener(IPAddress.Loopback, 0);
        listener.Start();
        var sent = RandomNumberGenerator.GetBytes(600_000);
        var app = Task.Run(async () =>
        {
            using var client = await listener.AcceptTcpClientAsync();
            await client.GetStream().WriteAsync(sent);
        });
        await OpenedAsync(o =>
        {
            o.LocalUrl = $"http://127.0.0.1:{((IPEndPoint)listener.LocalEndpoint).Port}";
            o.Times.Linger = TimeSpan.FromMilliseconds(200);
        });

        using var socket = await _cloud.OpenStreamAsync(CancellationToken.None);
        await app.WaitAsync(TimeSpan.FromSeconds(5));
        await Task.Delay(1000); // far longer than the linger
        using var all = new MemoryStream();
        var buffer = new byte[8192];
        while (await socket.ReceiveAsync(buffer, CancellationToken.None) is { MessageType: not WebSocketMessageType.Close } received)
        {
            all.Write(buffer, 0, received.Count);
        }

        Assert.Equal(sent, all.ToArray());
    }

    [Fact]
    public async Task An_app_that_does_not_answer_closes_the_stream_with_1011_even_when_bytes_wait()
    {
        int port;
        using (var free = new TcpListener(IPAddress.Loopback, 0))
        {
            free.Start();
            port = ((IPEndPoint)free.LocalEndpoint).Port;
        }

        await OpenedAsync(o => o.LocalUrl = $"http://127.0.0.1:{port}");
        using var socket = await _cloud.OpenStreamAsync(CancellationToken.None);
        await socket.SendAsync(new byte[100_000], WebSocketMessageType.Binary, true, CancellationToken.None);
        var (_, close) = await ReadToEndAsync(socket);
        Assert.Equal(WebSocketCloseStatus.InternalServerError, close);
    }

    // ---- the control connection ------------------------------------------------------------------------------------------------------

    [Fact]
    public async Task A_ping_gets_a_pong_and_nonsense_is_ignored()
    {
        var app = await OpenedAsync();
        await _cloud.SendAsync("nonsense");
        await _cloud.SendAsync("""{"type":"open","id":"../../devices"}""");
        await _cloud.SendAsync("""{"type":"later"}""");
        await _cloud.SendAsync("""{"type":"ping"}""");
        await UntilAsync(() => _cloud.Pongs == 1, "a pong came");
        Assert.True(Bridge(app).Current.Connected);
        Assert.Equal(0, _cloud.StreamAttempts);
    }

    [Fact]
    public async Task A_lost_connection_is_made_again_and_the_running_stream_goes_on()
    {
        var app = await OpenedAsync();
        using var visitor = Visitor();
        using var running = await visitor.GetAsync("/forever", HttpCompletionOption.ResponseHeadersRead);

        _cloud.Refuse = HttpStatusCode.ServiceUnavailable;
        _cloud.DropControl();
        await UntilAsync(() => Bridge(app).Current is { Connected: false, LastErrorCode: MatCloudBridgeCodes.Unreachable }, "it says why it is down");
        Assert.Equal(1, Bridge(app).Current.Streams);
        _cloud.Refuse = null;
        await UntilAsync(() => Bridge(app).Current.Connected, "it is up again");
        Assert.Null(Bridge(app).Current.LastError);
        Assert.Equal(1, Bridge(app).Current.Streams);
        Assert.Equal("hello zuhause.bridge.example", await visitor.GetStringAsync("/hello"));
    }

    [Fact]
    public async Task The_pauses_grow_and_a_connection_that_does_not_last_counts_as_a_failure()
    {
        _cloud.CloseControlAtOnce = true;
        var app = await AppAsync(o =>
        {
            o.Times.Backoff = [TimeSpan.FromMilliseconds(10), TimeSpan.FromMilliseconds(100), TimeSpan.FromSeconds(30)];
            o.Times.Stable = TimeSpan.FromSeconds(10);
        });
        await SignInAsync(app);
        await Bridge(app).OpenAsync("zuhause");
        await UntilAsync(() => _cloud.ControlAttempts == 3, "the third attempt");
        await Task.Delay(300);
        Assert.Equal(3, _cloud.ControlAttempts);
        Assert.Equal(MatCloudBridgeCodes.Closed, Bridge(app).Current.LastErrorCode);
        Assert.True(Bridge(app).Current.NextAttemptAt > DateTimeOffset.UtcNow.AddSeconds(20));
    }

    [Fact]
    public void The_real_times_are_those_of_the_spec()
    {
        var times = new MatCloudBridgeTimes();
        Assert.Equal([1, 2, 5, 10, 30, 60], times.Backoff.Select(p => (int)p.TotalSeconds));
        for (var i = 0; i < 200; i++)
        {
            Assert.InRange(times.BackoffFor(0).TotalSeconds, 1, 1.2);
            Assert.InRange(times.BackoffFor(99).TotalSeconds, 60, 72);
        }

        Assert.True(times.Drain > TimeSpan.FromMinutes(10), "MatCloud's idle limit ends first");
        Assert.Equal((300, 30, 100), (times.Refused.TotalSeconds, times.Check.TotalSeconds, times.Silence.TotalSeconds));
    }

    [Fact]
    public async Task A_silent_connection_is_replaced()
    {
        var app = await OpenedAsync(o => o.Times.Silence = TimeSpan.FromMilliseconds(300));
        await UntilAsync(() => _cloud.ControlAttempts >= 2, "a second connection after the silence");
        await UntilAsync(() => Bridge(app).Current.Connected, "it is up again");
    }

    // ---- refusals --------------------------------------------------------------------------------------------------------------------

    [Fact]
    public async Task A_removed_device_makes_the_connection_lost_and_nobody_hammers()
    {
        var app = await OpenedAsync();
        _cloud.DeviceRemoved = true;
        _cloud.DropControl();
        await UntilAsync(() => Bridge(app).Current.LastErrorCode == MatCloudBridgeCodes.Lost, "it is lost");
        Assert.Equal(MatCloudState.Lost, (await Connection(app).GetStatusAsync()).State);
        var attempts = _cloud.ControlAttempts;
        await Task.Delay(700); // longer than the pause after a refusal
        Assert.Equal(attempts, _cloud.ControlAttempts);
        Assert.True(Bridge(app).Current.Wanted);

        // Connected again (a new device, a new token): the name is taken for it without asking.
        _cloud.NewDevice();
        await SignInAsync(app);
        await UntilAsync(() => Bridge(app).Current.Connected, "the bridge is back");
        Assert.Equal(["zuhause", "zuhause"], _cloud.Taken);
    }

    [Fact]
    public async Task Another_account_does_not_get_the_bridge_by_itself()
    {
        var app = await OpenedAsync();
        _cloud.NewDevice("somebody");
        await SignInAsync(app);
        await UntilAsync(() => !Bridge(app).Current.Wanted, "the bridge is off");
        Assert.Equal(MatCloudBridgeCodes.OtherAccount, Bridge(app).Current.LastErrorCode);
        Assert.Null(Bridge(app).Address);
        Assert.Single(_cloud.Taken);
    }

    [Fact]
    public async Task A_right_taken_away_shows_the_reason_and_waits_long()
    {
        var app = await OpenedAsync(o => o.Times.Refused = TimeSpan.FromSeconds(30));
        _cloud.Allowed = false;
        _cloud.Refuse = HttpStatusCode.Forbidden;
        _cloud.DropControl();
        await UntilAsync(() => Bridge(app).Current.LastErrorCode == MatCloudBridgeCodes.NotAllowed, "it is refused");
        Assert.Equal("Dein Konto darf keine Brücken anlegen.", Bridge(app).Current.LastError);
        var attempts = _cloud.ControlAttempts;
        await Task.Delay(300);
        Assert.Equal(attempts, _cloud.ControlAttempts);
        Assert.True(Bridge(app).Current.Wanted);
    }

    [Fact]
    public async Task A_bridge_removed_in_MatCloud_is_off_and_not_taken_again()
    {
        var app = await OpenedAsync();
        _cloud.Name = null;
        _cloud.DropControl();
        await UntilAsync(() => !Bridge(app).Current.Wanted, "the bridge is off");
        var state = Bridge(app).Current;
        Assert.Equal((MatCloudBridgeCodes.Removed, "zuhause", null), (state.LastErrorCode, state.Name, state.Address));
        await Task.Delay(200);
        Assert.Single(_cloud.Taken);
    }

    [Fact]
    public async Task A_refused_name_is_the_sentence_of_MatCloud_with_a_code()
    {
        var app = await AppAsync();
        var none = await Assert.ThrowsAsync<MatCloudException>(() => Bridge(app).OpenAsync("zuhause"));
        Assert.Equal(MatCloudBridgeCodes.NotConnected, MatCloudBridge.CodeOf(none));
        Assert.Equal(MatCloudBridgeCodes.NotConnected, (await Bridge(app).GetStateAsync()).ReasonCode);

        await SignInAsync(app);
        var taken = await Assert.ThrowsAsync<MatCloudException>(() => Bridge(app).OpenAsync("vergeben"));
        Assert.Equal((MatCloudBridgeCodes.NameTaken, "name", "Der Name ist vergeben."), (MatCloudBridge.CodeOf(taken), taken.Field, taken.Message));
        Assert.Equal(MatCloudBridgeCodes.NameInvalid, MatCloudBridge.CodeOf(await Assert.ThrowsAsync<MatCloudException>(() => Bridge(app).OpenAsync(" "))));
        Assert.False(Bridge(app).Current.Wanted);

        var state = await Bridge(app).GetStateAsync();
        Assert.Equal((true, "bridge.example", null), (state.Available, state.Domain, state.Reason));
        _cloud.Allowed = false;
        state = await Bridge(app).GetStateAsync();
        Assert.Equal((false, MatCloudBridgeCodes.NotAllowed, "Dein Konto darf keine Brücken anlegen."), (state.Available, state.ReasonCode, state.Reason));
    }

    [Fact]
    public async Task A_cloud_that_cannot_be_reached_is_a_reason_not_an_exception()
    {
        var app = await OpenedAsync();
        await _cloud.StopAsync();
        var state = await Bridge(app).GetStateAsync();
        Assert.Null(state.Available);
        Assert.Equal(MatCloudBridgeCodes.Unreachable, state.ReasonCode);
        await UntilAsync(() => Bridge(app).Current.LastErrorCode == MatCloudBridgeCodes.Unreachable, "it says so");
        Assert.Equal("https://zuhause.bridge.example", Bridge(app).Address);

        // Switching it off works without MatCloud.
        Assert.False((await Bridge(app).CloseAsync()).Wanted);
    }

    // ---- open and close --------------------------------------------------------------------------------------------------------------

    [Fact]
    public async Task A_problem_of_the_app_keeps_the_tunnel_closed_and_closes_a_running_one()
    {
        string? problem = "Bitte zuerst ein Konto anlegen.";
        var app = await AppAsync(o => o.Problem = (services, _) =>
        {
            Assert.NotNull(services.GetRequiredService<IServiceScopeFactory>());
            return Task.FromResult<string?>(problem);
        });
        await SignInAsync(app);
        await Bridge(app).OpenAsync("zuhause");
        await UntilAsync(() => Bridge(app).Current.ProblemCode == MatCloudBridgeCodes.App, "the problem shows");
        await Task.Delay(150);
        Assert.Equal(0, _cloud.ControlAttempts);

        problem = null;
        await UntilAsync(() => Bridge(app).Current is { Connected: true, Problem: null }, "the tunnel is up");
        using var visitor = Visitor();
        using var running = await visitor.GetAsync("/forever", HttpCompletionOption.ResponseHeadersRead);

        problem = "Es gibt kein Konto mehr.";
        await UntilAsync(() => Bridge(app).Current is { Connected: false, Problem: "Es gibt kein Konto mehr.", Streams: 0 }, "the tunnel and its streams are closed");
        Assert.True(Bridge(app).Current.Wanted);
    }

    [Fact]
    public async Task A_problem_check_that_fails_counts_as_not_yet()
    {
        var app = await AppAsync(o => o.Problem = (_, _) => throw new InvalidOperationException("no database"));
        await SignInAsync(app);
        await Bridge(app).OpenAsync("zuhause");
        await UntilAsync(() => Bridge(app).Current.ProblemCode == MatCloudBridgeCodes.CheckFailed, "the problem shows");
        Assert.Equal(0, _cloud.ControlAttempts);
        Assert.False(app.Lifetime.ApplicationStopping.IsCancellationRequested);
    }

    [Fact]
    public async Task Closing_ends_the_streams_at_once_and_tells_MatCloud()
    {
        var app = await OpenedAsync();
        using var visitor = Visitor();
        using var running = await visitor.GetAsync("/forever", HttpCompletionOption.ResponseHeadersRead);
        await using var body = await running.Content.ReadAsStreamAsync();
        await body.ReadExactlyAsync(new byte[5]);

        var watch = Stopwatch.StartNew();
        var state = await Bridge(app).CloseAsync();
        Assert.Equal((false, false, null, "zuhause"), (state.Wanted, state.Connected, state.Address, state.Name));
        await Assert.ThrowsAnyAsync<IOException>(async () => await body.ReadExactlyAsync(new byte[1]));
        await UntilAsync(() => Bridge(app).Current.Streams == 0, "the streams are gone");
        Assert.True(watch.Elapsed < TimeSpan.FromSeconds(3), $"it took {watch.Elapsed}");
        Assert.Null(_cloud.Name);
    }

    [Fact]
    public async Task Disconnecting_from_MatCloud_ends_the_bridge()
    {
        var app = await OpenedAsync();
        using var visitor = Visitor();
        using var running = await visitor.GetAsync("/forever", HttpCompletionOption.ResponseHeadersRead);
        await Connection(app).DisconnectAsync();
        await UntilAsync(() => Bridge(app).Current is { Wanted: false, Connected: false, Streams: 0, Address: null }, "the bridge is off");
        await Task.Delay(100);
        Assert.Equal(1, _cloud.ControlAttempts);
    }

    [Fact]
    public async Task Another_name_moves_the_tunnel_and_the_same_name_leaves_it_alone()
    {
        var app = await OpenedAsync();
        await Bridge(app).OpenAsync(" Zuhause ");
        await Task.Delay(100);
        Assert.Equal(1, _cloud.ControlAttempts);
        var state = await Bridge(app).OpenAsync("buero");
        Assert.Equal(("buero", "https://buero.bridge.example"), (state.Name, state.Address));
        await UntilAsync(() => _cloud.ControlAttempts == 2 && Bridge(app).Current.Connected, "a new connection for the new name");
    }

    [Fact]
    public async Task A_rename_or_a_close_is_finished_when_the_request_that_asked_dies_with_the_tunnel()
    {
        // As in MatCloud: the change ends the old tunnel at once, the answer comes later. The administrator's own request came through that tunnel.
        var app = await OpenedAsync();
        using var request = new CancellationTokenSource();
        _cloud.BeforeAnswer = async http =>
        {
            _cloud.DropControl();
            await request.CancelAsync();
            await Task.Delay(100, http.RequestAborted);
        };
        var state = await Bridge(app).OpenAsync("buero", request.Token);
        Assert.Equal(("buero", "https://buero.bridge.example"), (state.Name, state.Address));

        using var second = new CancellationTokenSource();
        _cloud.BeforeAnswer = async http =>
        {
            await second.CancelAsync();
            await Task.Delay(100, http.RequestAborted);
            _cloud.Name = null;
        };
        Assert.False((await Bridge(app).CloseAsync(second.Token)).Wanted);
        Assert.Null(_cloud.Name);
    }

    [Fact]
    public async Task A_disconnect_is_finished_when_the_request_that_asked_dies_with_the_tunnel()
    {
        var app = await OpenedAsync();
        using var request = new CancellationTokenSource();
        _cloud.BeforeAnswer = async http =>
        {
            await request.CancelAsync();
            await Task.Delay(100, http.RequestAborted);
        };
        await Connection(app).DisconnectAsync(request.Token);
        Assert.Equal(MatCloudState.NotConnected, (await Connection(app).GetStatusAsync()).State);
        Assert.Equal(1, _cloud.SignedOut);
    }

    [Fact]
    public async Task A_rename_whose_answer_was_lost_is_taken_over_with_the_next_connection()
    {
        var app = await OpenedAsync();
        _cloud.BeforeAnswer = http =>
        {
            http.Abort();
            return Task.CompletedTask;
        };
        Assert.Equal(MatCloudBridgeCodes.Unreachable, MatCloudBridge.CodeOf(await Assert.ThrowsAsync<MatCloudException>(() => Bridge(app).OpenAsync("buero"))));
        Assert.Equal("https://zuhause.bridge.example", Bridge(app).Address);

        _cloud.BeforeAnswer = null;
        _cloud.DropControl();
        await UntilAsync(() => Bridge(app).Current is { Connected: true, Name: "buero", Address: "https://buero.bridge.example" }, "the name MatCloud knows is taken over");
        Assert.Contains("buero", await File.ReadAllTextAsync(Path.Combine(_data, MatCloudConnection.Folder, MatCloudBridge.FileName)), StringComparison.Ordinal);
    }

    [Fact]
    public async Task An_answer_asked_for_before_a_rename_does_not_undo_it()
    {
        var app = await OpenedAsync();
        await UntilAsync(() => _cloud.StatusAsked == 1 && Bridge(app).Current.Available == true, "the question of the new connection was answered");
        var hold = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        _cloud.HoldStatus = hold.Task;
        var old = Bridge(app).GetStateAsync();
        await UntilAsync(() => _cloud.StatusAsked == 2, "MatCloud was asked under the old name");
        _cloud.HoldStatus = null;
        await Bridge(app).OpenAsync("buero");
        hold.SetResult();
        Assert.Equal(("buero", "https://buero.bridge.example"), ((await old).Name, Bridge(app).Address));
    }

    // ---- the life of the app ---------------------------------------------------------------------------------------------------------

    [Fact]
    public async Task A_restart_opens_the_tunnel_again_and_a_new_domain_is_taken_over()
    {
        var first = await OpenedAsync();
        await first.StopAsync();
        _cloud.Domain = "neu.example";
        var second = await AppAsync();
        Assert.Equal("https://zuhause.bridge.example", Bridge(second).Address);
        await UntilAsync(() => Bridge(second).Current.Connected, "the tunnel is up after the restart");
        await UntilAsync(() => Bridge(second).Address == "https://zuhause.neu.example", "the new address is known");
        Assert.Single(_cloud.Taken);
        Assert.DoesNotContain(_cloud.Token, await File.ReadAllTextAsync(Path.Combine(_data, MatCloudConnection.Folder, MatCloudBridge.FileName)), StringComparison.Ordinal);
    }

    [Fact]
    public async Task The_shutdown_does_not_wait_for_visitors()
    {
        var app = await OpenedAsync();
        using var visitor = Visitor();
        using var running = await visitor.GetAsync("/forever", HttpCompletionOption.ResponseHeadersRead);
        var watch = Stopwatch.StartNew();
        await app.StopAsync();
        Assert.True(watch.Elapsed < TimeSpan.FromSeconds(3), $"it took {watch.Elapsed}");
    }

    [Fact]
    public async Task An_app_that_never_opened_a_bridge_asks_nobody()
    {
        var app = await AppAsync();
        await SignInAsync(app);
        await Task.Delay(150);
        Assert.Equal((0, 0), (_cloud.ControlAttempts, _cloud.StatusAsked));
        Assert.False(File.Exists(Path.Combine(_data, MatCloudConnection.Folder, MatCloudBridge.FileName)));
        Assert.Null(Bridge(app).Address);
    }

    [Theory]
    [InlineData("http://[::]:4810", "http://127.0.0.1:4810/")]
    [InlineData("http://0.0.0.0:4810", "http://127.0.0.1:4810/")]
    [InlineData("http://+:4810", "http://127.0.0.1:4810/")]
    [InlineData("http://*:80", "http://127.0.0.1/")]
    [InlineData("http://localhost:5000", "http://localhost:5000/")]
    [InlineData("http://192.168.1.5:5000", "http://192.168.1.5:5000/")]
    [InlineData("http://[::1]:5000", "http://[::1]:5000/")]
    [InlineData("https://[::]:4811", null)]
    [InlineData("http://unix:/run/app.sock", null)]
    [InlineData("", null)]
    [InlineData(null, null)]
    public void The_address_of_the_server_becomes_one_to_connect_to(string? address, string? expected)
        => Assert.Equal(expected, MatCloudBridge.LocalFrom(address)?.ToString());

    [Fact]
    public async Task Any_address_of_the_server_is_found_and_https_alone_is_a_problem()
    {
        var any = await AppAsync(url: "http://[::]:0");
        await SignInAsync(any);
        await Bridge(any).OpenAsync("zuhause");
        await UntilAsync(() => Bridge(any).Current.Connected, "the tunnel is up");
        using var visitor = Visitor();
        Assert.StartsWith("hello", await visitor.GetStringAsync("/hello"), StringComparison.Ordinal);
        await any.StopAsync();

        var secure = await AppAsync(o => o.LocalUrl = "https://127.0.0.1:4811");
        var state = await Bridge(secure).GetStateAsync();
        Assert.Equal(MatCloudBridgeCodes.HttpsOnly, state.ProblemCode);
        await UntilAsync(() => Bridge(secure).Current is { Wanted: true, Connected: false, ProblemCode: MatCloudBridgeCodes.HttpsOnly }, "it stays closed");
    }

    [Fact]
    public void The_address_of_the_tunnel_follows_the_server()
    {
        Assert.Equal("wss://matcloud.info/api/v1/bridge/tunnel", MatCloudBridgeTunnel.Address("https://matcloud.info/").ToString());
        Assert.Equal("ws://localhost:5000/sub/api/v1/bridge/tunnel/ab12", MatCloudBridgeTunnel.Address("http://localhost:5000/sub/", "ab12").ToString());
    }

    private static async Task<(string Text, WebSocketCloseStatus? Close)> ReadToEndAsync(WebSocket socket)
    {
        using var limit = new CancellationTokenSource(TimeSpan.FromSeconds(8));
        using var all = new MemoryStream();
        var buffer = new byte[8192];
        while (true)
        {
            var received = await socket.ReceiveAsync(buffer, limit.Token);
            if (received.MessageType == WebSocketMessageType.Close)
            {
                return (Encoding.ASCII.GetString(all.ToArray()), received.CloseStatus);
            }

            all.Write(buffer, 0, received.Count);
        }
    }

    /// <summary>MatCloud as docs/BRIDGE.md describes it, with one account and one device.</summary>
    private sealed class BridgeCloud : IAsyncDisposable
    {
        private readonly ConcurrentDictionary<string, TaskCompletionSource<WebSocket>> _waiting = [];
        private readonly CancellationTokenSource _end = new();
        private readonly List<string> _taken = [];
        private WebApplication _app = null!;
        private WebSocket? _control;
        private long _device = 42;
        private string _user = "firma";
        private int _controlAttempts;
        private int _streamAttempts;
        private int _pongs;
        private int _statusAsked;
        private int _signedOut;

        public string Url { get; private set; } = string.Empty;

        public string Token { get; private set; } = "device-token-1";

        public string Domain { get; set; } = "bridge.example";

        public string? Name { get; set; }

        public bool Allowed { get; set; } = true;

        public bool DeviceRemoved { get; set; }

        /// <summary>What the control route answers instead of taking the WebSocket.</summary>
        public HttpStatusCode? Refuse { get; set; }

        public bool CloseControlAtOnce { get; set; }

        /// <summary>Runs in PUT, DELETE and the sign-out after the change and before the answer.</summary>
        public Func<HttpContext, Task>? BeforeAnswer { get; set; }

        /// <summary>The status is read, and its answer waits for this.</summary>
        public Task? HoldStatus { get; set; }

        public int SignedOut => Volatile.Read(ref _signedOut);

        public int ControlAttempts => Volatile.Read(ref _controlAttempts);

        public int StreamAttempts => Volatile.Read(ref _streamAttempts);

        public int Pongs => Volatile.Read(ref _pongs);

        public int StatusAsked => Volatile.Read(ref _statusAsked);

        public ConcurrentQueue<(string?, string?, string?)> TunnelHeaders { get; } = [];

        public string[] Taken
        {
            get
            {
                lock (_taken)
                {
                    return [.. _taken];
                }
            }
        }

        /// <summary>The next sign-in is another device (and maybe another account).</summary>
        public void NewDevice(string? user = null)
        {
            _device++;
            _user = user ?? _user;
            Token = "device-token-" + _device;
            Name = null;
            DeviceRemoved = false;
        }

        public void DropControl() => _control?.Abort();

        public Task SendAsync(string text) => _control!.SendAsync(Encoding.UTF8.GetBytes(text), WebSocketMessageType.Text, true, CancellationToken.None);

        /// <summary>A visitor comes: <c>open</c> goes to the app, and its stream WebSocket comes back.</summary>
        public async Task<WebSocket> OpenStreamAsync(CancellationToken ct)
        {
            var id = Convert.ToHexStringLower(RandomNumberGenerator.GetBytes(16));
            var waiting = new TaskCompletionSource<WebSocket>(TaskCreationOptions.RunContinuationsAsynchronously);
            _waiting[id] = waiting;
            await _sending.WaitAsync(ct);
            try
            {
                await SendAsync($$"""{"type":"open","id":"{{id}}"}""");
            }
            finally
            {
                _sending.Release();
            }

            return await waiting.Task.WaitAsync(TimeSpan.FromSeconds(10), ct);
        }

        private readonly SemaphoreSlim _sending = new(1, 1);

        public async Task StartAsync()
        {
            var builder = WebApplication.CreateBuilder();
            builder.Logging.ClearProviders();
            builder.WebHost.UseUrls("http://127.0.0.1:0");
            _app = builder.Build();
            _app.UseWebSockets();
            _app.Use(async (http, next) =>
            {
                if (!http.Request.Path.StartsWithSegments("/api/v1/devices/link") && (DeviceRemoved || http.Request.Headers.Authorization != "Bearer " + Token))
                {
                    http.Response.StatusCode = 401;
                    await http.Response.WriteAsJsonAsync(new { message = "Bitte neu anmelden." });
                    return;
                }

                await next();
            });
            _app.MapPost("/api/v1/devices/link", () => new { code = "ABCD-EFGH", verificationUrl = Url + "/Connect", pollToken = "p", expiresInSeconds = 600, intervalSeconds = 1 });
            _app.MapPost("/api/v1/devices/link/poll", () => new { state = "Approved", login = new { token = Token, deviceId = _device, account = new { userName = _user, displayName = _user, deviceName = "MatDrive", app = "matdrive" } } });
            _app.MapPost("/api/v1/devices/logout", async (HttpContext http) =>
            {
                Interlocked.Increment(ref _signedOut);
                await (BeforeAnswer?.Invoke(http) ?? Task.CompletedTask);
                return Results.NoContent();
            });
            _app.MapGet("/api/v1/bridge", async () =>
            {
                var status = Status();
                var hold = HoldStatus;
                Interlocked.Increment(ref _statusAsked);
                await (hold ?? Task.CompletedTask);
                return Results.Json(status);
            });
            _app.MapPut("/api/v1/bridge", async (HttpContext http) =>
            {
                using var body = await JsonDocument.ParseAsync(http.Request.Body);
                var name = body.RootElement.GetProperty("name").GetString()!;
                if (name == "vergeben")
                {
                    return Results.Json(new { message = "Der Name ist vergeben.", field = "name" }, statusCode: 409);
                }

                lock (_taken)
                {
                    _taken.Add(name);
                }

                Name = name;
                await (BeforeAnswer?.Invoke(http) ?? Task.CompletedTask);
                return Results.Json(Status());
            });
            _app.MapDelete("/api/v1/bridge", async (HttpContext http) =>
            {
                if (BeforeAnswer is { } before)
                {
                    await before(http);
                    return Results.NoContent();
                }

                Name = null;
                _control?.Abort();
                return Results.NoContent();
            });
            _app.MapGet("/api/v1/bridge/tunnel", async (HttpContext http) =>
            {
                Interlocked.Increment(ref _controlAttempts);
                Note(http);
                if ((Refuse ?? (Name is null ? HttpStatusCode.Conflict : null)) is { } refuse)
                {
                    http.Response.StatusCode = (int)refuse;
                    return;
                }

                using var socket = await http.WebSockets.AcceptWebSocketAsync();
                if (CloseControlAtOnce)
                {
                    await socket.CloseAsync(WebSocketCloseStatus.NormalClosure, null, _end.Token);
                    return;
                }

                _control = socket;
                var buffer = new byte[1024];
                try
                {
                    while (true)
                    {
                        var received = await socket.ReceiveAsync(buffer, _end.Token);
                        if (received.MessageType == WebSocketMessageType.Close)
                        {
                            return;
                        }

                        if (Encoding.UTF8.GetString(buffer, 0, received.Count) == """{"type":"pong"}""")
                        {
                            Interlocked.Increment(ref _pongs);
                        }
                    }
                }
                catch (Exception ex) when (ex is WebSocketException or OperationCanceledException or IOException)
                {
                }
            });
            _app.MapGet("/api/v1/bridge/tunnel/{id}", async (string id, HttpContext http) =>
            {
                Interlocked.Increment(ref _streamAttempts);
                Note(http);
                if (!_waiting.TryRemove(id, out var waiting))
                {
                    http.Response.StatusCode = 404;
                    return;
                }

                using var socket = await http.WebSockets.AcceptWebSocketAsync();
                await using var gone = http.RequestAborted.Register(socket.Abort); // like MatCloud: what was not read yet is lost
                waiting.SetResult(socket);
                while (socket.State is not (WebSocketState.Closed or WebSocketState.Aborted) && !_end.IsCancellationRequested)
                {
                    await Task.Delay(20);
                }
            });
            await _app.StartAsync();
            Url = _app.Services.GetRequiredService<IServer>().Features.Get<IServerAddressesFeature>()!.Addresses.First();
        }

        public async Task StopAsync()
        {
            await _end.CancelAsync();
            await _app.StopAsync();
        }

        public async ValueTask DisposeAsync()
        {
            await StopAsync();
            await _app.DisposeAsync();
        }

        private void Note(HttpContext http)
            => TunnelHeaders.Enqueue((http.Request.Headers.Authorization, http.Request.Headers["X-MatCloud-Protocol"], http.Request.Headers.UserAgent));

        private object Status() => new
        {
            available = Allowed,
            domain = Allowed ? Domain : null,
            name = Name,
            address = Name is null ? null : $"https://{Name}.{Domain}",
            connected = false,
            reason = Allowed ? null : "Dein Konto darf keine Brücken anlegen.",
        };
    }

    /// <summary>The server's end of a stream WebSocket as the connection of an <see cref="HttpClient"/>, as MatCloud's edge uses it.</summary>
    private sealed class SocketStream(WebSocket socket) : Stream
    {
        public override bool CanRead => true;

        public override bool CanSeek => false;

        public override bool CanWrite => true;

        public override long Length => throw new NotSupportedException();

        public override long Position { get => throw new NotSupportedException(); set => throw new NotSupportedException(); }

        public override void Flush()
        {
        }

        public override Task FlushAsync(CancellationToken cancellationToken) => Task.CompletedTask;

        public override async ValueTask<int> ReadAsync(Memory<byte> buffer, CancellationToken cancellationToken = default)
        {
            if (buffer.Length == 0)
            {
                return 0;
            }

            try
            {
                var received = await socket.ReceiveAsync(buffer, cancellationToken);
                return received.MessageType == WebSocketMessageType.Close ? 0 : received.Count;
            }
            catch (WebSocketException ex)
            {
                throw new IOException("The stream broke.", ex);
            }
        }

        public override Task<int> ReadAsync(byte[] buffer, int offset, int count, CancellationToken cancellationToken) => ReadAsync(buffer.AsMemory(offset, count), cancellationToken).AsTask();

        public override ValueTask WriteAsync(ReadOnlyMemory<byte> buffer, CancellationToken cancellationToken = default) => socket.SendAsync(buffer, WebSocketMessageType.Binary, true, cancellationToken);

        public override Task WriteAsync(byte[] buffer, int offset, int count, CancellationToken cancellationToken) => WriteAsync(buffer.AsMemory(offset, count), cancellationToken).AsTask();

        public override int Read(byte[] buffer, int offset, int count) => ReadAsync(buffer.AsMemory(offset, count)).AsTask().GetAwaiter().GetResult();

        public override void Write(byte[] buffer, int offset, int count) => WriteAsync(buffer.AsMemory(offset, count)).AsTask().GetAwaiter().GetResult();

        public override long Seek(long offset, SeekOrigin origin) => throw new NotSupportedException();

        public override void SetLength(long value) => throw new NotSupportedException();

        protected override void Dispose(bool disposing) => socket.Abort();
    }
}
