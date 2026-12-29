using System.Net;
using System.Text;
using System.Text.Json;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;

namespace MatPlatform.Tests;

/// <summary>
/// <see cref="MatCloudConnection"/> against a small MatCloud in memory that answers like MatCloud's contract 1.29.0 (sign-in in the browser, account, mail, backups,
/// logout): the routes, the protocol header, the token, the refusals in German and what happens when MatCloud removed the device.
/// </summary>
public sealed class MatCloudConnectionTests : IAsyncLifetime
{
    private readonly string _data = Path.Combine(Path.GetTempPath(), "matcloud-conn-" + Guid.NewGuid().ToString("N"));
    private readonly FakeCloud _cloud = new();
    private WebApplication _app = null!;
    private TestServer _server = null!;

    public async Task InitializeAsync()
    {
        var builder = WebApplication.CreateBuilder();
        builder.WebHost.UseTestServer();
        _app = builder.Build();
        _cloud.Map(_app);
        await _app.StartAsync();
        _server = _app.GetTestServer();
    }

    public async Task DisposeAsync()
    {
        await _app.DisposeAsync();
        if (Directory.Exists(_data))
        {
            Directory.Delete(_data, recursive: true);
        }
    }

    private MatCloudConnection Connection(string? data = "default")
        => new(new MatCloudOptions { App = "matbill", AppName = "MatBill", AppVersion = "1.0.300", DataDirectory = data is null ? null : _data, PublicUrl = "https://bill.example.com" },
            new Factory(_server), DataProtectionProvider.Create(new DirectoryInfo(Path.Combine(_data, "keys"))));

    private async Task<MatCloudConnection> ConnectedAsync()
    {
        var connection = Connection();
        await connection.ConnectAsync("http://localhost", pollInBackground: false);
        _cloud.Approve();
        Assert.Equal(MatCloudState.Connected, (await connection.PollAsync()).State);
        return connection;
    }

    [Fact]
    public void The_address_of_the_cloud_is_made_whole()
    {
        Assert.Equal("https://matcloud.info/", MatCloudConnection.NormalizeServer(" matcloud.info "));
        Assert.Equal("https://cloud.example.com/sub/", MatCloudConnection.NormalizeServer("https://cloud.example.com/sub/"));
        Assert.Equal("http://localhost:5000/", MatCloudConnection.NormalizeServer("http://localhost:5000"));
        Assert.Null(MatCloudConnection.NormalizeServer(""));
        Assert.Null(MatCloudConnection.NormalizeServer("ftp://cloud.example.com"));
        Assert.Null(MatCloudConnection.NormalizeServer("https://cloud.example.com/?x=1"));
    }

    [Fact]
    public void The_device_name_is_the_app_and_its_host()
    {
        Assert.Equal("MatBill (bill.example.com)", new MatCloudOptions { AppName = "MatBill", PublicUrl = "https://bill.example.com/" }.ResolveDeviceName());
        Assert.Equal("Büro", new MatCloudOptions { AppName = "MatBill", DeviceName = " Büro " }.ResolveDeviceName());
    }

    [Fact]
    public async Task Without_a_data_folder_the_app_cannot_connect()
    {
        using var connection = Connection(data: null);
        Assert.False(connection.Enabled);
        Assert.Equal(MatCloudState.NotConnected, (await connection.GetStatusAsync()).State);
        await Assert.ThrowsAsync<MatCloudException>(() => connection.ConnectAsync("http://localhost", pollInBackground: false));
    }

    [Fact]
    public async Task The_sign_in_shows_a_code_and_keeps_the_token_protected_once_it_is_confirmed()
    {
        using var connection = Connection();
        var start = await connection.ConnectAsync("http://localhost", pollInBackground: false);
        Assert.Equal("ABCD-EFGH", start.Code);
        Assert.Equal("http://localhost/Connect?code=ABCD-EFGH", start.VerificationUrl);
        Assert.Equal(("MatBill (bill.example.com)", "server", "1.0.300", "matbill"), _cloud.LinkRequest);

        var pending = await connection.PollAsync();
        Assert.Equal(MatCloudState.Pending, pending.State);
        Assert.Equal("ABCD-EFGH", pending.Code);

        _cloud.Approve();
        var status = await connection.PollAsync();
        Assert.Equal(MatCloudState.Connected, status.State);
        Assert.Equal("firma", status.UserName);
        Assert.Equal("Muster GmbH", status.DisplayName);
        Assert.Equal("http://localhost/", status.Server);

        var file = await File.ReadAllTextAsync(Path.Combine(_data, MatCloudConnection.Folder, MatCloudConnection.FileName));
        Assert.DoesNotContain(FakeCloud.Token, file, StringComparison.Ordinal);

        // A new instance (a restart) reads the connection back.
        using var again = Connection();
        Assert.True(again.IsConnected);
        Assert.True(await again.IsConnectedAsync());
        Assert.Equal("firma", (await again.CheckAsync()).UserName);
        Assert.Equal("1", _cloud.LastProtocol);
        Assert.StartsWith("MatBill/1.0.300 (server)", _cloud.LastUserAgent, StringComparison.Ordinal);
    }

