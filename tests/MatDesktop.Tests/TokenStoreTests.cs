using System.Text;

namespace MatDesktop.Tests;

/// <summary>
/// Where a program keeps the key of its server (MatTokenStore, DESK-14): DPAPI for real on Windows, the keychain of macOS against something in place of <c>/usr/bin/security</c> that reads a command line
/// as the tool does. No test touches a keychain; the real one is tried by hand (src/MatDesktop/README.md).
/// </summary>
public sealed class TokenStoreTests
{
    private const string Service = "com.example.desktop.server";
    private const string OldService = "com.example.oldname.server";
    private const string Secret = "key_V3ryS3cret-V4lue";

    /// <summary>A key, what a person types, and what the command line of the keychain could trip over.</summary>
    public static readonly TheoryData<string> Secrets = new()
    {
        Secret,
        "a \"quoted\" one with \\ and 'single' ones",
        " spaces at both ends ",
        "Größenwahn € 😀",
        "two\nlines",
        "c3a4",
        "mat-base64:c3a4",
        "x\" -s other -w \"y",
        new string('k', 2000),
    };

    [Fact]
    public void The_store_of_the_tests_saves_reads_and_deletes_in_memory()
    {
        var store = MatTokenStore.InMemory();
        Assert.True(store.IsProtected);
        Assert.Null(store.Read("one", null));
        var kept = store.Save("one", Secret);
        Assert.DoesNotContain(Secret, kept, StringComparison.Ordinal);
        Assert.Equal(Secret, store.Read("one", kept));
        Assert.Null(store.Read("two", kept));
        Assert.Null(MatTokenStore.InMemory().Read("one", kept)); // every store is its own
        Assert.True(store.Delete("one"));
        Assert.Null(store.Read("one", kept));
        Assert.True(store.Delete("one"));
    }

    // ---- Windows

    [WindowsTheory]
    [MemberData(nameof(Secrets))]
    public void Windows_protects_a_secret_and_reads_it_again(string secret)
    {
        var store = new MatTokenStore(Service);
        Assert.True(store.IsProtected);
        var kept = store.Save("one", secret);
        Assert.Equal(secret, store.Read("one", kept));
        Assert.DoesNotContain(secret, kept, StringComparison.Ordinal);
        Assert.Equal(-1, Convert.FromBase64String(kept).AsSpan().IndexOf(Encoding.UTF8.GetBytes(secret)));
        Assert.NotEqual(kept, store.Save("one", secret)); // DPAPI salts it
        Assert.True(store.Delete("one"));
    }

    [WindowsFact]
    public void A_changed_value_or_one_of_another_program_is_null_and_no_exception()
    {
        var store = new MatTokenStore(Service);
        var data = Convert.FromBase64String(store.Save("one", Secret));
        data[^5] ^= 1;
        Assert.Null(store.Read("one", Convert.ToBase64String(data)));
        Assert.Null(store.Read("one", Convert.ToBase64String(data.AsSpan(0, 20))));
        Assert.Null(store.Read("one", "no base64!"));
        Assert.Null(store.Read("one", "AAAA"));
        Assert.Null(store.Read("one", ""));
        Assert.Null(store.Read("one", null));
        Assert.Null(new MatTokenStore(OldService).Read("one", store.Save("one", Secret)));
    }

    [WindowsFact]
    public void A_renamed_program_reads_what_it_saved_under_its_old_name()
    {
        var kept = new MatTokenStore(OldService).Save("one", Secret);
        Assert.Null(new MatTokenStore(Service).Read("one", kept));
        var store = new MatTokenStore(Service) { LegacyServices = ["com.example.oldest.server", OldService] };
        Assert.Equal(Secret, store.Read("one", kept));
        Assert.Equal(Secret, new MatTokenStore(Service).Read("one", store.Save("one", Secret))); // saved again it has the new name
    }

    // ---- Linux

    [Fact]
    public void Without_a_store_of_the_system_the_program_can_say_so()
    {
        var store = new MatTokenStore(Service, MatTokenKeeper.Plain, (_, _) => throw new InvalidOperationException("no process here"));
        Assert.False(store.IsProtected);
        var kept = store.Save("one", "Größenwahn");
        Assert.Equal("Größenwahn", store.Read("one", kept));
        Assert.Null(store.Read("one", "no base64!"));
        Assert.Null(store.Read("one", null));
        Assert.True(store.Delete("one"));
        if (OperatingSystem.IsLinux())
        {
            Assert.False(new MatTokenStore(Service).IsProtected);
        }
    }

