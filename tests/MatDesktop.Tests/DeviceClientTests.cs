using System.Net;
using System.Text;
using System.Text.Json;

namespace MatDesktop.Tests;

/// <summary>
/// The sign-in of a program at its server in the browser (MatDeviceClient, DESK-14) against an answer of the test's choosing: no network, no browser, no waiting. The forms are those of the servers:
/// problem details with <c>code</c> (and <c>error</c> beside it), and <c>{ "error", "message" }</c>.
/// </summary>
public sealed class DeviceClientTests
{
    private const string Server = "https://office.example.com";
    private const string Page = "https://office.example.com/Account/Devices/Link?code=WXYZ-1234";
    private const string DeviceCode = "device-code-7c1f0a";
    private const string Key = "key_V3ryS3cretV4lue";

    private static readonly string Started = Start(Page);
    private static readonly string Allowed = $$"""{"token":"{{Key}}","accountName":"Anna Berg"}""";

    private static string Start(string page, int interval = 3, int expiresIn = 600) =>
        $$"""{"deviceCode":"{{DeviceCode}}","userCode":"WXYZ-1234","verificationUrl":{{JsonSerializer.Serialize(page)}},"interval":{{interval}},"expiresIn":{{expiresIn}}}""";

    private static string Problem(string code) => $$"""{"type":"about:blank","title":"{{code}}","status":400,"detail":"Ein Satz.","code":"{{code}}"}""";

    [Fact]
    public async Task The_program_waits_is_allowed_and_gets_its_key()
    {
        var server = new FakeServer((200, Started), (428, Problem("authorization_pending")), (428, Problem("authorization_pending")), (200, Allowed));
        var opened = new List<string>();
        var shown = new Shown();
        using var client = server.Client();
        var result = await client.SignInAsync(opened.Add, shown);

        Assert.Equal((MatDeviceOutcome.SignedIn, Key, "Anna Berg"), (result.Outcome, result.Token, result.AccountName));
        Assert.Equal([Page], opened);
        var start = Assert.Single(shown.Starts);
        Assert.Equal((DeviceCode, "WXYZ-1234", Page, 3, 600), (start.DeviceCode, start.UserCode, start.VerificationUrl, start.Interval, start.ExpiresIn));

        // three polls, each after the interval
        Assert.Equal([3, 3, 3], server.Waits);
        Assert.Equal(["/api/apps/v1/device/start", "/api/apps/v1/device/poll", "/api/apps/v1/device/poll", "/api/apps/v1/device/poll"], server.Calls.Select(c => c.Address.AbsolutePath));
        Assert.All(server.Calls, c => Assert.Equal(("POST", "application/json"), (c.Method, c.ContentType)));

        // what is sent: the names of the contract, and the system the program runs on
        var sent = JsonDocument.Parse(server.Calls[0].Body).RootElement;
        Assert.Equal(["client", "deviceName", "platform"], sent.EnumerateObject().Select(p => p.Name));
        Assert.Equal(("example-desktop", "Example · \"ANNA-PC\""), (sent.GetProperty("client").GetString(), sent.GetProperty("deviceName").GetString()));
        Assert.Equal(OperatingSystem.IsWindows() ? "windows" : OperatingSystem.IsMacOS() ? "macos" : "linux", sent.GetProperty("platform").GetString());
        Assert.Equal($$"""{"deviceCode":"{{DeviceCode}}"}""", server.Calls[1].Body);
        Assert.Equal("Example/42 (windows)", server.Calls[0].UserAgent);
    }

    [Theory]
    [InlineData("/api/apps/v1", Server, "https://office.example.com/api/apps/v1/device/start")]
    [InlineData("/api/app/v1", Server + "/", "https://office.example.com/api/app/v1/device/start")]
    [InlineData("/api/v1", Server + ":8443", "https://office.example.com:8443/api/v1/device/start")]
    [InlineData("api/v1/", Server + "/office/", "https://office.example.com/office/api/v1/device/start")]
    [InlineData("/api/v1", " https://anna:pw@office.example.com/?a=b#c ", "https://office.example.com/api/v1/device/start")]
    public async Task The_path_of_the_api_is_the_servers(string basePath, string serverUrl, string expected)
    {
        var server = new FakeServer((200, Started), (200, Allowed));
        using var client = server.Client(serverUrl, basePath);
        Assert.Equal(MatDeviceOutcome.SignedIn, (await client.SignInAsync(_ => { })).Outcome);
        Assert.Equal([expected, expected.Replace("start", "poll", StringComparison.Ordinal)], server.Calls.Select(c => c.Address.AbsoluteUri));
    }