    [Fact]
    public async Task The_sign_in_runs_in_the_background_until_it_is_confirmed()
    {
        using var connection = Connection();
        await connection.ConnectAsync("http://localhost");
        _cloud.Approve();
        var deadline = DateTime.UtcNow.AddSeconds(15);
        while (!await connection.IsConnectedAsync() && DateTime.UtcNow < deadline)
        {
            await Task.Delay(100);
        }

        Assert.Equal(MatCloudState.Connected, (await connection.GetStatusAsync()).State);
    }

    [Fact]
    public async Task A_refused_sign_in_says_so()
    {
        using var connection = Connection();
        await connection.ConnectAsync("http://localhost", pollInBackground: false);
        _cloud.Deny();
        var status = await connection.PollAsync();
        Assert.Equal(MatCloudState.NotConnected, status.State);
        Assert.Contains("abgelehnt", status.Message, StringComparison.Ordinal);
    }

    [Fact]
    public async Task Mail_goes_to_the_cloud_with_the_token_and_a_refusal_carries_the_field()
    {
        using var connection = await ConnectedAsync();
        var mailStatus = await connection.GetMailStatusAsync();
        Assert.True(mailStatus.Available);
        Assert.Equal("cloud@example.com", mailStatus.SenderAddress);

        var sent = await connection.SendMailAsync(new MatCloudMail
        {
            To = ["kunde@example.com"],
            Subject = "Rechnung RE-1",
            Text = "Guten Tag",
            SenderName = "Muster GmbH",
            ReplyTo = "info@muster.example",
            Attachments = [new MatCloudMailAttachment("RE-1.pdf", "application/pdf", [1, 2, 3])],
        });
        Assert.Equal(7, sent.Id);
        using var body = JsonDocument.Parse(_cloud.LastMail!);
        Assert.Equal("kunde@example.com", body.RootElement.GetProperty("to")[0].GetString());
        Assert.Equal("AQID", body.RootElement.GetProperty("attachments")[0].GetProperty("content").GetString());
        Assert.False(body.RootElement.TryGetProperty("cc", out _));
        Assert.Equal("Bearer " + FakeCloud.Token, _cloud.LastAuthorization);

        var refused = await Assert.ThrowsAsync<MatCloudException>(() => connection.SendMailAsync(new MatCloudMail { To = ["falsch"], Subject = "x", Text = "x" }));
        Assert.Equal(HttpStatusCode.BadRequest, refused.Status);
        Assert.Equal("to[0]", refused.Field);
        Assert.Equal("Die Adresse ist ungültig.", refused.Message);
    }

    [Fact]
    public async Task Backups_go_up_are_listed_come_back_and_are_deleted()
    {
        using var connection = await ConnectedAsync();
        var bytes = Encoding.UTF8.GetBytes(new string('x', 200_000));
        await using (var upload = new MemoryStream(bytes))
        {
            var info = await connection.UploadBackupAsync("matbill-20261213.mbbackup.enc", upload, keep: 5, encrypted: true);
            Assert.Equal("b1", info.Id);
            Assert.True(upload.CanRead, "the stream belongs to the caller");
        }

        Assert.Equal("keep=5&encrypted=true", _cloud.LastQuery);
        var list = await connection.ListBackupsAsync();
        Assert.Equal("matbill-20261213.mbbackup.enc", Assert.Single(list.Items).Name);

        await using var back = new MemoryStream();
        await connection.DownloadBackupAsync("b1", back);
        Assert.Equal(bytes, back.ToArray());

        await connection.DeleteBackupAsync("b1");
        Assert.Empty((await connection.ListBackupsAsync()).Items);
        var missing = await Assert.ThrowsAsync<MatCloudException>(() => connection.DownloadBackupAsync("b1", Stream.Null));
        Assert.Equal(HttpStatusCode.NotFound, missing.Status);
    }