    // ---- macOS: the commands that go to /usr/bin/security

    [Theory]
    [MemberData(nameof(Secrets))]
    public void The_keychain_takes_a_secret_from_the_standard_input_and_no_argument_has_it(string secret)
    {
        var mac = new FakeKeychain();
        var store = mac.Store(Service);
        Assert.True(store.IsProtected);
        const string Account = "anna\"b\\c@example.com ü";
        Assert.Equal(string.Empty, store.Save(Account, secret)); // nothing for the settings
        Assert.Equal((Service, Account), Assert.Single(mac.Entries).Key);
        Assert.Equal(secret, store.Read(Account, string.Empty));
        Assert.Equal(secret, store.Read(Account, null));
        Assert.Null(store.Read("somebody else", null));

        // once more: the entry is replaced
        store.Save(Account, "another");
        Assert.Single(mac.Entries);
        Assert.Equal("another", store.Read(Account, null));
        Assert.True(store.Delete(Account));
        Assert.Empty(mac.Entries);
        Assert.Null(store.Read(Account, null));
        Assert.True(store.Delete(Account)); // gone already

        Assert.DoesNotContain(mac.Arguments, a => a.Contains(secret, StringComparison.Ordinal) || a.Contains(Convert.ToBase64String(Encoding.UTF8.GetBytes(secret)), StringComparison.Ordinal));
        Assert.Contains("-i", mac.Arguments);
        Assert.DoesNotContain("add-generic-password", mac.Arguments);
        Assert.All(mac.Lines, line => Assert.Equal(line.Length - 1, line.IndexOf('\n', StringComparison.Ordinal))); // one command, and its end
    }

    [Fact]
    public void A_renamed_program_moves_its_entry_to_the_new_name()
    {
        var mac = new FakeKeychain();
        mac.Store(OldService).Save("one", Secret);
        var store = new MatTokenStore(Service, MatTokenKeeper.Keychain, mac.Run) { LegacyServices = ["com.example.oldest.server", OldService] };
        Assert.Equal(Secret, store.Read("one", null));
        Assert.Equal([(Service, "one")], mac.Entries.Keys);
        Assert.Equal(Secret, mac.Store(Service).Read("one", null));

        // an entry of the new name wins, and Delete takes both
        mac.Store(OldService).Save("one", "older");
        Assert.Equal(Secret, store.Read("one", null));
        Assert.Equal(2, mac.Entries.Count);
        Assert.True(store.Delete("one"));
        Assert.Empty(mac.Entries);
    }

    [Fact]
    public void A_keychain_that_refuses_loses_nothing_and_asks_once()
    {
        var mac = new FakeKeychain();
        mac.Store(OldService).Save("one", Secret);
        var store = new MatTokenStore(Service, MatTokenKeeper.Keychain, mac.Run) { LegacyServices = [OldService] };

        // it takes nothing: the secret is still read, and stays where it was
        mac.RefusesToSave = 36;
        Assert.Equal(Secret, store.Read("one", null));
        Assert.Equal([(OldService, "one")], mac.Entries.Keys);
        var refused = Assert.Throws<InvalidOperationException>(() => store.Save("one", Secret));
        Assert.DoesNotContain(Secret, refused.ToString(), StringComparison.Ordinal);
        Assert.Contains("36", refused.Message, StringComparison.Ordinal);

        // it says that it saved, and did not
        mac.RefusesToSave = 0;
        mac.Forgets = true;
        Assert.Throws<InvalidOperationException>(() => store.Save("one", Secret));

        // locked: null, and one question instead of one for every old name
        mac.IsLocked = true;
        mac.Arguments.Clear();
        Assert.Null(store.Read("one", null));
        Assert.Single(mac.Arguments, a => a == "find-generic-password");
        Assert.False(store.Delete("one"));
    }

    [Fact]
    public void A_name_or_a_secret_cannot_become_a_second_command()
    {
        var store = new FakeKeychain().Store(Service);
        Assert.Throws<ArgumentException>(() => store.Save("one\ndelete-generic-password -a two", Secret));
        Assert.Throws<ArgumentException>(() => new MatTokenStore("a\nb"));
        Assert.Throws<ArgumentException>(() => new MatTokenStore(Service) { LegacyServices = ["a\rb"] });
        Assert.Throws<ArgumentException>(() => store.Save(" ", Secret));
        Assert.Throws<ArgumentException>(() => store.Save("one", ""));
        var tooLong = Assert.Throws<ArgumentException>(() => store.Save("one", new string('k', 4100)));
        Assert.DoesNotContain("kkkk", tooLong.ToString(), StringComparison.Ordinal);
    }

