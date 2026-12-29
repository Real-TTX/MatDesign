using System.Collections.Concurrent;
using System.Globalization;
using System.Net;
using System.Net.Http.Json;
using System.Security.Claims;
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.RegularExpressions;
using MatPlatform;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.Metadata;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.AspNetCore.Razor.TagHelpers;
using Microsoft.AspNetCore.Routing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;

namespace MatPlatform.Tests;

/// <summary>The sign-in of a device in the browser (2.8.0, docs/PLATFORM.md "Devices"): the code, the question, the key, and everybody who must not get one.</summary>
public sealed partial class DeviceSignInTests
{
    private const string Page = "/Account/Devices";

    [Fact]
    public async Task A_device_gets_a_key_once_its_person_allowed_it()
    {
        await using var app = await StartAsync();
        var device = app.GetTestClient();
        var anna = await SignedInAsync(app, "anna");

        var start = await StartDeviceAsync(device, "matdrive-ios", "iPhone of Anna");
        Assert.Matches("^[A-HJKMNP-Z]{4}-[0-9]{4}$", start.UserCode);
        Assert.Equal($"http://localhost{Page}?code={start.UserCode}", start.VerificationUrl);
        Assert.Equal((3, 600), (start.Interval, start.ExpiresIn));

        var waiting = await PollAsync(device, start);
        Assert.Equal(HttpStatusCode.Accepted, waiting.StatusCode);
        Assert.Equal("authorization_pending", (await waiting.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("code").GetString());
        Assert.Equal("no-store", waiting.Headers.CacheControl!.ToString());

        // The page asks, with the name the app gives the program and everything the person has to compare.
        var question = await anna.GetAsync($"{Page}?code={start.UserCode}");
        Assert.Contains("data-device-question", question, StringComparison.Ordinal);
        Assert.Contains(start.UserCode, question, StringComparison.Ordinal);
        Assert.Contains("MatDrive (iOS)", question, StringComparison.Ordinal);
        Assert.Contains("iPhone of Anna", question, StringComparison.Ordinal);
        Assert.Contains("The device gets your rights in Demo.", question, StringComparison.Ordinal);

        var allowed = await anna.PostAsync(new() { ["do"] = "allow", ["code"] = start.UserCode });
        Assert.Equal($"{Page}?result=allowed", allowed.Headers.Location!.OriginalString);

        var done = await PollAsync(device, start);
        Assert.Equal(HttpStatusCode.OK, done.StatusCode);
        var answer = await done.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal(("Anna", "anna@example.com"), (answer.GetProperty("accountName").GetString(), answer.GetProperty("email").GetString()));
        var key = answer.GetProperty("token").GetString()!;
        Assert.StartsWith(MatDeviceSignIn.KeyPrefix, key, StringComparison.Ordinal);

        // Once: whoever asks again gets nothing, and the app has kept only the hash.
        Assert.Equal(HttpStatusCode.Gone, (await PollAsync(device, start)).StatusCode);
        var kept = Assert.Single(Store(app).Entries);
        Assert.Equal(MatDeviceSignIn.Hash(key), kept.Key);
        Assert.DoesNotContain(key, kept.ToString(), StringComparison.Ordinal);

        // The key acts as the person, with the device beside it.
        Assert.Equal("anna|user|iPhone of Anna", await (await SendAsync(device, HttpMethod.Get, "/api/files", key)).Content.ReadAsStringAsync());

        // Signing out in the program ends the key.
        Assert.Equal(HttpStatusCode.NoContent, (await SendAsync(device, HttpMethod.Post, MatDeviceSignIn.Root + "/logout", key)).StatusCode);
        var refused = await SendAsync(device, HttpMethod.Get, "/api/files", key);
        Assert.Equal(HttpStatusCode.Unauthorized, refused.StatusCode);
        Assert.Equal("This device is no longer connected. Please sign in again.", (await refused.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("message").GetString());
        Assert.Empty(Store(app).Entries);
    }

    /// <summary>The client of the desktop programs (src/MatDesktop/Client, linked into these tests) goes the whole way at this server.</summary>
    [Theory]
    [InlineData("allow", MatDesktop.MatDeviceOutcome.SignedIn)]
    [InlineData("refuse", MatDesktop.MatDeviceOutcome.Denied)]
    [InlineData(null, MatDesktop.MatDeviceOutcome.Expired)]
    public async Task The_desktop_client_understands_every_answer(string? decision, MatDesktop.MatDeviceOutcome outcome)
    {
        var clock = new Clock();
        await using var app = await StartAsync(clock: clock);
        var anna = await SignedInAsync(app, "anna");
        var polls = 0;
        string? code = null;
        using var client = new MatDesktop.MatDeviceClient(new("http://localhost", "matdrive-desktop", "MatDrive · ANNAS-PC")
        {
            Handler = app.GetTestServer().CreateHandler(),
            Delay = async (_, _) =>
            {
                // one poll that finds nobody, then the decision (or ten minutes without one)
                if (++polls != 2) return;
                if (decision is null) clock.Now += TimeSpan.FromMinutes(10);
                else await anna.PostAsync(new() { ["do"] = decision, ["code"] = code! });
            },
        });

        var result = await client.SignInAsync(url => code = url.Split("code=")[1]);
        Assert.Equal((outcome, 2), (result.Outcome, polls));
        if (outcome == MatDesktop.MatDeviceOutcome.SignedIn)
        {
            Assert.Equal("Anna", result.AccountName);
            Assert.Equal("anna|user|MatDrive · ANNAS-PC", await (await SendAsync(app.GetTestClient(), HttpMethod.Get, "/api/files", result.Token!)).Content.ReadAsStringAsync());
        }
    }

    [Fact]
    public async Task The_code_is_found_however_it_is_typed()
    {
        await using var app = await StartAsync();
        var start = await StartDeviceAsync(app.GetTestClient());
        var anna = await SignedInAsync(app, "anna");
        foreach (var typed in new[] { start.UserCode.ToLowerInvariant(), start.UserCode.Replace("-", string.Empty, StringComparison.Ordinal), $" {start.UserCode.Replace('-', ' ')} " })
        {
            Assert.Contains("data-device-question", await anna.GetAsync($"{Page}?code={Uri.EscapeDataString(typed)}"), StringComparison.Ordinal);
        }

        var unknown = await anna.GetAsync($"{Page}?code=AAAA-0000");
        Assert.DoesNotContain("data-device-question", unknown, StringComparison.Ordinal);
        Assert.Contains("This code is no longer valid.", unknown, StringComparison.Ordinal);
    }

    [Fact]
    public async Task A_refused_device_gets_nothing()
    {
        await using var app = await StartAsync();
        var device = app.GetTestClient();
        var start = await StartDeviceAsync(device);
        var anna = await SignedInAsync(app, "anna");
        Assert.EndsWith("result=refused", (await anna.PostAsync(new() { ["do"] = "refuse", ["code"] = start.UserCode })).Headers.Location!.OriginalString, StringComparison.Ordinal);

        // Decided is decided: allowing it afterwards finds nothing.
        Assert.EndsWith($"?code={start.UserCode}", (await anna.PostAsync(new() { ["do"] = "allow", ["code"] = start.UserCode })).Headers.Location!.OriginalString, StringComparison.Ordinal);
        var answer = await PollAsync(device, start);
        Assert.Equal(HttpStatusCode.Forbidden, answer.StatusCode);
        Assert.Equal("access_denied", (await answer.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("code").GetString());
        Assert.Equal(HttpStatusCode.Gone, (await PollAsync(device, start)).StatusCode);
        Assert.Empty(Store(app).Entries);
    }

    [Fact]
    public async Task A_code_ends_after_ten_minutes_also_when_it_was_allowed()
    {
        var clock = new Clock();
        await using var app = await StartAsync(clock: clock);
        var device = app.GetTestClient();
        var anna = await SignedInAsync(app, "anna");
        var late = await StartDeviceAsync(device);
        var allowed = await StartDeviceAsync(device);
        await anna.PostAsync(new() { ["do"] = "allow", ["code"] = allowed.UserCode });

        clock.Now += TimeSpan.FromMinutes(10);
        Assert.Equal(HttpStatusCode.Gone, (await PollAsync(device, late)).StatusCode);
        Assert.Equal(HttpStatusCode.Gone, (await PollAsync(device, allowed)).StatusCode);
        Assert.DoesNotContain("data-device-question", await anna.GetAsync($"{Page}?code={late.UserCode}"), StringComparison.Ordinal);
        Assert.Empty(Store(app).Entries);
    }

    [Fact]
    public async Task Two_polls_at_the_same_moment_give_one_key()
    {
        await using var app = await StartAsync();
        var device = app.GetTestClient();
        var anna = await SignedInAsync(app, "anna");
        for (var round = 0; round < 10; round++)
        {
            Store(app).Entries.Clear();
            var start = await StartDeviceAsync(device);
            await anna.PostAsync(new() { ["do"] = "allow", ["code"] = start.UserCode });
            var answers = await Task.WhenAll(Enumerable.Range(0, 8).Select(_ => PollAsync(device, start)));
            Assert.Single(answers, a => a.StatusCode == HttpStatusCode.OK);
            Assert.Single(Store(app).Entries);
        }
    }

    [Fact]
    public async Task The_form_needs_the_session_of_the_browser_and_its_token()
    {
        await using var app = await StartAsync();
        var device = app.GetTestClient();
        var start = await StartDeviceAsync(device);
        var fields = new Dictionary<string, string> { ["do"] = "allow", ["code"] = start.UserCode };

        // Another page of the web posts with the cookies of the person, but without the token.
        var anna = await SignedInAsync(app, "anna");
        Assert.Equal(HttpStatusCode.BadRequest, (await anna.PostAsync(fields, withToken: false)).StatusCode);

        // Nobody is signed in: to the page, which asks for the sign-in and comes back with the code.
        using var content = new FormUrlEncodedContent(fields);
        var nobody = await device.PostAsync(MatDeviceSignIn.Root + "/form", content);
        Assert.Equal($"{Page}?code={start.UserCode}", nobody.Headers.Location!.OriginalString);
        Assert.Equal(HttpStatusCode.Accepted, (await PollAsync(device, start)).StatusCode);

        // A device cannot let another one in: its key is no session.
        var key = await ConnectAsync(app, anna);
        using var request = new HttpRequestMessage(HttpMethod.Post, MatDeviceSignIn.Root + "/form") { Content = new FormUrlEncodedContent(fields) };
        request.Headers.Authorization = new("Bearer", key);
        await device.SendAsync(request);
        Assert.Equal(HttpStatusCode.Accepted, (await PollAsync(device, start)).StatusCode);
    }

    [Fact]
    public async Task The_key_is_good_only_where_the_app_says_so()
    {
        await using var app = await StartAsync();
        var client = app.GetTestClient();
        var anna = await SignedInAsync(app, "anna");
        var key = await ConnectAsync(app, anna);

        Assert.Equal(HttpStatusCode.OK, (await SendAsync(client, HttpMethod.Get, "/api/files", key)).StatusCode);
        // the pages of the browser: the key opens nothing (the cookie scheme sends to its sign-in)
        Assert.Equal(HttpStatusCode.Redirect, (await SendAsync(client, HttpMethod.Get, "/page", key)).StatusCode);
        // and the session of the browser is no device
        Assert.Equal(HttpStatusCode.Unauthorized, (await anna.SendAsync(HttpMethod.Get, "/api/files")).StatusCode);

        foreach (var wrong in new[] { "mdk_", "mdk_" + new string('a', 43), key[..^1] + (key[^1] == 'A' ? 'B' : 'A'), "eyJhbGciOi.J9.x", key + new string('a', 300) })
        {
            Assert.Equal(HttpStatusCode.Unauthorized, (await SendAsync(client, HttpMethod.Get, "/api/files", wrong)).StatusCode);
        }
    }

    [Fact]
    public async Task The_rights_are_those_of_the_moment()
    {
        await using var app = await StartAsync();
        var client = app.GetTestClient();
        var key = await ConnectAsync(app, await SignedInAsync(app, "anna"));
        Store(app).Roles["anna"] = "admin";
        Assert.StartsWith("anna|admin|", await (await SendAsync(client, HttpMethod.Get, "/api/files", key)).Content.ReadAsStringAsync(), StringComparison.Ordinal);
        Assert.Equal(HttpStatusCode.NoContent, (await SendAsync(client, HttpMethod.Get, "/api/admins", key)).StatusCode);

        Store(app).Roles["anna"] = "user";
        var forbidden = await SendAsync(client, HttpMethod.Get, "/api/admins", key);
        Assert.Equal(HttpStatusCode.Forbidden, forbidden.StatusCode);
        Assert.Equal("You do not have the right to do this.", (await forbidden.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("message").GetString());

        // switched off: at the next request
        Store(app).Roles.TryRemove("anna", out _);
        Assert.Equal(HttpStatusCode.Unauthorized, (await SendAsync(client, HttpMethod.Get, "/api/files", key)).StatusCode);
    }

    [Fact]
    public async Task An_account_that_ends_between_allowing_and_the_poll_gives_no_key()
    {
        await using var app = await StartAsync();
        var device = app.GetTestClient();
        var anna = await SignedInAsync(app, "anna");
        var gone = await StartDeviceAsync(device);
        await anna.PostAsync(new() { ["do"] = "allow", ["code"] = gone.UserCode });
        Store(app).Roles.TryRemove("anna", out _);
        Assert.Equal(HttpStatusCode.Gone, (await PollAsync(device, gone)).StatusCode);

        // somebody set a new password: the app ends every device, and what was allowed but not fetched
        Store(app).Roles["anna"] = "user";
        var allowed = await StartDeviceAsync(device);
        await anna.PostAsync(new() { ["do"] = "allow", ["code"] = allowed.UserCode });
        app.Services.GetRequiredService<MatDeviceRequests>().Forget("anna");
        Assert.Equal(HttpStatusCode.Gone, (await PollAsync(device, allowed)).StatusCode);
        Assert.Empty(Store(app).Entries);
    }

    [Fact]
    public async Task A_person_sees_and_disconnects_only_their_own_devices()
    {
        await using var app = await StartAsync();
        var anna = await SignedInAsync(app, "anna");
        var bert = await SignedInAsync(app, "bert");
        Assert.Contains("No device connected yet", await anna.GetAsync(Page), StringComparison.Ordinal);
        var key = await ConnectAsync(app, anna, "iPad");
        var id = Assert.Single(Store(app).Entries).Value.Id;

        Assert.Contains("iPad", await anna.GetAsync(Page), StringComparison.Ordinal);
        Assert.DoesNotContain("iPad", await bert.GetAsync(Page), StringComparison.Ordinal);
        Assert.Equal(Page, (await bert.PostAsync(new() { ["do"] = "disconnect", ["id"] = id })).Headers.Location!.OriginalString);
        Assert.Equal(HttpStatusCode.OK, (await SendAsync(app.GetTestClient(), HttpMethod.Get, "/api/files", key)).StatusCode);

        Assert.EndsWith("result=disconnected", (await anna.PostAsync(new() { ["do"] = "disconnect", ["id"] = id })).Headers.Location!.OriginalString, StringComparison.Ordinal);
        Assert.Equal(HttpStatusCode.Unauthorized, (await SendAsync(app.GetTestClient(), HttpMethod.Get, "/api/files", key)).StatusCode);
    }

    [Fact]
    public async Task Two_devices_of_the_same_name_live_beside_each_other_up_to_the_limit()
    {
        await using var app = await StartAsync(o => o.MaxPerPerson = 2);
        var client = app.GetTestClient();
        var anna = await SignedInAsync(app, "anna");
        // every iPhone calls itself "iPhone": the second one must not sign the first out
        var first = await ConnectAsync(app, anna, "iPhone");
        var second = await ConnectAsync(app, anna, "iPhone");
        Assert.Equal(HttpStatusCode.OK, (await SendAsync(client, HttpMethod.Get, "/api/files", first)).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await SendAsync(client, HttpMethod.Get, "/api/files", second)).StatusCode);

        var third = await StartDeviceAsync(client, name: "iPhone");
        var answer = await anna.PostAsync(new() { ["do"] = "allow", ["code"] = third.UserCode });
        Assert.EndsWith("result=toomany", answer.Headers.Location!.OriginalString, StringComparison.Ordinal);
        Assert.Contains("more than 2 devices", await anna.GetAsync(answer.Headers.Location.OriginalString), StringComparison.Ordinal);
        Assert.Equal(HttpStatusCode.Accepted, (await PollAsync(client, third)).StatusCode);
    }

    [Fact]
    public async Task What_a_device_says_about_itself_is_only_text()
    {
        await using var app = await StartAsync();
        var anna = await SignedInAsync(app, "anna");
        var start = await StartDeviceAsync(app.GetTestClient(), "<b>evil</b>", "\"><script>alert(1)</script>\u202Eabc\n" + new string('x', 200));
        var html = await anna.GetAsync($"{Page}?code={start.UserCode}");
        Assert.DoesNotContain("<script>", html, StringComparison.Ordinal);
        Assert.DoesNotContain("<b>evil", html, StringComparison.Ordinal);
        Assert.DoesNotContain("\u202E", html, StringComparison.Ordinal);
        Assert.DoesNotContain(new string('x', 81), html, StringComparison.Ordinal);

        var nameless = await StartDeviceAsync(app.GetTestClient(), string.Empty, " \u200B ");
        Assert.Contains("<dd>?</dd>", await anna.GetAsync($"{Page}?code={nameless.UserCode}"), StringComparison.Ordinal);
    }

    [Fact]
    public async Task Only_so_many_devices_wait()
    {
        await using var app = await StartAsync(o => o.StartsPerMinute = 1000);
        var client = app.GetTestClient();
        for (var i = 0; i < MatDeviceRequests.MaxPerAddress; i++)
        {
            await StartDeviceAsync(client);
        }

        var more = await client.PostAsJsonAsync(MatDeviceSignIn.Root + "/start", new { client = "x", deviceName = "y" });
        Assert.Equal(HttpStatusCode.TooManyRequests, more.StatusCode);
        Assert.Contains("Too many devices", await more.Content.ReadAsStringAsync(), StringComparison.Ordinal);

        await using var limited = await StartAsync(o => o.StartsPerMinute = 2);
        var answers = new List<HttpStatusCode>();
        for (var i = 0; i < 3; i++)
        {
            answers.Add((await limited.GetTestClient().PostAsJsonAsync(MatDeviceSignIn.Root + "/start", new { client = "x", deviceName = "y" })).StatusCode);
        }

        Assert.Equal([HttpStatusCode.OK, HttpStatusCode.OK, HttpStatusCode.TooManyRequests], answers);
    }

    [Fact]
    public async Task A_stranger_who_takes_all_places_drives_out_their_own()
    {
        await using var app = await StartAsync();
        using var scope = app.Services.CreateScope();
        var devices = scope.ServiceProvider.GetRequiredService<MatDeviceSignIn>();
        MatDeviceStart? From(string address) => devices.Start("app", "iPhone", "https://demo.example.com", address);

        var people = Enumerable.Range(0, 200).Select(i => From($"192.0.2.{i}")!.UserCode).ToList();
        for (var i = 0; i < MatDeviceRequests.MaxWaiting - people.Count; i++)
        {
            Assert.NotNull(From($"198.51.100.{i / MatDeviceRequests.MaxPerAddress}"));
        }

        Assert.NotNull(From("203.0.113.1"));
        Assert.All(people, code => Assert.NotNull(devices.Find(code)));

        // one customer of a provider has a whole /64
        for (var i = 0; i < MatDeviceRequests.MaxPerAddress; i++)
        {
            Assert.NotNull(From($"2001:db8:1:2::{i + 1:x}"));
        }

        Assert.Null(From("2001:db8:1:2:ffff::1"));
        Assert.NotNull(From("2001:db8:1:3::1"));
    }

    [Fact]
    public async Task A_request_held_open_allows_nothing_once_all_devices_were_ended()
    {
        var reached = new TaskCompletionSource();
        await using var app = await StartAsync(o =>
        {
            var userId = o.UserId;
            o.UserId = user =>
            {
                reached.TrySetResult();
                return userId(user);
            };
        });
        var client = app.GetTestClient();
        var anna = await SignedInAsync(app, "anna");
        var start = await StartDeviceAsync(client);
        var fields = await anna.WithTokenAsync(new() { ["do"] = "allow", ["code"] = start.UserCode });

        // the session is checked, the body comes later
        reached = new TaskCompletionSource();
        var rest = new TaskCompletionSource();
        var answer = anna.SendAsync(HttpMethod.Post, MatDeviceSignIn.Root + "/form", new SlowContent(await new FormUrlEncodedContent(fields).ReadAsStringAsync(), "application/x-www-form-urlencoded", rest.Task));
        await reached.Task.WaitAsync(TimeSpan.FromSeconds(10));
        await Task.Delay(200);
        app.Services.GetRequiredService<MatDeviceRequests>().Forget("anna");
        rest.SetResult();

        Assert.DoesNotContain("allowed", (await answer).Headers.Location?.ToString() ?? string.Empty, StringComparison.Ordinal);
        Assert.Equal(HttpStatusCode.Accepted, (await PollAsync(client, start)).StatusCode);

        // a new request of a person who is signed in works
        await anna.PostAsync(new() { ["do"] = "allow", ["code"] = start.UserCode });
        Assert.Equal(HttpStatusCode.OK, (await PollAsync(client, start)).StatusCode);
    }

    [Fact]
    public async Task A_device_that_comes_in_while_all_devices_end_is_gone_too()
    {
        await using var app = await StartAsync();
        var start = await StartDeviceAsync(app.GetTestClient());
        await (await SignedInAsync(app, "anna")).PostAsync(new() { ["do"] = "allow", ["code"] = start.UserCode });
        Store(app).Adding = () => app.Services.GetRequiredService<MatDeviceRequests>().Forget("anna");

        Assert.Equal(HttpStatusCode.Gone, (await PollAsync(app.GetTestClient(), start)).StatusCode);
        Assert.Empty(Store(app).Entries);
    }

    [Fact]
    public async Task Nobody_else_shows_the_page_in_a_frame()
    {
        await using var app = await StartAsync();
        var page = await (await SignedInAsync(app, "anna")).SendAsync(HttpMethod.Get, Page);
        Assert.Equal("frame-ancestors 'self'", string.Join("; ", page.Headers.GetValues("Content-Security-Policy")));
    }

    [Fact]
    public async Task What_a_stranger_sends_is_small_also_when_it_does_not_say_how_long_it_is()
    {
        await using var app = await StartAsync();
        foreach (var path in new[] { "/start", "/poll" })
        {
            var body = "{\"deviceCode\": \"" + new string('a', 100_000) + "\"}";
            var answer = await app.GetTestClient().PostAsync(MatDeviceSignIn.Root + path, new SlowContent(body, "application/json", Task.CompletedTask));
            Assert.Equal(HttpStatusCode.BadRequest, answer.StatusCode);
        }

        // the form is read by ASP.NET Core: the server holds the limit
        var form = app.Services.GetRequiredService<EndpointDataSource>().Endpoints.OfType<RouteEndpoint>().Single(e => e.RoutePattern.RawText == MatDeviceSignIn.Root + "/form");
        Assert.Equal(16 * 1024, form.Metadata.GetMetadata<IRequestSizeLimitMetadata>()?.MaxRequestBodySize);
    }

    [Fact]
    public async Task A_broken_request_is_a_sentence_and_no_error_of_the_server()
    {
        await using var app = await StartAsync();
        foreach (var body in new[] { "", "no json", "[]", "null", "{\"deviceName\": 5}", "{\"deviceName\": \"" + new string('x', 5000) + "\"}" })
        {
            using var content = new StringContent(body, System.Text.Encoding.UTF8, "application/json");
            Assert.Equal(HttpStatusCode.BadRequest, (await app.GetTestClient().PostAsync(MatDeviceSignIn.Root + "/start", content)).StatusCode);
        }

        foreach (var code in new[] { null, "", "x", new string('x', 1000) })
        {
            Assert.Equal(HttpStatusCode.Gone, (await app.GetTestClient().PostAsJsonAsync(MatDeviceSignIn.Root + "/poll", new { deviceCode = code })).StatusCode);
        }
    }

    [Fact]
    public async Task The_sentences_are_German_or_English_and_the_address_is_the_public_one()
    {
        await using var app = await StartAsync(o =>
        {
            o.Language = http => http.Request.Headers.AcceptLanguage.ToString() == "de" ? "de" : "en";
            o.PublicUrl = _ => "https://files.example.com/";
        });
        var client = app.GetTestClient();
        client.DefaultRequestHeaders.Add("Accept-Language", "de");
        var start = await StartDeviceAsync(client);
        Assert.Equal($"https://files.example.com{Page}?code={start.UserCode}", start.VerificationUrl);
        Assert.Contains("Der Code gilt nicht mehr.", await MessageAsync(await client.PostAsJsonAsync(MatDeviceSignIn.Root + "/poll", new { deviceCode = "x" })), StringComparison.Ordinal);
        Assert.Contains("Dieses Gerät ist nicht mehr verbunden.", await MessageAsync(await SendAsync(client, HttpMethod.Get, "/api/files", "mdk_x")), StringComparison.Ordinal);

        var anna = await SignedInAsync(app, "anna", "de");
        var question = await anna.GetAsync($"{Page}?code={start.UserCode}");
        Assert.Contains("Dieses Gerät verbinden?", WebUtility.HtmlDecode(question), StringComparison.Ordinal);
    }

    [Fact]
    public async Task The_last_use_is_written_once_a_minute()
    {
        var clock = new Clock();
        await using var app = await StartAsync(clock: clock);
        var client = app.GetTestClient();
        var key = await ConnectAsync(app, await SignedInAsync(app, "anna"));
        for (var i = 0; i < 5; i++)
        {
            await SendAsync(client, HttpMethod.Get, "/api/files", key);
        }

        Assert.Equal(0, Store(app).Touched);
        clock.Now += TimeSpan.FromSeconds(61);
        for (var i = 0; i < 5; i++)
        {
            await SendAsync(client, HttpMethod.Get, "/api/files", key);
        }

        Assert.Equal(1, Store(app).Touched);
    }

    // ---- the app of these tests

    private static Task<WebApplication> StartAsync(Action<MatDeviceSignInOptions>? configure = null, Clock? clock = null)
        => DemoHost.StartAsync(
            services: services =>
            {
                services.AddSingleton<Devices>();
                if (clock is not null)
                {
                    services.AddSingleton<TimeProvider>(clock);
                    services.PostConfigureAll<AuthenticationSchemeOptions>(o => o.TimeProvider = clock);
                }

                services.AddAuthentication().AddMatDeviceSignIn<DemoDevices>(o =>
                {
                    o.AppName = "Demo";
                    o.Clients["matdrive-ios"] = "MatDrive (iOS)";
                    o.Language = _ => "en";
                    configure?.Invoke(o);
                });
            },
            endpoints: app =>
            {
                app.MapMatDeviceSignIn();
                app.MapGet("/api/files", (HttpContext http) => $"{http.User.FindFirstValue(ClaimTypes.NameIdentifier)}|{http.User.FindFirstValue(ClaimTypes.Role)}|{http.MatDevice()?.DeviceName}")
                    .RequireAuthorization(p => p.AddAuthenticationSchemes(MatDeviceSignIn.Scheme).RequireAuthenticatedUser());
                app.MapGet("/api/admins", () => Results.NoContent())
                    .RequireAuthorization(p => p.AddAuthenticationSchemes(MatDeviceSignIn.Scheme).RequireRole("admin"));
                app.MapGet("/page", () => "page").RequireAuthorization();
                app.MapGet("/as/{user}", (HttpContext http, string user) => http.SignInAsync("cookie", DemoDevices.Principal(user, "user")));
                app.MapGet(Page, (Delegate)RenderAsync).RequireAuthorization();
            });

    private static Devices Store(WebApplication app) => app.Services.GetRequiredService<Devices>();

    /// <summary>The tag helper as the page of an app draws it.</summary>
    private static async Task<IResult> RenderAsync(HttpContext http)
    {
        var helper = ActivatorUtilities.CreateInstance<MatDevicesTagHelper>(http.RequestServices);
        helper.ViewContext = new ViewContext { HttpContext = http };
        var output = new TagHelperOutput("mat-devices", [], (_, _) => Task.FromResult<TagHelperContent>(new DefaultTagHelperContent()));
        await helper.ProcessAsync(new TagHelperContext([], new Dictionary<object, object>(), "id"), output);
        using var writer = new StringWriter();
        output.WriteTo(writer, HtmlEncoder.Default);
        return Results.Text(writer.ToString(), "text/html");
    }

    private static async Task<MatDeviceStart> StartDeviceAsync(HttpClient client, string app = "matdrive-ios", string name = "iPhone")
    {
        var answer = await client.PostAsJsonAsync(MatDeviceSignIn.Root + "/start", new { client = app, deviceName = name });
        Assert.Equal(HttpStatusCode.OK, answer.StatusCode);
        return (await answer.Content.ReadFromJsonAsync<MatDeviceStart>())!;
    }

    private static Task<HttpResponseMessage> PollAsync(HttpClient client, MatDeviceStart start) => client.PostAsJsonAsync(MatDeviceSignIn.Root + "/poll", new { deviceCode = start.DeviceCode });

    private static async Task<string> ConnectAsync(WebApplication app, Browser person, string name = "iPhone")
    {
        var start = await StartDeviceAsync(app.GetTestClient(), name: name);
        await person.PostAsync(new() { ["do"] = "allow", ["code"] = start.UserCode });
        return (await (await PollAsync(app.GetTestClient(), start)).Content.ReadFromJsonAsync<JsonElement>()).GetProperty("token").GetString()!;
    }

    private static async Task<HttpResponseMessage> SendAsync(HttpClient client, HttpMethod method, string path, string key)
    {
        using var request = new HttpRequestMessage(method, path);
        request.Headers.TryAddWithoutValidation("Authorization", "Bearer " + key);
        return await client.SendAsync(request);
    }

    private static async Task<string> MessageAsync(HttpResponseMessage answer) => (await answer.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("message").GetString()!;

    private static async Task<Browser> SignedInAsync(WebApplication app, string user, string language = "en")
    {
        var browser = new Browser(app.GetTestClient(), language);
        await browser.GetAsync("/as/" + user);
        return browser;
    }

    /// <summary>A browser: it keeps its cookies and posts the token of the page it saw.</summary>
    private sealed partial class Browser(HttpClient client, string language)
    {
        private readonly Dictionary<string, string> _cookies = [];

        public async Task<string> GetAsync(string path) => await (await SendAsync(HttpMethod.Get, path)).Content.ReadAsStringAsync();

        public async Task<HttpResponseMessage> PostAsync(Dictionary<string, string> fields, bool withToken = true)
            => await SendAsync(HttpMethod.Post, MatDeviceSignIn.Root + "/form", new FormUrlEncodedContent(withToken ? await WithTokenAsync(fields) : fields));

        /// <summary>The fields with the token of the page that asks for them.</summary>
        public async Task<Dictionary<string, string>> WithTokenAsync(Dictionary<string, string> fields)
        {
            var token = Token().Match(await GetAsync($"{Page}?code={fields.GetValueOrDefault("code")}"));
            if (!token.Success)
            {
                // the page shows no form (no device, no question): the token of a question of its own
                var other = await StartDeviceAsync(client);
                token = Token().Match(await GetAsync($"{Page}?code={other.UserCode}"));
            }

            return new(fields) { [token.Groups[1].Value] = WebUtility.HtmlDecode(token.Groups[2].Value) };
        }

        public async Task<HttpResponseMessage> SendAsync(HttpMethod method, string path, HttpContent? content = null)
        {
            using var request = new HttpRequestMessage(method, path) { Content = content };
            request.Headers.Add("Accept-Language", language);
            if (_cookies.Count > 0)
            {
                request.Headers.Add("Cookie", string.Join("; ", _cookies.Select(c => $"{c.Key}={c.Value}")));
            }

            var answer = await client.SendAsync(request);
            foreach (var cookie in answer.Headers.TryGetValues("Set-Cookie", out var values) ? values : [])
            {
                var pair = cookie.Split(';')[0].Split('=', 2);
                _cookies[pair[0]] = pair[1];
            }

            return answer;
        }

        [GeneratedRegex("name=\"(__RequestVerificationToken)\" value=\"([^\"]+)\"")]
        private static partial Regex Token();
    }

    /// <summary>A body that does not say how long it is and sends its second half when it is told to.</summary>
    private sealed class SlowContent : HttpContent
    {
        private readonly byte[] _bytes;
        private readonly Task _rest;

        public SlowContent(string text, string contentType, Task rest)
        {
            _bytes = System.Text.Encoding.UTF8.GetBytes(text);
            _rest = rest;
            Headers.ContentType = new(contentType);
        }

        protected override async Task SerializeToStreamAsync(Stream stream, TransportContext? context)
        {
            await stream.WriteAsync(_bytes.AsMemory(0, _bytes.Length / 2));
            await stream.FlushAsync();
            await _rest;
            await stream.WriteAsync(_bytes.AsMemory(_bytes.Length / 2));
        }

        protected override bool TryComputeLength(out long length)
        {
            length = 0;
            return false;
        }
    }

    private sealed class Clock : TimeProvider
    {
        public DateTimeOffset Now { get; set; } = DateTimeOffset.UtcNow;

        public override DateTimeOffset GetUtcNow() => Now;
    }

    /// <summary>The table of the app: the devices by the hash of their key, the people with their role.</summary>
    private sealed class Devices
    {
        public ConcurrentDictionary<string, MatDevice> Entries { get; } = new();

        public ConcurrentDictionary<string, string> Roles { get; } = new(new Dictionary<string, string> { ["anna"] = "user", ["bert"] = "user" });

        public int Touched;

        /// <summary>Runs while a device is being added.</summary>
        public Action? Adding { get; set; }
    }

    private sealed class DemoDevices(Devices devices) : IMatDeviceStore
    {
        private static int _last;

        public static ClaimsPrincipal Principal(string user, string role)
            => new(new ClaimsIdentity([new Claim(ClaimTypes.NameIdentifier, user), new Claim(ClaimTypes.Role, role)], "demo"));

        public Task<MatDeviceAccount?> AccountAsync(string userId, CancellationToken ct)
            => Task.FromResult(devices.Roles.TryGetValue(userId, out var role)
                ? new MatDeviceAccount(userId, CultureInfo.InvariantCulture.TextInfo.ToTitleCase(userId), userId + "@example.com", Principal(userId, role))
                : null);

        public Task AddAsync(MatDevice device, string keyHash, CancellationToken ct)
        {
            devices.Entries[keyHash] = device with { Id = Interlocked.Increment(ref _last).ToString(CultureInfo.InvariantCulture) };
            devices.Adding?.Invoke();
            return Task.CompletedTask;
        }

        public Task<MatDevice?> FindAsync(string keyHash, CancellationToken ct) => Task.FromResult(devices.Entries.GetValueOrDefault(keyHash));

        public Task<IReadOnlyList<MatDevice>> ListAsync(string userId, CancellationToken ct)
            => Task.FromResult<IReadOnlyList<MatDevice>>([.. devices.Entries.Values.Where(d => d.UserId == userId).OrderByDescending(d => d.Created)]);

        public Task<bool> RemoveAsync(string userId, string id, CancellationToken ct)
            => Task.FromResult(devices.Entries.FirstOrDefault(d => d.Value.UserId == userId && d.Value.Id == id) is { Key: { } key } && devices.Entries.TryRemove(key, out _));

        public Task TouchAsync(string id, DateTimeOffset now, string? address, CancellationToken ct)
        {
            Interlocked.Increment(ref devices.Touched);
            var (key, device) = devices.Entries.First(d => d.Value.Id == id);
            devices.Entries[key] = device with { LastUsed = now, LastAddress = address };
            return Task.CompletedTask;
        }
    }
}
