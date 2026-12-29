// Plain C#, only System: the core of a program without a user interface takes it (tools/matdesktop-copy.js --client).
using System.ComponentModel;
using System.Diagnostics;
using System.Globalization;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Text.Json;

namespace MatDesktop;

/// <summary>What a device sign-in needs to know: the server, the program, this computer.</summary>
/// <param name="ServerUrl">The address of the server (<c>https://office.example.com</c>, with a path when the server has one). The program checks what the person typed; an address that is none ends the sign-in with <see cref="MatDeviceOutcome.Failed"/>.</param>
/// <param name="ClientId">The id under which the server knows the program (<c>example-desktop</c>).</param>
/// <param name="DeviceName">The name of this computer in the server's list of devices (<see cref="MatDeviceClient.DefaultDeviceName"/>).</param>
public sealed record MatDeviceClientOptions(string ServerUrl, string ClientId, string DeviceName)
{
    /// <summary>The path of the API for programs at the server, before <c>/device/start</c>.</summary>
    public string BasePath { get; init; } = "/api/apps/v1";

    /// <summary>The <c>User-Agent</c> of the calls (<c>Example/42 (windows)</c>), or null for none.</summary>
    public string? UserAgent { get; init; }

    /// <summary>Tests: answers in place of the server. The client does not dispose it.</summary>
    public HttpMessageHandler? Handler { get; init; }

    /// <summary>Tests: waits between two polls (<see cref="Task.Delay(TimeSpan, CancellationToken)"/> when null).</summary>
    public Func<TimeSpan, CancellationToken, Task>? Delay { get; init; }
}

/// <summary>A sign-in that was started: the page the person opens and the code they compare there.</summary>
/// <param name="DeviceCode">The secret this computer polls with. Never shown, never logged: <see cref="ToString"/> leaves it out.</param>
/// <param name="UserCode">The code to show (<c>WXYZ-1234</c>): the page of the server shows the same one.</param>
/// <param name="VerificationUrl">The page to open, checked: <c>https</c>, or <c>http</c> when the server's own address is <c>http</c>.</param>
/// <param name="Interval">Seconds between two polls.</param>
/// <param name="ExpiresIn">Seconds the code is valid.</param>
public sealed record MatDeviceStart(string DeviceCode, string UserCode, string VerificationUrl, int Interval, int ExpiresIn)
{
    /// <summary>What a log may hold: without the secret of the device.</summary>
    public override string ToString() => string.Create(CultureInfo.InvariantCulture, $"MatDeviceStart {{ UserCode = {UserCode}, Interval = {Interval}, ExpiresIn = {ExpiresIn} }}");
}

/// <summary>What one poll answered.</summary>
public enum MatDevicePollState
{
    /// <summary>Nobody has decided yet.</summary>
    Pending,

    /// <summary>Nobody has decided yet, and the server asks for fewer polls: wait 5 seconds longer from now on.</summary>
    SlowDown,

    /// <summary>Allowed: the key is there, this one time.</summary>
    Token,

    /// <summary>The person refused.</summary>
    Denied,

    /// <summary>The code has expired, or it was used already.</summary>
    Expired,
}

/// <summary>The answer of one poll.</summary>
/// <param name="State">What it says.</param>
/// <param name="Token">The key of this computer, only with <see cref="MatDevicePollState.Token"/>. The server gives it out once. Never logged: <see cref="ToString"/> leaves it out.</param>
/// <param name="AccountName">The person who allowed it, when the server says so.</param>
public sealed record MatDevicePoll(MatDevicePollState State, string? Token = null, string? AccountName = null)
{
    /// <summary>What a log may hold: without the key.</summary>
    public override string ToString() => $"MatDevicePoll {{ State = {State} }}";
}

/// <summary>How a sign-in ended. The program has a sentence for each; none of them is an exception.</summary>
public enum MatDeviceOutcome
{
    /// <summary>The person allowed this computer: the key is there.</summary>
    SignedIn,