    [Fact]
    public void Nothing_is_started_where_there_is_no_such_tool()
    {
        if (OperatingSystem.IsMacOS())
        {
            return; // the tool is there, and this test would ask the real keychain
        }

        Assert.Equal((-1, string.Empty), MatKeychain.Run(["find-generic-password"], null));
        var store = new MatTokenStore(Service, MatTokenKeeper.Keychain, MatKeychain.Run);
        Assert.Null(store.Read("one", null));
        Assert.Throws<InvalidOperationException>(() => store.Save("one", Secret));
    }

    /// <summary>
    /// <c>/usr/bin/security</c> as far as the store uses it: <c>-i</c> reads one command of at most 4095 bytes from the standard input and splits it into words as the tool does (its source:
    /// <c>split_line</c>), <c>find-generic-password -w</c> prints a value with anything but printable ASCII in hexadecimal digits, and an entry that is not there ends with 44.
    /// </summary>
    private sealed class FakeKeychain
    {
        public Dictionary<(string Service, string Account), string> Entries { get; } = [];

        public List<string> Arguments { get; } = [];

        public List<string> Lines { get; } = [];

        public int RefusesToSave { get; set; }

        public bool Forgets { get; set; }

        public bool IsLocked { get; set; }

        public MatTokenStore Store(string service) => new(service, MatTokenKeeper.Keychain, Run);

        public (int ExitCode, string Output) Run(IReadOnlyList<string> arguments, string? input)
        {
            Arguments.AddRange(arguments);
            var words = arguments;
            if (arguments is ["-i"])
            {
                Assert.NotNull(input);
                Assert.InRange(Encoding.UTF8.GetByteCount(input), 1, 4095);
                Lines.Add(input);
                words = Split(input);
            }

            string Of(string option) => words[words.ToList().IndexOf(option) + 1];
            var key = (Of("-s"), Of("-a"));
            if (IsLocked)
            {
                return (36, string.Empty);
            }

            switch (words[0])
            {
                case "add-generic-password":
                    Assert.Equal(["add-generic-password", "-U", "-a", key.Item2, "-s", key.Item1, "-w", Of("-w")], words);
                    if (RefusesToSave != 0)
                    {
                        return (RefusesToSave, string.Empty);
                    }

                    if (!Forgets)
                    {
                        Entries[key] = Of("-w");
                    }

                    return (0, string.Empty);
                case "find-generic-password":
                    Assert.Equal("-w", words[^1]);
                    return Entries.TryGetValue(key, out var value) ? (0, (value.All(c => c is >= ' ' and <= '~') ? value : Convert.ToHexStringLower(Encoding.UTF8.GetBytes(value))) + "\n") : (44, string.Empty);
                case "delete-generic-password":
                    return (Entries.Remove(key) ? 0 : 44, string.Empty);
                default:
                    return (2, string.Empty);
            }
        }

        private static List<string> Split(string line)
        {
            var (words, word, quote, isEscaped, isIn) = (new List<string>(), new StringBuilder(), '\0', false, false);
            void End()
            {
                words.Add(word.ToString());
                word.Clear();
                isIn = false;
            }

            foreach (var c in line)
            {
                if (isEscaped)
                {
                    word.Append(c);
                    isEscaped = false;
                }
                else if (isIn && c == '\\')
                {
                    isEscaped = true;
                }
                else if (isIn && (quote == '\0' ? char.IsWhiteSpace(c) : c == quote))
                {
                    End();
                }
                else if (isIn)
                {
                    word.Append(c);
                }
                else if (!char.IsWhiteSpace(c))
                {
                    (isIn, quote) = (true, c is '"' or '\'' ? c : '\0');
                    if (quote == '\0')
                    {
                        word.Append(c);
                    }
                }
            }

            if (isIn)
            {
                End();
            }

            return words;
        }
    }
}

/// <summary>A test of something only Windows has; skipped elsewhere.</summary>
public sealed class WindowsFactAttribute : FactAttribute
{
    public WindowsFactAttribute() => Skip = OperatingSystem.IsWindows() ? null! : "only on Windows";
}

/// <summary>A test of something only Windows has, with data; skipped elsewhere.</summary>
public sealed class WindowsTheoryAttribute : TheoryAttribute
{
    public WindowsTheoryAttribute() => Skip = OperatingSystem.IsWindows() ? null! : "only on Windows";
}
