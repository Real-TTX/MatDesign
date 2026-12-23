// Plain C#, only System: the core of a program without a user interface takes it (tools/matdesktop-copy.js --client).
using System.ComponentModel;
using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Text;

namespace MatDesktop;

/// <summary>
/// Keeps a secret of the program (the key a server gave this computer) where only the person signed in to this computer can read it (DESK-14):
/// <list type="bullet">
///   <item>Windows: protected with DPAPI for the user. The protected value is what <see cref="Save"/> returns, and the program keeps it in its settings.</item>
///   <item>macOS: a password in the keychain of the user, under the name of the program and the account. <see cref="Save"/> returns an empty text.</item>
///   <item>Linux: there is no store that every system has. The value is only encoded and <see cref="IsProtected"/> is false: the program says so where the person connects.</item>
/// </list>
/// <code>
/// var store = new MatTokenStore("com.example.desktop.server");
/// settings.Key = store.Save(connectionId, secret);               // what comes back goes into the settings, on every system
/// var secret = store.Read(connectionId, settings.Key);           // null: gone or not readable, so the person signs in again
/// store.Delete(connectionId);                                    // and take settings.Key away
/// </code>
/// The secret is never an argument of a process, and it is in no exception. On macOS every call starts a process and may wait for the person (a keychain that is locked), so call it away from the
/// thread of the user interface.
/// </summary>
public sealed class MatTokenStore
{
    private readonly string _service;
    private readonly MatTokenKeeper _keeper;
    private readonly MatSecurityTool _security;
    private readonly Dictionary<string, string> _memory = new(StringComparer.Ordinal);
    private readonly IReadOnlyList<string> _legacyServices = [];

    /// <summary>The store of one program for one purpose: <paramref name="service"/> is its name there (<c>com.example.desktop.server</c>). Another name does not read what this one saved.</summary>
    public MatTokenStore(string service)
        : this(service, OperatingSystem.IsWindows() ? MatTokenKeeper.Windows : OperatingSystem.IsMacOS() ? MatTokenKeeper.Keychain : MatTokenKeeper.Plain, MatKeychain.Run)
    {
    }

    /// <summary>Tests: a keeper of their choosing, and something in place of <c>/usr/bin/security</c>.</summary>
    internal MatTokenStore(string service, MatTokenKeeper keeper, MatSecurityTool security)
    {
        _service = Name(service, nameof(service));
        _keeper = keeper;
        _security = security;
    }

    /// <summary>
    /// The names a renamed program had here before. What was saved under one of them is still read: on macOS it is then saved under the new name and the old entry removed; on Windows the value in the
    /// settings stays as it is until the next <see cref="Save"/>. A name is an entropy of DPAPI and a service of the keychain: when they were two different texts, name both.
    /// </summary>
    public IReadOnlyList<string> LegacyServices
    {
        get => _legacyServices;
        init => _legacyServices = [.. value.Select(name => Name(name, nameof(LegacyServices)))];
    }

    /// <summary>True when the system protects what is saved. False on Linux: the value in the settings can be read by whoever can read the file, and the program tells the person.</summary>
    public bool IsProtected => _keeper != MatTokenKeeper.Plain;

    /// <summary>A store for tests: in memory, gone with the object, without the keychain or the settings.</summary>
    public static MatTokenStore InMemory() => new("memory", MatTokenKeeper.Memory, MatKeychain.Run);

    /// <summary>
    /// Saves <paramref name="secret"/> for <paramref name="account"/> (the id of a connection, a user name), in place of the one before. Returns the value the program writes into its settings and gives back
    /// to <see cref="Read"/>; it is never the secret, but on Linux it is as good as it. Throws an <see cref="InvalidOperationException"/> when the system refuses (a keychain that stays locked): the
    /// secret is not saved then.
    /// </summary>
    public string Save(string account, string secret)
    {
        Name(account, nameof(account));
        ArgumentException.ThrowIfNullOrEmpty(secret);
        switch (_keeper)
        {
            case MatTokenKeeper.Memory:
                _memory[account] = secret;
                return "memory";
            case MatTokenKeeper.Windows:
                return Convert.ToBase64String(MatDataProtection.Protect(Encoding.UTF8.GetBytes(secret), Encoding.UTF8.GetBytes(_service)));
            case MatTokenKeeper.Keychain:
                MatKeychain.Save(_security, _service, account, secret);
                return string.Empty;
            default:
                return Convert.ToBase64String(Encoding.UTF8.GetBytes(secret));
        }
    }