    /// <summary>The code of an error stands in <c>code</c> (problem details) or in <c>error</c>; a status of its own is enough too.</summary>
    [Theory]
    [InlineData(400, """{"code":"access_denied"}""", MatDeviceOutcome.Denied)]
    [InlineData(400, """{"error":"access_denied","message":"Refused."}""", MatDeviceOutcome.Denied)]
    [InlineData(400, """{"code":"expired_token"}""", MatDeviceOutcome.Expired)]
    [InlineData(400, """{"error":"expired_token","message":"Too late."}""", MatDeviceOutcome.Expired)]
    [InlineData(400, """{"code":"expired_token","error":"expired_token"}""", MatDeviceOutcome.Expired)]
    [InlineData(400, """{"code":null,"error":"access_denied"}""", MatDeviceOutcome.Denied)]
    [InlineData(400, """{"error":{"code":"access_denied"}}""", MatDeviceOutcome.Failed)]
    [InlineData(400, "", MatDeviceOutcome.Failed)]
    [InlineData(403, "<html>No</html>", MatDeviceOutcome.Failed)]
    [InlineData(200, """{"accountName":"Anna Berg"}""", MatDeviceOutcome.Failed)]
    [InlineData(200, """{"token":""}""", MatDeviceOutcome.Failed)]
    [InlineData(200, "[]", MatDeviceOutcome.Failed)]
    public async Task The_answer_of_a_poll_ends_the_sign_in(int status, string body, MatDeviceOutcome expected)
    {
        var server = new FakeServer((200, Started), (status, body));
        using var client = server.Client();
        var result = await client.SignInAsync(_ => { });
        Assert.Equal(expected, result.Outcome);
        Assert.Null(result.Token);
        Assert.Equal(2, server.Calls.Count);
        if (expected == MatDeviceOutcome.Failed)
        {
            Assert.Contains($"device/poll answered {status}", result.Detail, StringComparison.Ordinal);
        }
    }