    /// <summary>The person refused it on the page of the server.</summary>
    Denied,

    /// <summary>Nobody allowed it in time, or the code was used already.</summary>
    Expired,

    /// <summary>The program cancelled it (the button Cancel, the page was closed).</summary>
    Cancelled,

    /// <summary>The server cannot be reached: the network, the certificate, no answer in time.</summary>
    Unreachable,

    /// <summary>The server does not know the sign-in in the browser: it is older, or it is another program.</summary>
    NotSupported,

    /// <summary>Everything else; <see cref="MatDeviceSignInResult.Detail"/> says what.</summary>
    Failed,
}

/// <summary>How a sign-in ended.</summary>
/// <param name="Outcome">The end.</param>
/// <param name="Token">The key of this computer, only with <see cref="MatDeviceOutcome.SignedIn"/>: it goes into <see cref="MatTokenStore"/> and nowhere else. Never logged: <see cref="ToString"/> leaves it out.</param>
/// <param name="AccountName">The person who allowed it, when the server says so.</param>
/// <param name="Detail">What happened, technical and in English, for the log of the program. No secret is in it; what the person reads, the program writes.</param>
public sealed record MatDeviceSignInResult(MatDeviceOutcome Outcome, string? Token = null, string? AccountName = null, string Detail = "")
{
    /// <summary>What a log may hold: without the key.</summary>
    public override string ToString() => $"MatDeviceSignInResult {{ Outcome = {Outcome}, Detail = {Detail} }}";
}

/// <summary>What <see cref="MatDeviceClient.StartAsync"/> and <see cref="MatDeviceClient.PollAsync"/> throw when a program calls them itself; <see cref="MatDeviceClient.SignInAsync"/> makes a result of it.</summary>
/// <param name="outcome"><see cref="MatDeviceOutcome.Unreachable"/>, <see cref="MatDeviceOutcome.NotSupported"/> or <see cref="MatDeviceOutcome.Failed"/>.</param>
/// <param name="detail">What happened, technical and in English. No secret is in it.</param>
/// <param name="status">The status of the server's answer, or null without an answer.</param>
public sealed class MatDeviceException(MatDeviceOutcome outcome, string detail, int? status = null) : Exception(detail)
{
    /// <summary>What the sign-in ends with.</summary>
    public MatDeviceOutcome Outcome { get; } = outcome;

    /// <summary>The status of the server's answer, or null without an answer.</summary>
    public int? Status { get; } = status;
}

/// <summary>
/// Signs a program in at its server in the browser (DESK-14, RFC 8628 in short): <c>POST device/start</c> gives a code and a page, the person opens the page, signs in there and allows this
/// computer, and <c>POST device/poll</c> gives the program a key of its own, once. Nobody types a password into the program or copies a key.
/// <code>
/// using var client = new MatDeviceClient(new MatDeviceClientOptions(serverUrl, "example-desktop", MatDeviceClient.DefaultDeviceName("Example")));
/// var result = await client.SignInAsync(progress: new Progress&lt;MatDeviceStart&gt;(start => ShowCode(start.UserCode)), cancellationToken: cancel.Token);
/// if (result.Outcome == MatDeviceOutcome.SignedIn) settings.Key = store.Save(connectionId, result.Token!);
/// </code>
/// The key and the secret of the device are in no text of this class: not in a <c>Detail</c>, an exception or a <c>ToString</c>. What a server or the system answers is never quoted there either,
/// only its status, a short error code and the kind of the failure.
/// </summary>
public sealed class MatDeviceClient : IDisposable
{
    private const int ShortestInterval = 2;
    private const int LongestInterval = 3600;
    private const int LongestLife = 86400;
    private const int FailuresInARow = 3;
    private const int DeviceNameLimit = 80;

    private static readonly TimeSpan RequestTime = TimeSpan.FromSeconds(30);
    private static readonly TimeSpan SlowDown = TimeSpan.FromSeconds(5);