    /// <summary>
    /// The secret of <paramref name="account"/>, or null when there is none or it cannot be read (another user or computer, a changed value, a keychain that stays locked).
    /// <paramref name="protectedValue"/> is what <see cref="Save"/> returned.
    /// </summary>
    public string? Read(string account, string? protectedValue)
    {
        Name(account, nameof(account));
        try
        {
            switch (_keeper)
            {
                case MatTokenKeeper.Memory:
                    return _memory.GetValueOrDefault(account);
                case MatTokenKeeper.Keychain:
                    return MatKeychain.Read(_security, _service, _legacyServices, account);
            }

            if (string.IsNullOrEmpty(protectedValue))
            {
                return null;
            }

            var data = Convert.FromBase64String(protectedValue);
            if (_keeper == MatTokenKeeper.Windows)
            {
                data = _legacyServices.Prepend(_service).Select(name => MatDataProtection.Unprotect(data, Encoding.UTF8.GetBytes(name))).FirstOrDefault(plain => plain is not null);
            }

            return data is { Length: > 0 } ? Encoding.UTF8.GetString(data) : null;
        }
        catch (Exception exception) when (exception is FormatException or InvalidOperationException)
        {
            return null;
        }
    }

    /// <summary>
    /// Removes the secret of <paramref name="account"/>, also the one under an old name. On Windows and Linux the value is in the settings of the program, which takes it away there. False when the
    /// keychain did not let it go; nothing to remove is true.
    /// </summary>
    public bool Delete(string account)
    {
        Name(account, nameof(account));
        _memory.Remove(account);
        return _keeper != MatTokenKeeper.Keychain || _legacyServices.Prepend(_service).Select(name => MatKeychain.Delete(_security, name, account)).ToList().TrueForAll(isGone => isGone);
    }

    /// <summary>A name in the store: something, and on one line (a line break would end the command that names it).</summary>
    private static string Name(string value, string parameter)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(value, parameter);
        return value.Any(char.IsControl) ? throw new ArgumentException("A name in the key store has no control characters.", parameter) : value;
    }
}

/// <summary>Where a <see cref="MatTokenStore"/> keeps its secrets.</summary>
internal enum MatTokenKeeper
{
    /// <summary>DPAPI, the value in the settings of the program.</summary>
    Windows,

    /// <summary>The keychain of macOS.</summary>
    Keychain,

    /// <summary>Not protected: only encoded, in the settings of the program.</summary>
    Plain,

    /// <summary>In the object, for tests.</summary>
    Memory,
}

/// <summary>Runs <c>/usr/bin/security</c> with arguments (which every process of the computer may read) and a line for its standard input (which none does): its exit code and what it wrote to its output.</summary>
internal delegate (int ExitCode, string Output) MatSecurityTool(IReadOnlyList<string> arguments, string? input);

/// <summary>
/// The keychain of macOS through <c>/usr/bin/security</c>. Its option <c>-w</c> without a value is no way for a program: it asks with <c>getpass(3)</c>, which reads from the terminal
/// (<c>/dev/tty</c>) before the standard input, asks twice and cuts after 128 characters. <c>security -i</c> takes whole commands from the standard input, so the secret is in no argument list.
/// <para>Not <c>SecItemAdd</c>: an entry a program makes itself belongs to the signature of that very build. A program that is signed ad hoc has another one after every update, and macOS would ask the
/// person each time. An entry made by <c>security</c> belongs to that tool of the system and stays readable, for the programs of this user as DPAPI has it on Windows.</para>
/// </summary>
internal static class MatKeychain
{
    /// <summary>The exit code for an entry that is not there (errSecItemNotFound, -25300, in its last eight bits).</summary>
    public const int NotFound = 44;