    [Fact]
    public async Task A_device_removed_in_MatCloud_makes_the_connection_lost()
    {
        using var connection = await ConnectedAsync();
        _cloud.RemoveDevice();
        await Assert.ThrowsAsync<MatCloudException>(() => connection.GetMailStatusAsync());
        var status = await connection.GetStatusAsync();
        Assert.Equal(MatCloudState.Lost, status.State);
        Assert.Contains("neu verbinden", status.Message, StringComparison.Ordinal);
        Assert.False(await connection.IsConnectedAsync());
        Assert.False(connection.IsConnected);
        var notConnected = await Assert.ThrowsAsync<MatCloudException>(() => connection.ListBackupsAsync());
        Assert.Null(notConnected.Status);
    }

    [Fact]
    public async Task Connecting_again_ends_with_the_new_token_even_when_the_old_one_was_refused_meanwhile()
    {
        using var connection = await ConnectedAsync();
        await connection.ConnectAsync("http://localhost", pollInBackground: false);

        // MatCloud replaced the device: the old token is refused before the new one arrived.
        _cloud.Current = "device-token-456";
        await Assert.ThrowsAsync<MatCloudException>(() => connection.GetMailStatusAsync());
        Assert.Equal(MatCloudState.Pending, (await connection.GetStatusAsync()).State);

        Assert.Equal(MatCloudState.Connected, (await connection.PollAsync()).State);
        Assert.True((await connection.GetMailStatusAsync()).Available);
        Assert.Equal("Bearer device-token-456", _cloud.LastAuthorization);
    }

    [Fact]
    public async Task Disconnect_signs_the_device_out_and_forgets_it()
    {
        using var connection = await ConnectedAsync();
        await connection.DisconnectAsync();
        Assert.True(_cloud.LoggedOut);
        Assert.Equal(MatCloudState.NotConnected, (await connection.GetStatusAsync()).State);
        Assert.False(File.Exists(Path.Combine(_data, MatCloudConnection.Folder, MatCloudConnection.FileName)));
    }

