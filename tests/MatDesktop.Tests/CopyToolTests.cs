using System.Diagnostics;
using System.Security.Cryptography;
using System.Text;

namespace MatDesktop.Tests;

/// <summary>tools/matdesktop-copy.js (CODE-03): the copy of a program carries the version on every file and a manifest, an older copy is cleaned up, and a WinForms tray takes the tokens only, the core of a program the sign-in and a form as data only.</summary>
public sealed class CopyToolTests : IDisposable
{
    private readonly string _folder = Path.Combine(Path.GetTempPath(), "matdesktop-copy-" + Guid.NewGuid().ToString("N")[..8]);

    public CopyToolTests()
    {
        Directory.CreateDirectory(_folder);
        File.WriteAllText(Path.Combine(_folder, "Example.csproj"), "<Project Sdk=\"Microsoft.NET.Sdk\"><ItemGroup><PackageReference Include=\"Avalonia\" Version=\"11.3.22\" /></ItemGroup></Project>");
    }

    public void Dispose() => Directory.Delete(_folder, recursive: true);

    /// <summary>Runs the tool with node; null when node is not on this machine (CI sets it up before the tests).</summary>
    private static (int Code, string Output)? Run(params string[] args)
    {
        var start = new ProcessStartInfo("node") { RedirectStandardOutput = true, RedirectStandardError = true, WorkingDirectory = Paths.Root };
        start.ArgumentList.Add(Path.Combine(Paths.Root, "tools", "matdesktop-copy.js"));
        foreach (var arg in args)
        {
            start.ArgumentList.Add(arg);
        }

        try
        {
            using var process = Process.Start(start)!;
            var output = process.StandardOutput.ReadToEnd() + process.StandardError.ReadToEnd();
            process.WaitForExit();
            return (process.ExitCode, output);
        }
        catch (System.ComponentModel.Win32Exception)
        {
            return null;
        }
    }