    private readonly MatDeviceClientOptions _options;
    private readonly HttpClient _http;
    private readonly CancellationTokenSource _closed = new();

    /// <summary>A client for one server.</summary>
    public MatDeviceClient(MatDeviceClientOptions options)
    {
        ArgumentNullException.ThrowIfNull(options);
        ArgumentException.ThrowIfNullOrWhiteSpace(options.ClientId);
        ArgumentException.ThrowIfNullOrWhiteSpace(options.DeviceName);
        _options = options;
        // no redirect is followed: the secret of the device goes to the server the person named and to no other
        _http = new HttpClient(options.Handler ?? new HttpClientHandler { UseCookies = false, AllowAutoRedirect = false }, disposeHandler: options.Handler is null)
        {
            Timeout = RequestTime,
            MaxResponseContentBufferSize = 1024 * 1024, // an answer has a few hundred bytes
        };
        _http.DefaultRequestHeaders.Accept.Add(new MediaTypeWithQualityHeaderValue("application/json"));
        if (!string.IsNullOrWhiteSpace(options.UserAgent))
        {
            _http.DefaultRequestHeaders.TryAddWithoutValidation("User-Agent", options.UserAgent);
        }
    }

    /// <summary>The name of this computer for the list of devices at the server: <c>Example · ANNAS-PC</c>, at most 80 characters.</summary>
    public static string DefaultDeviceName(string product)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(product);
        var computer = Environment.MachineName;
        var name = string.IsNullOrWhiteSpace(computer) ? product : $"{product} · {computer}";
        if (name.Length <= DeviceNameLimit)
        {
            return name;
        }