    [Fact]
    public async Task An_unreachable_cloud_is_a_sentence()
    {
        using var connection = new MatCloudConnection(new MatCloudOptions { App = "matbill", AppName = "MatBill", DataDirectory = _data },
            new Factory(null), DataProtectionProvider.Create("tests"));
        var error = await Assert.ThrowsAsync<MatCloudException>(() => connection.ConnectAsync("https://nowhere.invalid", pollInBackground: false));
        Assert.Null(error.Status);
        Assert.Contains("nicht erreichbar", error.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void The_services_are_registered()
    {
        var services = new ServiceCollection();
        services.AddLogging();
        services.AddMatCloudConnection(o =>
        {
            o.App = "matpaper";
            o.DataDirectory = _data;
        });
        using var provider = services.BuildServiceProvider();
        Assert.True(provider.GetRequiredService<MatCloudConnection>().Enabled);
        Assert.Equal("cloud.account", MatCapabilities.CloudAccount);
    }

    private sealed class Factory(TestServer? server) : IHttpClientFactory
    {
        public HttpClient CreateClient(string name)
            => server is null ? new HttpClient(new FailingHandler()) : new HttpClient(server.CreateHandler());
    }

    private sealed class FailingHandler : HttpMessageHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
            => throw new HttpRequestException("No such host is known.");
    }

    /// <summary>The routes of MatCloud this connection uses, answered like MatCloud does (camelCase, enums as text, ApiError).</summary>
    private sealed class FakeCloud
    {
        public const string Token = "device-token-123";

        /// <summary>The token the next approved sign-in gets (MatCloud replaces the device of the same name: the old token is refused from then on).</summary>
        public string Current { get; set; } = Token;

        private string _state = "Pending";
        private bool _deviceRemoved;
        private readonly Dictionary<string, byte[]> _backups = [];

        public (string, string, string, string) LinkRequest { get; private set; }

        public string? LastMail { get; private set; }

        public string? LastAuthorization { get; private set; }

        public string? LastProtocol { get; private set; }

        public string? LastUserAgent { get; private set; }

        public string? LastQuery { get; private set; }

        public bool LoggedOut { get; private set; }

        public void Approve() => _state = "Approved";

        public void Deny() => _state = "Denied";

        public void RemoveDevice() => _deviceRemoved = true;

        public void Map(WebApplication app)
        {
            app.Use(async (http, next) =>
            {
                LastProtocol = http.Request.Headers["X-MatCloud-Protocol"];
                LastUserAgent = http.Request.Headers.UserAgent;
                http.Response.Headers["X-MatCloud-Protocol"] = "1";
                var open = http.Request.Path.StartsWithSegments("/api/v1/devices/link");
                if (!open)
                {
                    LastAuthorization = http.Request.Headers.Authorization;
                    if (_deviceRemoved || LastAuthorization != "Bearer " + Current)
                    {
                        http.Response.StatusCode = 401;
                        await http.Response.WriteAsJsonAsync(new { message = "Bitte neu anmelden." });
                        return;
                    }
                }

                await next();
            });

            app.MapPost("/api/v1/devices/link", async (HttpContext http) =>
            {
                using var body = await JsonDocument.ParseAsync(http.Request.Body);
                var r = body.RootElement;
                LinkRequest = (r.GetProperty("deviceName").GetString()!, r.GetProperty("platform").GetString()!, r.GetProperty("appVersion").GetString()!, r.GetProperty("app").GetString()!);
                return Results.Json(new { code = "ABCD-EFGH", verificationUrl = "http://localhost/Connect?code=ABCD-EFGH", pollToken = "poll-1", expiresInSeconds = 600, intervalSeconds = 1 });
            });
            app.MapPost("/api/v1/devices/link/poll", () => _state == "Approved"
                ? Results.Json(new { state = "Approved", login = new { token = Current, deviceId = 42, account = Account() } })
                : Results.Json(new { state = _state }));
            app.MapPost("/api/v1/devices/logout", () =>
            {
                LoggedOut = true;
                return Results.NoContent();
            });
            app.MapGet("/api/v1/account", () => Results.Json(Account()));
            app.MapGet("/api/v1/mail", () => Results.Json(new { available = true, senderAddress = "cloud@example.com", maxRecipients = 50, maxMessageBytes = 20971520, dailyLimit = 200, sentToday = 3, sentMonth = 9 }));
            app.MapPost("/api/v1/mail/send", async (HttpContext http) =>
            {
                using var reader = new StreamReader(http.Request.Body);
                var text = await reader.ReadToEndAsync();
                using var mail = JsonDocument.Parse(text);
                if (!mail.RootElement.GetProperty("to")[0].GetString()!.Contains('@'))
                {
                    return Results.Json(new { message = "Die Adresse ist ungültig.", field = "to[0]" }, statusCode: 400);
                }

                LastMail = text;
                return Results.Json(new { id = 7, sentAt = DateTimeOffset.UtcNow });
            });
            app.MapGet("/api/v1/backups", () => Results.Json(new
            {
                items = _backups.Select(b => new { id = b.Key, name = "matbill-20261213.mbbackup.enc", size = b.Value.Length, createdAt = DateTimeOffset.UtcNow, deviceName = "MatBill (bill.example.com)", encrypted = true, sha256 = "00", ownDevice = true }),
                usedBytes = _backups.Values.Sum(b => (long)b.Length),
                quotaBytes = 10L * 1024 * 1024 * 1024,
                keep = 10,
            }));
            app.MapPut("/api/v1/backups/{name}", async (string name, HttpContext http) =>
            {
                LastQuery = http.Request.QueryString.Value?.TrimStart('?');
                await using var copy = new MemoryStream();
                await http.Request.Body.CopyToAsync(copy);
                _backups["b1"] = copy.ToArray();
                return Results.Json(new { id = "b1", name, size = copy.Length, createdAt = DateTimeOffset.UtcNow, deviceName = "MatBill (bill.example.com)", encrypted = true, sha256 = "00", ownDevice = true }, statusCode: 201);
            });
            app.MapGet("/api/v1/backups/{id}", (string id) => _backups.TryGetValue(id, out var bytes)
                ? Results.Bytes(bytes, "application/octet-stream")
                : Results.Json(new { message = "Diese Sicherung gibt es nicht." }, statusCode: 404));
            app.MapDelete("/api/v1/backups/{id}", (string id) =>
            {
                _backups.Remove(id);
                return Results.NoContent();
            });
        }

        private static object Account() => new { userName = "firma", displayName = "Muster GmbH", deviceName = "MatBill (bill.example.com)", app = "matbill", serverVersion = "0.1.150" };
    }
}