    /// <summary>The longest line <c>security -i</c> reads, its line break included; what follows would be read as another command.</summary>
    public const int LongestLine = 4095;

    /// <summary>In front of a secret that is not plain ASCII: <c>security</c> would print it in hexadecimal digits, which nothing tells from a secret of such digits.</summary>
    public const string EncodedMark = "mat-base64:";

    private static readonly TimeSpan Patience = TimeSpan.FromMinutes(2); // a locked keychain asks the person for its password

    public static void Save(MatSecurityTool security, string service, string account, string secret)
    {
        var stored = secret.All(c => c is >= ' ' and <= '~') && !secret.StartsWith(EncodedMark, StringComparison.Ordinal) ? secret : EncodedMark + Convert.ToBase64String(Encoding.UTF8.GetBytes(secret));
        var line = $"add-generic-password -U -a {Quote(account)} -s {Quote(service)} -w {Quote(stored)}\n";
        if (Encoding.UTF8.GetByteCount(line) > LongestLine)
        {
            throw new ArgumentException("The secret is longer than the keychain takes in one line.", nameof(secret));
        }

        var (exitCode, _) = security(["-i"], line);
        if (exitCode != 0 || Find(security, service, account) is not (0, { } found) || found != stored)
        {
            throw new InvalidOperationException($"The keychain did not take the secret (security {exitCode}).");
        }
    }

    public static string? Read(MatSecurityTool security, string service, IReadOnlyList<string> legacyServices, string account)
    {
        var (exitCode, stored) = Find(security, service, account);
        if (exitCode == 0)
        {
            return Decoded(stored);
        }

        // only when it is not there: a keychain that is locked or refused would ask for the old names too
        foreach (var old in exitCode == NotFound ? legacyServices : [])
        {
            if (Find(security, old, account) is not (0, { Length: > 0 } earlier) || Decoded(earlier) is not { } secret)
            {
                continue;
            }

            try
            {
                Save(security, service, account, secret);
                Delete(security, old, account);
            }
            catch (Exception exception) when (exception is InvalidOperationException or ArgumentException)
            {
                // it stays where it is and is read from there again
            }

            return secret;
        }

        return null;
    }

    /// <summary>True when there is no such entry any more.</summary>
    public static bool Delete(MatSecurityTool security, string service, string account) => security(["delete-generic-password", "-a", account, "-s", service], null).ExitCode is 0 or NotFound;

    public static (int ExitCode, string Output) Run(IReadOnlyList<string> arguments, string? input)
    {
        var start = new ProcessStartInfo("/usr/bin/security")
        {
            UseShellExecute = false,
            CreateNoWindow = true,
            RedirectStandardInput = true,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            StandardInputEncoding = new UTF8Encoding(encoderShouldEmitUTF8Identifier: false),
            StandardOutputEncoding = Encoding.UTF8,
        };
        foreach (var argument in arguments)
        {
            start.ArgumentList.Add(argument);
        }

        try
        {
            using var process = Process.Start(start);
            if (process is null)
            {
                return (-1, string.Empty);
            }

            var output = process.StandardOutput.ReadToEndAsync();
            _ = process.StandardError.ReadToEndAsync(); // read, so that the tool never waits for room, and never shown
            try
            {
                process.StandardInput.Write(input);
                process.StandardInput.Close();
            }
            catch (IOException)
            {
                // it has ended already: its exit code says why
            }

            if (!process.WaitForExit(Patience))
            {
                process.Kill();
                return (-1, string.Empty);
            }

            return (process.ExitCode, output.GetAwaiter().GetResult());
        }
        catch (Exception exception) when (exception is Win32Exception or InvalidOperationException or IOException)
        {
            return (-1, string.Empty);
        }
    }