    private static string Sha(string text) => Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes(text)));

    [Fact]
    public void A_copy_marks_every_file_writes_the_manifest_and_removes_what_an_older_copy_left()
    {
        var copy = Path.Combine(_folder, "MatDesktop");
        Directory.CreateDirectory(Path.Combine(copy, "Controls"));
        File.WriteAllText(Path.Combine(copy, "Controls", "MatOld.cs"), $"// MatDesktop 0.0.1 – a copy from MatDesign, do not edit here\nnamespace MatDesktop;\n");
        File.WriteAllText(Path.Combine(copy, "Mine.cs"), "namespace Example;\n");

        if (Run(_folder) is not { } result)
        {
            return; // no node on this machine
        }

        Assert.Equal(0, result.Code);
        Assert.Contains("Avalonia.Themes.Fluent", result.Output, StringComparison.Ordinal);
        Assert.Contains("needs <PackageReference Include=\"Avalonia.FreeDesktop\"", result.Output, StringComparison.Ordinal);
        Assert.False(File.Exists(Path.Combine(copy, "Controls", "MatOld.cs")));
        Assert.True(File.Exists(Path.Combine(copy, "Mine.cs")));

        var manifest = File.ReadAllLines(Path.Combine(copy, "matdesktop.version"));
        Assert.StartsWith($"MatDesktop {MatDesktopInfo.Version} – a copy from MatDesign", manifest[0], StringComparison.Ordinal);
        var listed = manifest.Skip(1).Select(l => l.Split("  ", 2)).ToDictionary(p => p[1], p => p[0]);
        Assert.Contains("Tokens/MatTokens.g.cs", listed.Keys);
        Assert.Contains("Themes/Controls.axaml", listed.Keys);
        Assert.Contains("Setup/MatSetupWindow.cs", listed.Keys);
        foreach (var (file, hash) in listed)
        {
            var text = File.ReadAllText(Path.Combine(copy, file));
            Assert.Equal(hash, Sha(text));
            Assert.StartsWith(file.EndsWith(".axaml", StringComparison.Ordinal) ? $"<!-- MatDesktop {MatDesktopInfo.Version} – a copy" : $"// MatDesktop {MatDesktopInfo.Version} – a copy", text, StringComparison.Ordinal);
            Assert.Equal(File.ReadAllText(Path.Combine(Paths.Package, file)).Replace("\r\n", "\n", StringComparison.Ordinal), text[(text.IndexOf('\n', StringComparison.Ordinal) + 1)..]);
        }
    }

    [Fact]
    public void A_program_with_avalonia_desktop_needs_nothing_more_for_the_tray_of_linux()
    {
        File.WriteAllText(Path.Combine(_folder, "Example.csproj"), "<Project Sdk=\"Microsoft.NET.Sdk\"><ItemGroup><PackageReference Include=\"Avalonia\" Version=\"11.3.22\" /><PackageReference Include=\"Avalonia.Desktop\" Version=\"11.3.22\" /><PackageReference Include=\"Avalonia.Themes.Fluent\" Version=\"11.3.22\" /></ItemGroup></Project>");
        if (Run(_folder) is { } result)
        {
            Assert.Equal(0, result.Code);
            Assert.DoesNotContain("needs <PackageReference", result.Output, StringComparison.Ordinal);
        }
    }

    [Fact]
    public void A_winforms_tray_takes_the_tokens_and_the_colour_maths_only()
    {
        if (Run(_folder, "--tokens-only") is not { } result)
        {
            return;
        }

        Assert.Equal(0, result.Code);
        var copy = Path.Combine(_folder, "MatDesktop");
        var files = Directory.GetFiles(copy, "*.cs", SearchOption.AllDirectories).Select(f => Path.GetRelativePath(copy, f).Replace('\\', '/')).Order(StringComparer.Ordinal);
        Assert.Equal(SourceTests.AvaloniaFree.Take(3).Order(StringComparer.Ordinal), files);
        Assert.Contains("--tokens-only", File.ReadAllLines(Path.Combine(copy, "matdesktop.version"))[0], StringComparison.Ordinal);
        Assert.DoesNotContain("needs <PackageReference", result.Output, StringComparison.Ordinal);
    }

    [Fact]
    public void A_winforms_program_takes_every_file_without_avalonia_and_the_copy_builds_on_its_own()
    {
        if (Run(_folder, "--winforms") is not { } result)
        {
            return;
        }

        Assert.Equal(0, result.Code);
        var copy = Path.Combine(_folder, "MatDesktop");
        var files = Directory.GetFiles(copy, "*.cs", SearchOption.AllDirectories).Select(f => Path.GetRelativePath(copy, f).Replace('\\', '/')).Order(StringComparer.Ordinal);
        Assert.Equal(SourceTests.AvaloniaFree.Order(StringComparer.Ordinal), files);
        Assert.Contains("--winforms", File.ReadAllLines(Path.Combine(copy, "matdesktop.version"))[0], StringComparison.Ordinal);
        Assert.DoesNotContain("needs <PackageReference", result.Output, StringComparison.Ordinal);
        Assert.NotEqual(0, Run(_folder, "--winforms", "--tokens-only")!.Value.Code);
        AssertBuildsWithoutPackages(_folder);
    }

    /// <summary>A program of two projects: the core takes the sign-in, the program everything else. Together they are the whole package, and no type is in both (the compiler would warn: CS0436).</summary>
    [Fact]
    public void A_core_takes_the_sign_in_and_the_program_takes_everything_else()
    {
        var (core, program, whole) = (Project("Example.Core"), Project("Example"), Project("Whole"));
        if (Run(core, "--client") is not { } result)
        {
            return;
        }

        Assert.Equal(0, result.Code);
        Assert.DoesNotContain("needs <PackageReference", result.Output, StringComparison.Ordinal);
        Assert.Equal(["Client/MatDeviceClient.cs", "Client/MatTokenStore.cs", "Forms/MatFormModel.cs", "Forms/MatGradient.cs", "Forms/MatHsv.cs", "Forms/MatOrders.cs", "MatDesktopInfo.cs"], Files(core));
        Assert.EndsWith(" --client)", File.ReadAllLines(Path.Combine(core, "MatDesktop", "matdesktop.version"))[0], StringComparison.Ordinal);

        var rest = Run(program, "--no-client")!.Value;
        Assert.Equal(0, rest.Code);
        Assert.Contains("needs <PackageReference Include=\"Avalonia.Themes.Fluent\"", rest.Output, StringComparison.Ordinal);
        Assert.EndsWith(" --no-client)", File.ReadAllLines(Path.Combine(program, "MatDesktop", "matdesktop.version"))[0], StringComparison.Ordinal);
        Assert.Empty(Files(core).Intersect(Files(program)));

        Assert.Equal(0, Run(whole)!.Value.Code);
        Assert.Equal(Files(whole), Files(core).Concat(Files(program)).Order(StringComparer.Ordinal));

        // a program that had the whole copy and gets a core: what the core has now is taken away here
        Assert.Equal(0, Run(whole, "--no-client")!.Value.Code);
        Assert.Equal(Files(program), Files(whole));

        // and the core compiles without a package
        AssertBuildsWithoutPackages(core);

        string Project(string name)
        {
            var folder = Path.Combine(_folder, name);
            Directory.CreateDirectory(folder);
            File.WriteAllText(Path.Combine(folder, name + ".csproj"), "<Project Sdk=\"Microsoft.NET.Sdk\" />");
            return folder;
        }

        static List<string> Files(string folder) => [.. Directory.GetFiles(Path.Combine(folder, "MatDesktop"), "*", SearchOption.AllDirectories)
            .Select(f => Path.GetRelativePath(Path.Combine(folder, "MatDesktop"), f).Replace('\\', '/')).Where(f => f != "matdesktop.version").Order(StringComparer.Ordinal)];
    }

    [Theory]
    [InlineData("--client", "--no-client")]
    [InlineData("--client", "--winforms")]
    [InlineData("--no-client", "--tokens-only")]
    [InlineData("--clients", "--dry")]
    public void Two_parts_at_once_or_a_switch_that_is_none_copy_nothing(string first, string second)
    {
        if (Run(_folder, first, second) is { } result)
        {
            Assert.Equal(64, result.Code);
            Assert.False(Directory.Exists(Path.Combine(_folder, "MatDesktop")));
        }
    }

    /// <summary>The folder becomes a project without any package: what was copied compiles there, as in a WinForms program or a core.</summary>
    private static void AssertBuildsWithoutPackages(string folder)
    {
        File.WriteAllText(Directory.GetFiles(folder, "*.csproj").Single(),
            "<Project Sdk=\"Microsoft.NET.Sdk\"><PropertyGroup><TargetFramework>net10.0</TargetFramework><Nullable>enable</Nullable><ImplicitUsings>enable</ImplicitUsings>"
            + "<TreatWarningsAsErrors>true</TreatWarningsAsErrors></PropertyGroup></Project>");
        File.WriteAllText(Path.Combine(folder, "Directory.Build.props"), "<Project />");
        var build = new ProcessStartInfo("dotnet") { RedirectStandardOutput = true, RedirectStandardError = true, WorkingDirectory = folder };
        foreach (var arg in new[] { "build", "-nologo", "-v", "q" })
        {
            build.ArgumentList.Add(arg);
        }

        using var process = Process.Start(build)!;
        var output = process.StandardOutput.ReadToEnd() + process.StandardError.ReadToEnd();
        process.WaitForExit();
        Assert.True(process.ExitCode == 0, output);
    }

    [Fact]
    public void The_tool_refuses_a_folder_without_a_project_and_reads_the_version_from_the_project()
    {
        var empty = Path.Combine(_folder, "empty");
        Directory.CreateDirectory(empty);
        if (Run(empty) is { } result)
        {
            Assert.Equal(66, result.Code);
        }

        var tool = File.ReadAllText(Path.Combine(Paths.Root, "tools", "matdesktop-copy.js"));
        Assert.Contains("MatDesktopVersion", tool, StringComparison.Ordinal);
        Assert.Contains("a copy from MatDesign, do not edit here", tool, StringComparison.Ordinal);
    }
}
