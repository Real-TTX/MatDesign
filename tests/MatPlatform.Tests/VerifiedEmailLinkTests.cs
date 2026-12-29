using System.Security.Claims;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace MatPlatform.Tests;

/// <summary>
/// 2.6.0: people are linked by <c>sub</c>; an existing local account is linked by its address only when MatIdentity confirmed it (<c>email_verified</c>),
/// and then by the app's <see cref="IMatIdentityAccountLinks"/> (which remembers the <c>sub</c>) or, without one, after the account's password.
/// </summary>
public sealed class VerifiedEmailLinkTests
{
    [Fact]
    public async Task An_unconfirmed_address_links_nothing_and_keeps_no_pending_link()
    {
        var store = new LinkStore { Answer = _ => MatIdentitySignInResult.LinkRequired("42") };
        await using var app = await StartAsync(store, withLinks: true);
        var http = Context(app);

        var target = await MatIdentitySignIn.CompleteSignInAsync(http, Person(verified: false), "/groups");

        Assert.Equal("/login?local=1&ssoError=1&unverified=1", target);
        Assert.Empty(store.Linked);
        Assert.DoesNotContain(http.Response.Headers.SetCookie, c => c!.StartsWith(MatIdentityPendingLink.CookieName + "=", StringComparison.Ordinal)
            && !c.StartsWith(MatIdentityPendingLink.CookieName + "=;", StringComparison.Ordinal));
    }

    [Fact]
    public async Task An_unconfirmed_address_also_clears_an_older_pending_link()
    {
        var store = new LinkStore { Answer = _ => MatIdentitySignInResult.LinkRequired("42") };
        await using var app = await StartAsync(store, withLinks: false);
        var first = Context(app);
        MatIdentityPendingLink.Store(first, Person(verified: true), "42");

        var http = Context(app);
        http.Request.Headers.Cookie = first.Response.Headers.SetCookie.ToString().Split(';')[0];
        Assert.NotNull(MatIdentityPendingLink.Peek(http));

        Assert.Equal("/login?local=1&ssoError=1&unverified=1", await MatIdentitySignIn.CompleteSignInAsync(http, Person(verified: false)));
        Assert.Contains(http.Response.Headers.SetCookie, c => c!.StartsWith(MatIdentityPendingLink.CookieName + "=;", StringComparison.Ordinal));
    }

    [Fact]
    public async Task The_redirect_for_an_unconfirmed_address_can_be_set()
    {
        var store = new LinkStore { Answer = _ => MatIdentitySignInResult.LinkRequired("42") };
        await using var app = await StartAsync(store, withLinks: false, o => o.UnverifiedRedirect = "/confirm-first");

        Assert.Equal("/confirm-first", await MatIdentitySignIn.CompleteSignInAsync(Context(app), Person(verified: false)));
    }

    [Fact]
    public async Task A_confirmed_address_is_linked_by_the_app_and_signs_in_without_a_password()
    {
        var store = new LinkStore { Answer = _ => MatIdentitySignInResult.LinkRequired("42") };
        await using var app = await StartAsync(store, withLinks: true);
        var http = Context(app);

        var target = await MatIdentitySignIn.CompleteSignInAsync(http, Person(verified: true), "/groups");

        Assert.Equal("/groups", target);
        Assert.Equal([("42", "sub-anna")], store.Linked);
        Assert.DoesNotContain(http.Response.Headers.SetCookie, c => c!.StartsWith(MatIdentityPendingLink.CookieName + "=", StringComparison.Ordinal)
            && !c.StartsWith(MatIdentityPendingLink.CookieName + "=;", StringComparison.Ordinal));

        // The app remembered the sub: the next sign-in finds the account by it and links nothing again.
        store.Answer = p => store.Linked.Any(l => l.Subject == p.Subject) ? MatIdentitySignInResult.Success() : MatIdentitySignInResult.LinkRequired("42");
        Assert.Equal("/", await MatIdentitySignIn.CompleteSignInAsync(Context(app), Person(verified: true)));
        Assert.Single(store.Linked);
    }

    [Fact]
    public async Task A_confirmed_address_without_the_app_hook_is_linked_after_the_password_as_before()
    {
        var store = new LinkStore { Answer = _ => MatIdentitySignInResult.LinkRequired("42") };
        await using var app = await StartAsync(store, withLinks: false);
        var http = Context(app);

        Assert.Equal("/login?local=1&link=1", await MatIdentitySignIn.CompleteSignInAsync(http, Person(verified: true)));
        Assert.Contains(http.Response.Headers.SetCookie, c => c!.StartsWith(MatIdentityPendingLink.CookieName + "=CfDJ8", StringComparison.Ordinal));
    }

    [Fact]
    public async Task The_app_may_still_ask_for_the_password_or_refuse()
    {
        var store = new LinkStore
        {
            Answer = _ => MatIdentitySignInResult.LinkRequired("42"),
            LinkAnswer = (_, _) => MatIdentitySignInResult.LinkRequired("42"),
        };
        await using var app = await StartAsync(store, withLinks: true);

        var http = Context(app);
        Assert.Equal("/login?local=1&link=1", await MatIdentitySignIn.CompleteSignInAsync(http, Person(verified: true)));
        Assert.Contains(http.Response.Headers.SetCookie, c => c!.StartsWith(MatIdentityPendingLink.CookieName + "=CfDJ8", StringComparison.Ordinal));

        store.LinkAnswer = (_, _) => MatIdentitySignInResult.Refused("linked to another person");
        Assert.Equal("/AccessDenied", await MatIdentitySignIn.CompleteSignInAsync(Context(app), Person(verified: true)));
    }