    private static (int ExitCode, string Output) Find(MatSecurityTool security, string service, string account)
    {
        var (exitCode, output) = security(["find-generic-password", "-a", account, "-s", service, "-w"], null);
        return (exitCode, output.EndsWith('\n') ? output[..^1] : output); // the line break is the tool's, a space at the end is not
    }

    private static string? Decoded(string stored)
    {
        if (!stored.StartsWith(EncodedMark, StringComparison.Ordinal))
        {
            return stored.Length == 0 ? null : stored;
        }

        var secret = new byte[stored.Length];
        return Convert.TryFromBase64String(stored[EncodedMark.Length..], secret, out var length) ? Encoding.UTF8.GetString(secret, 0, length) : null;
    }

    /// <summary>A value as one word of a command line of <c>security -i</c>: in quotes, where a backslash takes the next character as it is.</summary>
    private static string Quote(string value) => $"\"{value.Replace("\\", "\\\\", StringComparison.Ordinal).Replace("\"", "\\\"", StringComparison.Ordinal)}\"";
}

/// <summary>DPAPI of Windows for the user signed in, called directly: the package <c>System.Security.Cryptography.ProtectedData</c> would be one more reference of every program (it makes the same two calls).</summary>
internal static class MatDataProtection
{
    private const int NoWindow = 1; // CRYPTPROTECT_UI_FORBIDDEN

    /// <summary>Protects <paramref name="data"/>; <paramref name="entropy"/> is needed again to read it.</summary>
    public static byte[] Protect(byte[] data, byte[] entropy)
    {
        var (result, error) = Call(CryptProtectData, data, entropy);
        return result ?? throw new InvalidOperationException($"Windows did not protect the secret (error {error}).");
    }

    /// <summary>What <see cref="Protect"/> was given, or null: another user, another entropy, a changed value.</summary>
    public static byte[]? Unprotect(byte[] data, byte[] entropy) => Call(CryptUnprotectData, data, entropy).Result;

    private static (byte[]? Result, int Error) Call(DataProtectionCall call, byte[] data, byte[] entropy)
    {
        var (input, salt, output) = (Blob.Of(data), Blob.Of(entropy), default(Blob));
        try
        {
            if (!call(ref input, IntPtr.Zero, ref salt, IntPtr.Zero, IntPtr.Zero, NoWindow, ref output))
            {
                return (null, Marshal.GetLastPInvokeError());
            }

            var result = new byte[output.Size];
            Marshal.Copy(output.Data, result, 0, output.Size);
            return (result, 0);
        }
        finally
        {
            input.Free();
            salt.Free();
            output.Free();
        }
    }

    private delegate bool DataProtectionCall(ref Blob input, IntPtr description, ref Blob entropy, IntPtr reserved, IntPtr prompt, int flags, ref Blob output);

    [DllImport("crypt32.dll", SetLastError = true)]
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool CryptProtectData(ref Blob input, IntPtr description, ref Blob entropy, IntPtr reserved, IntPtr prompt, int flags, ref Blob output);

    [DllImport("crypt32.dll", SetLastError = true)]
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool CryptUnprotectData(ref Blob input, IntPtr description, ref Blob entropy, IntPtr reserved, IntPtr prompt, int flags, ref Blob output);

    /// <summary>A DATA_BLOB: bytes outside of .NET.</summary>
    [StructLayout(LayoutKind.Sequential)]
    private struct Blob
    {
        public int Size;
        public IntPtr Data;

        public static Blob Of(byte[] bytes)
        {
            var blob = new Blob { Size = bytes.Length, Data = Marshal.AllocHGlobal(bytes.Length) };
            Marshal.Copy(bytes, 0, blob.Data, bytes.Length);
            return blob;
        }

        /// <summary>Overwrites the bytes, one of them is the secret, and gives them back (LocalFree, also for what Windows made).</summary>
        public readonly void Free()
        {
            if (Data != IntPtr.Zero)
            {
                Marshal.Copy(new byte[Size], 0, Data, Size);
                Marshal.FreeHGlobal(Data);
            }
        }
    }
}