        // not through the middle of a character of two units
        return name[..(char.IsHighSurrogate(name[DeviceNameLimit - 1]) ? DeviceNameLimit - 1 : DeviceNameLimit)].TrimEnd();
    }

    /// <summary>
    /// The whole way: starts, tells <paramref name="progress"/> the code, opens the page, polls until the person has decided, the code has expired or <paramref name="cancellationToken"/> ends it.
    /// Every expected end is a result and no exception; <see cref="Dispose"/> ends it like a cancel. <paramref name="openBrowser"/> gets an address that was checked; without it
    /// <see cref="MatBrowser.Open"/> takes it. Both are called where this method was called (on the thread of the user interface when it was called there). A program shows the code while it
    /// waits, with a button that opens <see cref="MatDeviceStart.VerificationUrl"/> once more.
    /// </summary>
    /// <remarks>
    /// A poll that gets no answer, or an error of the server (5xx), is tried again: only the third in a row ends the sign-in. The next poll then waits 5 seconds longer, as after
    /// <see cref="MatDevicePollState.SlowDown"/>.
    /// </remarks>
    public async Task<MatDeviceSignInResult> SignInAsync(Action<string>? openBrowser = null, IProgress<MatDeviceStart>? progress = null, CancellationToken cancellationToken = default)
    {
        ObjectDisposedException.ThrowIf(_closed.IsCancellationRequested, this);
        using var ends = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken, _closed.Token);
        try
        {
            var start = await StartAsync(ends.Token); // back to where the caller is: the two calls below may touch its window
            progress?.Report(start);
            if (openBrowser is null)
            {
                MatBrowser.Open(start.VerificationUrl); // when no browser opens, the person still has the button and the code
            }
            else
            {
                openBrowser(start.VerificationUrl);
            }

            return await WaitAsync(start, ends.Token).ConfigureAwait(false);
        }
        catch (Exception exception) when ((exception is OperationCanceledException && ends.IsCancellationRequested) || (exception is ObjectDisposedException && _closed.IsCancellationRequested))
        {
            return new MatDeviceSignInResult(MatDeviceOutcome.Cancelled, Detail: "the program cancelled the sign-in");
        }
        catch (MatDeviceException exception)
        {
            return new MatDeviceSignInResult(exception.Outcome, Detail: exception.Message);
        }
    }

    /// <summary>Starts a sign-in (<c>POST device/start</c>). Throws a <see cref="MatDeviceException"/> when the server gives none, also when the page it names may not be opened.</summary>
    public async Task<MatDeviceStart> StartAsync(CancellationToken cancellationToken = default)
    {
        const string Call = "device/start";
        var answer = await PostAsync(
            Call,
            json =>
            {
                json.WriteString("client", _options.ClientId);
                json.WriteString("deviceName", _options.DeviceName);
                if (Platform() is { } platform)
                {
                    json.WriteString("platform", platform);
                }
            },
            cancellationToken).ConfigureAwait(false);

        switch (answer.Status)
        {
            // it has no such address, takes no POST there, or wants a key where a device has none yet: a server from before the sign-in in the browser
            case 401 or 404 or 405:
                throw new MatDeviceException(MatDeviceOutcome.NotSupported, answer.Says(Call), answer.Status);
            case < 200 or > 299:
                throw new MatDeviceException(MatDeviceOutcome.Failed, answer.Says(Call), answer.Status);
        }

        if (answer.Text("deviceCode") is not { } deviceCode || answer.Text("verificationUrl") is not { } page)
        {
            throw new MatDeviceException(MatDeviceOutcome.Failed, $"{answer.Says(Call)} without a code and a page", answer.Status);
        }

        var url = Uri.TryCreate(page, UriKind.Absolute, out var uri) && (uri.Scheme == Uri.UriSchemeHttps || (uri.Scheme == Uri.UriSchemeHttp && Server().Scheme == Uri.UriSchemeHttp))
            ? uri.AbsoluteUri
            : throw new MatDeviceException(MatDeviceOutcome.Failed, $"{Call} named a page that is not opened: only https, or http when the server's address is http", answer.Status);
        return new MatDeviceStart(
            deviceCode,
            answer.Text("userCode") ?? string.Empty,
            url,
            Math.Clamp(answer.Number("interval") ?? 5, 1, LongestInterval),
            Math.Clamp(answer.Number("expiresIn") ?? 600, 1, LongestLife));
    }

    /// <summary>
    /// Asks once whether the person has decided (<c>POST device/poll</c>). The key comes with one answer only: whoever polls keeps it. Throws a <see cref="MatDeviceException"/> for everything that
    /// is no <see cref="MatDevicePollState"/>.
    /// </summary>
    public async Task<MatDevicePoll> PollAsync(string deviceCode, CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(deviceCode);
        const string Call = "device/poll";
        var answer = await PostAsync(Call, json => json.WriteString("deviceCode", deviceCode), cancellationToken).ConfigureAwait(false);
        switch (answer.Status)
        {
            case 200:
                return answer.Text("token") is { } token
                    ? new MatDevicePoll(MatDevicePollState.Token, token, answer.Text("accountName"))
                    : throw new MatDeviceException(MatDeviceOutcome.Failed, $"{answer.Says(Call)} without a key", answer.Status);
            case 428:
                return new MatDevicePoll(MatDevicePollState.Pending);
            case 429:
                return new MatDevicePoll(MatDevicePollState.SlowDown);
        }

        return answer.Code switch
        {
            "authorization_pending" => new MatDevicePoll(MatDevicePollState.Pending),
            "slow_down" => new MatDevicePoll(MatDevicePollState.SlowDown),
            "access_denied" => new MatDevicePoll(MatDevicePollState.Denied),
            "expired_token" => new MatDevicePoll(MatDevicePollState.Expired),
            _ => throw new MatDeviceException(MatDeviceOutcome.Failed, answer.Says(Call), answer.Status),
        };
    }

    /// <summary>Closes the connection. A sign-in that still runs ends as <see cref="MatDeviceOutcome.Cancelled"/>.</summary>
    public void Dispose()
    {
        if (_closed.IsCancellationRequested)
        {
            return;
        }

        _closed.Cancel(); // first: a sign-in that runs sees the end, not a client that is gone
        _closed.Dispose();
        _http.Dispose();
    }

    private async Task<MatDeviceSignInResult> WaitAsync(MatDeviceStart start, CancellationToken cancellationToken)
    {
        var life = TimeSpan.FromSeconds(start.ExpiresIn);
        var interval = TimeSpan.FromSeconds(Math.Max(ShortestInterval, start.Interval));
        var clock = Stopwatch.StartNew(); // the calls take time too
        var waited = TimeSpan.Zero;
        var failures = 0;
        while (waited < life && clock.Elapsed < life)
        {
            // the last wait is only as long as the code lives, whatever interval the server wants
            var left = life - (waited > clock.Elapsed ? waited : clock.Elapsed);
            var pause = interval < left ? interval : left;
            pause = pause.TotalSeconds < ShortestInterval ? TimeSpan.FromSeconds(ShortestInterval) : pause;
            await (_options.Delay ?? Task.Delay)(pause, cancellationToken).ConfigureAwait(false);
            cancellationToken.ThrowIfCancellationRequested();
            waited += pause;

            MatDevicePoll poll;
            try
            {
                poll = await PollAsync(start.DeviceCode, cancellationToken).ConfigureAwait(false);
                failures = 0;
            }
            catch (MatDeviceException exception) when (exception.Outcome == MatDeviceOutcome.Unreachable || exception.Status >= 500)
            {
                failures++;
                if (failures >= FailuresInARow)
                {
                    throw;
                }

                interval += SlowDown;
                continue;
            }

            switch (poll.State)
            {
                case MatDevicePollState.Token:
                    return new MatDeviceSignInResult(MatDeviceOutcome.SignedIn, poll.Token, poll.AccountName, "signed in");
                case MatDevicePollState.Denied:
                    return new MatDeviceSignInResult(MatDeviceOutcome.Denied, Detail: "refused on the page of the server");
                case MatDevicePollState.Expired:
                    return new MatDeviceSignInResult(MatDeviceOutcome.Expired, Detail: "the server says that the code has expired or was used");
                case MatDevicePollState.SlowDown:
                    interval += SlowDown;
                    break;
            }
        }

        return new MatDeviceSignInResult(MatDeviceOutcome.Expired, Detail: string.Create(CultureInfo.InvariantCulture, $"nobody decided in {start.ExpiresIn} s"));
    }

    private async Task<Answer> PostAsync(string call, Action<Utf8JsonWriter> body, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        using var request = new HttpRequestMessage(HttpMethod.Post, new Uri($"{Server().AbsoluteUri.TrimEnd('/')}/{_options.BasePath.Trim('/')}/{call}")) { Content = Json(body) };
        try
        {
            using var response = await _http.SendAsync(request, cancellationToken).ConfigureAwait(false);
            return new Answer((int)response.StatusCode, Read(await response.Content.ReadAsByteArrayAsync(cancellationToken).ConfigureAwait(false)));
        }
        catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested)
        {
            throw new MatDeviceException(MatDeviceOutcome.Unreachable, string.Create(CultureInfo.InvariantCulture, $"{call}: no answer in {RequestTime.TotalSeconds} s"));
        }
        catch (Exception exception) when (exception is HttpRequestException or IOException)
        {
            // the kind of the failure (NameResolutionError, SecureConnectionError) and never its words: they are not this class's to answer for
            var kind = (exception as HttpRequestException)?.HttpRequestError ?? HttpRequestError.Unknown;
            throw new MatDeviceException(MatDeviceOutcome.Unreachable, $"{call}: {kind} ({exception.GetBaseException().GetType().Name})");
        }
    }

    /// <summary>The address of the server without a user name, a query or a fragment.</summary>
    private Uri Server() =>
        Uri.TryCreate(_options.ServerUrl?.Trim(), UriKind.Absolute, out var uri) && (uri.Scheme == Uri.UriSchemeHttps || uri.Scheme == Uri.UriSchemeHttp) && uri.Host.Length > 0
            ? new UriBuilder(uri.Scheme, uri.Host, uri.Port, uri.AbsolutePath).Uri
            : throw new MatDeviceException(MatDeviceOutcome.Failed, "the address of the server is no http or https address");

    private static string? Platform() => OperatingSystem.IsWindows() ? "windows" : OperatingSystem.IsMacOS() ? "macos" : OperatingSystem.IsLinux() ? "linux" : null;

    // written and read by hand: a program that is published trimmed has no reflection for it
    private static ByteArrayContent Json(Action<Utf8JsonWriter> body)
    {
        using var buffer = new MemoryStream();
        using (var json = new Utf8JsonWriter(buffer))
        {
            json.WriteStartObject();
            body(json);
            json.WriteEndObject();
        }

        var content = new ByteArrayContent(buffer.ToArray());
        content.Headers.ContentType = new MediaTypeHeaderValue("application/json", "utf-8");
        return content;
    }

    /// <summary>The object of an answer; an answer that is none (a page, nothing at all) has no fields.</summary>
    private static JsonElement Read(byte[] body)
    {
        try
        {
            using var document = JsonDocument.Parse(body);
            return document.RootElement.Clone();
        }
        catch (JsonException)
        {
            return default;
        }
    }

    /// <summary>An answer of the server: its status and the fields of its JSON.</summary>
    private readonly record struct Answer(int Status, JsonElement Body)
    {
        /// <summary>The error code: <c>code</c> of problem details, else <c>error</c>.</summary>
        public string? Code => Text("code") ?? Text("error");

        /// <summary>A text of the answer. One of only spaces and one that cannot be read (half a character of two units, bytes of another encoding) count as missing.</summary>
        public string? Text(string name)
        {
            try
            {
                return Body.ValueKind == JsonValueKind.Object && Body.TryGetProperty(name, out var value) && value.ValueKind == JsonValueKind.String && value.GetString() is { } text
                    && !string.IsNullOrWhiteSpace(text) ? text : null;
            }
            catch (InvalidOperationException)
            {
                return null; // the parser takes such a text, only reading it fails
            }
        }

        public int? Number(string name) =>
            Body.ValueKind == JsonValueKind.Object && Body.TryGetProperty(name, out var value) && value.ValueKind == JsonValueKind.Number && value.TryGetInt32(out var number) ? number : null;

        /// <summary>The answer in words for a log. A code is quoted only when it looks like one (small letters and underscores): whatever else stands there stays out.</summary>
        public string Says(string call)
        {
            var words = string.Create(CultureInfo.InvariantCulture, $"{call} answered {Status}");
            return Code is { Length: <= 40 } code && code.All(c => c is (>= 'a' and <= 'z') or '_') ? $"{words} ({code})" : words;
        }

        /// <summary>Never the fields: the key may be one.</summary>
        public override string ToString() => string.Create(CultureInfo.InvariantCulture, $"Answer {{ Status = {Status} }}");
    }
}

/// <summary>Opens a page in the browser of the person.</summary>
public static class MatBrowser
{
    /// <summary>Opens <paramref name="url"/> when it is an <c>http</c> or <c>https</c> address. False for any other address (a file, a script, the scheme of another program) and when the system opened nothing.</summary>
    public static bool Open(string url)
    {
        if (!Uri.TryCreate(url, UriKind.Absolute, out var uri) || (uri.Scheme != Uri.UriSchemeHttps && uri.Scheme != Uri.UriSchemeHttp))
        {
            return false;
        }

        try
        {
            using var process = Process.Start(new ProcessStartInfo(uri.AbsoluteUri) { UseShellExecute = true }); // null when a running browser takes the page
            return true;
        }
        catch (Exception exception) when (exception is Win32Exception or InvalidOperationException or IOException or PlatformNotSupportedException)
        {
            return false;
        }
    }
}