    [Fact]
    public async Task A_person_found_by_sub_signs_in_whatever_the_address_says()
    {
        var store = new LinkStore { Answer = _ => MatIdentitySignInResult.Success() };
        await using var app = await StartAsync(store, withLinks: true);

        Assert.Equal("/", await MatIdentitySignIn.CompleteSignInAsync(Context(app), Person(verified: false)));
        Assert.Empty(store.Linked);
    }

    [Fact]
    public void The_users_class_is_registered_as_the_hook_when_it_implements_it()
    {
        static ServiceProvider Services<TUsers>()
            where TUsers : class, IMatIdentityUsers
        {
            var configuration = new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?>()).Build();
            var services = new ServiceCollection();
            services.AddLogging();
            services.AddSingleton(new LinkStore());
            services.AddAuthentication("cookie").AddCookie("cookie").AddMatIdentitySignIn<TUsers>(MatPlatformSettings.From(configuration, "demo"));
            return services.BuildServiceProvider();
        }

        using var with = Services<LinkingUsers>();
        using var without = Services<PlainUsers>();

        using var a = with.CreateScope();
        using var b = without.CreateScope();
        Assert.IsType<LinkingUsers>(a.ServiceProvider.GetService<IMatIdentityAccountLinks>());
        Assert.Null(b.ServiceProvider.GetService<IMatIdentityAccountLinks>());
    }

    [Theory]
    [InlineData("true", true)]
    [InlineData("True", true)]
    [InlineData("false", false)]
    [InlineData("yes", false)]
    [InlineData("1", false)]
    [InlineData(null, false)]
    public void The_claim_email_verified_is_read_strictly(string? value, bool expected)
    {
        var claims = new List<Claim> { new("sub", "sub-anna"), new("email", "anna@example.com"), new("sid", "sid-1") };
        if (value is not null)
        {
            claims.Add(new Claim("email_verified", value, ClaimValueTypes.Boolean));
        }

        var person = MatIdentitySignIn.PersonFrom(new ClaimsPrincipal(new ClaimsIdentity(claims, "test")), "the.id.token");

        Assert.Equal(expected, person.EmailVerified);
        Assert.Equal("sub-anna", person.Subject);
        Assert.Equal("anna@example.com", person.Email);
        Assert.Equal("sid-1", person.SessionId);
        Assert.Equal("the.id.token", person.IdToken);
        Assert.Null(person.Role);
        Assert.Null(person.Permissions);
    }

    private static Task<WebApplication> StartAsync(LinkStore store, bool withLinks, Action<MatIdentitySignInOptions>? signIn = null)
        => DemoHost.StartAsync(signIn: signIn, services: s =>
        {
            s.AddSingleton(store);
            // Replaces the demo's users class (registered as IMatIdentityUsers by AddMatIdentitySignIn) with one that answers from the store.
            if (withLinks)
            {
                s.AddScoped<IMatIdentityUsers, LinkingUsers>();
                s.AddScoped(sp => (IMatIdentityAccountLinks)sp.GetRequiredService<IMatIdentityUsers>());
            }
            else
            {
                s.AddScoped<IMatIdentityUsers, PlainUsers>();
            }
        });

    private static DefaultHttpContext Context(WebApplication app)
    {
        var http = new DefaultHttpContext { RequestServices = app.Services.CreateScope().ServiceProvider };
        http.Request.Scheme = "http";
        http.Request.Host = new HostString("demo.test");
        return http;
    }

    private static MatIdentityPerson Person(bool verified)
        => new("sub-anna", "anna@example.com", "Anna", "anna", null, "the.id.token", new ClaimsPrincipal()) { EmailVerified = verified };

    public sealed class LinkStore
    {
        public Func<MatIdentityPerson, MatIdentitySignInResult> Answer { get; set; } = _ => MatIdentitySignInResult.Success();

        /// <summary>What the hook answers; null: it links (records the account and the sub) and succeeds.</summary>
        public Func<string, MatIdentityPerson, MatIdentitySignInResult>? LinkAnswer { get; set; }

        public List<(string Account, string Subject)> Linked { get; } = [];
    }

    public sealed class PlainUsers(LinkStore store) : IMatIdentityUsers
    {
        public Task<MatIdentitySignInResult> SignInAsync(MatIdentityPerson person, HttpContext http, CancellationToken ct) => Task.FromResult(store.Answer(person));
    }

    public sealed class LinkingUsers(LinkStore store) : IMatIdentityUsers, IMatIdentityAccountLinks
    {
        public Task<MatIdentitySignInResult> SignInAsync(MatIdentityPerson person, HttpContext http, CancellationToken ct) => Task.FromResult(store.Answer(person));

        public Task<MatIdentitySignInResult> LinkVerifiedAsync(string account, MatIdentityPerson person, HttpContext http, CancellationToken ct)
        {
            if (store.LinkAnswer is { } answer)
            {
                return Task.FromResult(answer(account, person));
            }

            store.Linked.Add((account, person.Subject));
            return Task.FromResult(MatIdentitySignInResult.Success());
        }
    }
}