    [Fact]
    public async Task Nobody_decides_until_the_code_has_expired()
    {
        var server = new FakeServer((200, Start(Page, interval: 3, expiresIn: 10))) { Then = (428, "") };
        using var client = server.Client();
        var result = await client.SignInAsync(_ => { });
        Assert.Equal(MatDeviceOutcome.Expired, result.Outcome);
        Assert.Equal([3, 3, 3, 2], server.Waits); // the last wait is only as long as the code lives, and never under two seconds
        Assert.Contains("10 s", result.Detail, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData(429, "")]
    [InlineData(400, """{"error":"slow_down"}""")]
    public async Task A_server_that_asks_for_fewer_polls_gets_them_five_seconds_later_from_then_on(int status, string body)
    {
        var server = new FakeServer((200, Started), (428, ""), (status, body), (428, ""), (status, body), (200, Allowed));
        using var client = server.Client();
        Assert.Equal(MatDeviceOutcome.SignedIn, (await client.SignInAsync(_ => { })).Outcome);
        Assert.Equal([3, 3, 8, 8, 13], server.Waits);
    }

    [Theory]
    [InlineData(0, 2)]
    [InlineData(1, 2)]
    [InlineData(-5, 2)]
    [InlineData(5, 5)]
    [InlineData(int.MaxValue, 600)] // the code lives for 600 seconds: nobody looks at a dead one for an hour
    public async Task A_poll_never_comes_faster_than_every_two_seconds(int interval, int expected)
    {
        var server = new FakeServer((200, Start(Page, interval)), (200, Allowed));
        using var client = server.Client();
        Assert.Equal(MatDeviceOutcome.SignedIn, (await client.SignInAsync(_ => { })).Outcome);
        Assert.Equal([expected], server.Waits);
    }

    [Theory]
    [InlineData(404)]
    [InlineData(405)]
    [InlineData(401)]
    public async Task A_server_from_before_the_sign_in_is_told_apart(int status)
    {
        var server = new FakeServer((status, "<html>Not found</html>"));
        using var client = server.Client();
        var opened = new List<string>();
        var result = await client.SignInAsync(opened.Add);
        Assert.Equal((MatDeviceOutcome.NotSupported, $"device/start answered {status}"), (result.Outcome, result.Detail));
        Assert.Empty(opened);
        Assert.Single(server.Calls);
    }

    [Theory]
    [InlineData(500, """{"code":"error"}""", "device/start answered 500 (error)")]
    [InlineData(429, """{"code":"rate_limited"}""", "device/start answered 429 (rate_limited)")]
    [InlineData(200, "<html>Sign in</html>", "device/start answered 200 without a code and a page")]
    [InlineData(200, """{"userCode":"WXYZ-1234"}""", "device/start answered 200 without a code and a page")]
    public async Task Any_other_start_fails_with_its_status(int status, string body, string detail)
    {
        var server = new FakeServer((status, body));
        using var client = server.Client();
        var result = await client.SignInAsync(_ => { });
        Assert.Equal((MatDeviceOutcome.Failed, detail), (result.Outcome, result.Detail));
        Assert.Single(server.Calls);
    }

    [Theory]
    [InlineData("")]
    [InlineData("office")]
    [InlineData("ftp://office.example.com")]
    [InlineData("file:///C:/Windows")]
    public async Task An_address_that_is_none_is_a_result_too(string serverUrl)
    {
        var server = new FakeServer((200, Started));
        using var client = server.Client(serverUrl);
        Assert.Equal(MatDeviceOutcome.Failed, (await client.SignInAsync(_ => { })).Outcome);
        Assert.Empty(server.Calls);
    }

    [Fact]
    public async Task A_server_that_cannot_be_reached_is_a_result()
    {
        var name = new FakeServer { Fails = _ => new HttpRequestException(HttpRequestError.NameResolutionError, "No such host is known") };
        using var client = name.Client();
        var result = await client.SignInAsync(_ => { });
        Assert.Equal(MatDeviceOutcome.Unreachable, result.Outcome);
        Assert.StartsWith("device/start: NameResolutionError", result.Detail, StringComparison.Ordinal);
        Assert.Single(name.Calls);

        // no answer in time: HttpClient cancels, the program did not
        var slow = new FakeServer { Fails = _ => new TaskCanceledException("timeout", new TimeoutException()) };
        using var waiting = slow.Client();
        Assert.Equal(MatDeviceOutcome.Unreachable, (await waiting.SignInAsync(_ => { })).Outcome);
    }

    /// <summary>The person is in the browser for minutes: a connection that is gone for a moment does not end the sign-in, three failures in a row do.</summary>
    [Fact]
    public async Task A_poll_that_fails_is_tried_again_and_the_third_in_a_row_ends_it()
    {
        var short_ = new FakeServer((200, Started), (503, ""), (428, ""), (502, ""), (500, ""), (200, Allowed));
        using (var client = short_.Client())
        {
            Assert.Equal(MatDeviceOutcome.SignedIn, (await client.SignInAsync(_ => { })).Outcome);
            Assert.Equal([3, 8, 8, 13, 18], short_.Waits);
        }

        var gone = new FakeServer((200, Started)) { Fails = call => call > 1 ? new HttpRequestException(HttpRequestError.ConnectionError) : null };
        using (var client = gone.Client())
        {
            Assert.Equal(MatDeviceOutcome.Unreachable, (await client.SignInAsync(_ => { })).Outcome);
            Assert.Equal(4, gone.Calls.Count);
        }

        var broken = new FakeServer((200, Started)) { Then = (500, """{"code":"error"}""") };
        using (var client = broken.Client())
        {
            var result = await client.SignInAsync(_ => { });
            Assert.Equal((MatDeviceOutcome.Failed, "device/poll answered 500 (error)"), (result.Outcome, result.Detail));
        }
    }

    /// <summary>A text that is no text (half a character of two units, bytes of another encoding, only spaces) counts as missing: the key that came with it is not lost, and a bad gateway is tried again.</summary>
    [Fact]
    public async Task A_text_that_cannot_be_read_counts_as_missing()
    {
        var name = new FakeServer((200, Started), (200, $$"""{"token":"{{Key}}","accountName":"Anna \ud83d"}"""));
        using (var client = name.Client())
        {
            var result = await client.SignInAsync(_ => { });
            Assert.Equal((MatDeviceOutcome.SignedIn, Key, (string?)null), (result.Outcome, result.Token, result.AccountName));
        }

        var gateway = new FakeServer((200, Started), (502, """{"error":"Nicht verfügbar"}"""), (200, Allowed)) { Encoding = Encoding.Latin1 };
        using (var client = gateway.Client())
        {
            Assert.Equal(MatDeviceOutcome.SignedIn, (await client.SignInAsync(_ => { })).Outcome);
        }

        foreach (var (start, poll) in new[] { (Started.Replace(DeviceCode, "  ", StringComparison.Ordinal), Allowed), (Started, """{"token":"  "}""") })
        {
            using var client = new FakeServer((200, start), (200, poll)).Client();
            var result = await client.SignInAsync(_ => { });
            Assert.Equal((MatDeviceOutcome.Failed, (string?)null), (result.Outcome, result.Token));
        }
    }

    /// <summary>A page that is closed disposes its client and has nobody left who cancels: that is the end Cancelled too, while it waits and while it asks.</summary>
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task Disposing_the_client_ends_a_sign_in_as_cancelled(bool whileItWaits)
    {
        MatDeviceClient? client = null;
        var server = new FakeServer((200, Started), (428, ""))
        {
            Then = (200, Allowed),
            IsAsync = true,
            OnCall = call =>
            {
                if (!whileItWaits && call == 3)
                {
                    client!.Dispose(); // the second poll is on its way, its answer is not there yet
                }
            },
        };
        server.OnWait = count =>
        {
            if (whileItWaits && count == 2)
            {
                client!.Dispose();
            }
        };
        client = server.Client();
        var result = await client.SignInAsync(_ => { });
        Assert.Equal((MatDeviceOutcome.Cancelled, (string?)null), (result.Outcome, result.Token));
        Assert.Equal(2, server.Calls.Count); // the start and one poll were answered

        client.Dispose(); // twice does no harm
        await Assert.ThrowsAsync<ObjectDisposedException>(() => client.SignInAsync(_ => { }));
    }

    [Fact]
    public async Task Cancel_ends_it_without_another_poll()
    {
        using var cancel = new CancellationTokenSource();
        var server = new FakeServer((200, Started), (428, "")) { Then = (200, Allowed) };
        server.OnWait = count =>
        {
            if (count == 2)
            {
                cancel.Cancel(); // while it waits for the second poll
            }
        };
        using var client = server.Client();
        var result = await client.SignInAsync(_ => { }, cancellationToken: cancel.Token);
        Assert.Equal(MatDeviceOutcome.Cancelled, result.Outcome);
        Assert.Null(result.Token);
        Assert.Equal(2, server.Calls.Count); // the start and one poll

        Assert.Equal(MatDeviceOutcome.Cancelled, (await client.SignInAsync(_ => { }, cancellationToken: cancel.Token)).Outcome);
        Assert.Equal(2, server.Calls.Count); // cancelled before it began: nothing is sent
    }

    [Theory]
    [InlineData(Server, "file:///C:/Windows/System32/calc.exe")]
    [InlineData(Server, "javascript:alert(1)")]
    [InlineData(Server, "example-app://open?x=1")]
    [InlineData(Server, "ms-settings:about")]
    [InlineData(Server, "\\\\server\\share\\file.exe")]
    [InlineData(Server, "/Account/Devices/Link?code=WXYZ-1234")]
    [InlineData(Server, "calc.exe")]
    [InlineData(Server, "http://office.example.com/Link")] // the server is https: its page is too
    [InlineData("http://192.168.1.20:8080", "ftp://192.168.1.20/Link")]
    public async Task A_page_that_is_no_page_of_the_web_is_never_opened(string serverUrl, string page)
    {
        var server = new FakeServer((200, Start(page))) { Then = (200, Allowed) };
        var opened = new List<string>();
        var shown = new Shown();
        using var client = server.Client(serverUrl);
        var result = await client.SignInAsync(opened.Add, shown);
        Assert.Equal(MatDeviceOutcome.Failed, result.Outcome);
        Assert.Empty(opened);
        Assert.Empty(shown.Starts); // the program must not offer it for a second try either
        Assert.Single(server.Calls);
        Assert.False(MatBrowser.Open(page.StartsWith("http:", StringComparison.Ordinal) ? "http:" : page));
    }

    [Theory]
    [InlineData("http://192.168.1.20:8080", "http://192.168.1.20:8080/Link?code=WXYZ-1234")]
    [InlineData("http://localhost:5080", "https://office.example.com/Link?code=WXYZ-1234")]
    [InlineData(Server, "https://public.example.com/Link?code=WXYZ-1234")] // the public address of the server may be another one
    public async Task Http_is_opened_for_a_server_of_http_only(string serverUrl, string page)
    {
        var server = new FakeServer((200, Start(page)), (200, Allowed));
        var opened = new List<string>();
        using var client = server.Client(serverUrl);
        Assert.Equal(MatDeviceOutcome.SignedIn, (await client.SignInAsync(opened.Add)).Outcome);
        Assert.Equal([page], opened);
    }

    /// <summary>The key and the secret of the device are in no text, whatever the server and the network do with them.</summary>
    [Fact]
    public async Task No_text_carries_the_key_or_the_secret_of_the_device()
    {
        var texts = new List<string>();
        foreach (var secret in new[] { Key, DeviceCode })
        {
            (int, string)[] answers =
            [
                (200, Allowed),
                (200, $"{secret} is no JSON"),
                (200, $$"""{"accountName":"{{secret}}"}"""),
                (400, $$"""{"code":"{{secret}}","error":"{{secret}}","message":"{{secret}}","detail":"{{secret}}"}"""),
                (500, secret),
            ];
            foreach (var answer in answers)
            {
                var server = new FakeServer((200, Started)) { Then = answer };
                using var client = server.Client();
                var shown = new Shown();
                var result = await client.SignInAsync(_ => { }, shown);
                texts.AddRange([result.Detail, result.ToString(), $"{result}", .. shown.Starts.Select(s => s.ToString())]);
                texts.Add(await TextOf(() => client.PollAsync(DeviceCode)));
                using var starting = new FakeServer(answer).Client();
                texts.Add(await TextOf(() => starting.StartAsync()));
            }

            var gone = new FakeServer { Fails = _ => new HttpRequestException(secret, new InvalidOperationException(secret)) };
            using var unreachable = gone.Client();
            texts.Add((await unreachable.SignInAsync(_ => { })).ToString());
            texts.Add(await TextOf(() => unreachable.PollAsync(DeviceCode)));
        }

        Assert.True(texts.Count > 40);
        Assert.All(texts, text =>
        {
            Assert.DoesNotContain(Key, text, StringComparison.OrdinalIgnoreCase);
            Assert.DoesNotContain(DeviceCode, text, StringComparison.OrdinalIgnoreCase);
        });
        Assert.Contains(texts, text => text.Contains("SignedIn", StringComparison.Ordinal)); // and one of them is a sign-in that worked

        static async Task<string> TextOf<T>(Func<Task<T>> call)
        {
            try
            {
                return $"{await call()}";
            }
            catch (MatDeviceException exception)
            {
                return exception.ToString();
            }
        }
    }

    [Fact]
    public async Task The_page_and_the_code_come_where_the_program_called()
    {
        var context = new CountingContext();
        var before = SynchronizationContext.Current;
        var server = new FakeServer((200, Started), (200, Allowed)) { IsAsync = true };
        using var client = server.Client();
        var seen = new List<SynchronizationContext?>();
        Task<MatDeviceSignInResult> signIn;
        SynchronizationContext.SetSynchronizationContext(context);
        try
        {
            signIn = client.SignInAsync(_ => seen.Add(SynchronizationContext.Current));
        }
        finally
        {
            SynchronizationContext.SetSynchronizationContext(before);
        }

        Assert.Equal(MatDeviceOutcome.SignedIn, (await signIn.WaitAsync(TimeSpan.FromSeconds(30))).Outcome);
        Assert.Same(context, Assert.Single(seen));
        Assert.InRange(context.Posts, 1, 2); // the polls do not go through the thread of the window
    }

    [Fact]
    public void The_name_of_the_computer_stands_behind_the_program_and_is_not_too_long()
    {
        Assert.Equal($"Example · {Environment.MachineName}", MatDeviceClient.DefaultDeviceName("Example"));
        Assert.Equal(80, MatDeviceClient.DefaultDeviceName(new string('x', 200)).Length);
        var cut = MatDeviceClient.DefaultDeviceName(new string('x', 79) + "\U0001F600");
        Assert.Equal(new string('x', 79), cut); // not half a character
        Assert.Throws<ArgumentException>(() => MatDeviceClient.DefaultDeviceName(" "));
        Assert.Throws<ArgumentException>(() => new MatDeviceClient(new MatDeviceClientOptions(Server, "", "ANNA-PC")));
    }

    /// <summary>What <c>IProgress</c> gets, at once (Progress&lt;T&gt; posts it).</summary>
    private sealed class Shown : IProgress<MatDeviceStart>
    {
        public List<MatDeviceStart> Starts { get; } = [];

        public void Report(MatDeviceStart value) => Starts.Add(value);
    }

    /// <summary>The thread of a window, as far as a call notices it.</summary>
    private sealed class CountingContext : SynchronizationContext
    {
        private int _posts;

        public int Posts => _posts;

        public override void Post(SendOrPostCallback d, object? state)
        {
            Interlocked.Increment(ref _posts);
            ThreadPool.QueueUserWorkItem(_ =>
            {
                SetSynchronizationContext(this);
                try
                {
                    d(state);
                }
                finally
                {
                    SetSynchronizationContext(null);
                }
            });
        }
    }

    private sealed record Call(string Method, Uri Address, string? ContentType, string? UserAgent, string Body);

    /// <summary>A server that gives its answers one after the other, then <see cref="Then"/>; <see cref="Waits"/> are the seconds the client wanted to wait.</summary>
    private sealed class FakeServer(params (int Status, string Body)[] answers) : HttpMessageHandler
    {
        public List<Call> Calls { get; } = [];

        public List<int> Waits { get; } = [];

        public (int Status, string Body) Then { get; init; } = (500, "the test has no more answers");

        public Func<int, Exception?>? Fails { get; init; }

        public Action<int>? OnWait { get; set; }

        /// <summary>Before a call is answered, with its number.</summary>
        public Action<int>? OnCall { get; init; }

        public bool IsAsync { get; init; }

        public Encoding Encoding { get; init; } = Encoding.UTF8;

        public MatDeviceClient Client(string serverUrl = Server, string basePath = "/api/apps/v1") => new(new MatDeviceClientOptions(serverUrl, "example-desktop", "Example · \"ANNA-PC\"")
        {
            BasePath = basePath,
            UserAgent = "Example/42 (windows)",
            Handler = this,
            Delay = (time, _) =>
            {
                Waits.Add((int)Math.Round(time.TotalSeconds));
                OnWait?.Invoke(Waits.Count);
                return Task.CompletedTask;
            },
        });

        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            cancellationToken.ThrowIfCancellationRequested();
            OnCall?.Invoke(Calls.Count + 1);
            if (IsAsync)
            {
                await Task.Delay(5, cancellationToken).ConfigureAwait(false);
            }

            var body = await request.Content!.ReadAsStringAsync(cancellationToken).ConfigureAwait(false);
            Calls.Add(new Call(request.Method.Method, request.RequestUri!, request.Content.Headers.ContentType?.MediaType, request.Headers.UserAgent.ToString(), body));
            if (Fails?.Invoke(Calls.Count) is { } failure)
            {
                throw failure;
            }

            var (status, text) = Calls.Count <= answers.Length ? answers[Calls.Count - 1] : Then;
            return new HttpResponseMessage((HttpStatusCode)status) { Content = new StringContent(text, Encoding, "application/json") };
        }
    }
}
