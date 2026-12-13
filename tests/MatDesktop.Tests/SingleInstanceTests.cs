namespace MatDesktop.Tests;

/// <summary>DESK-05: the first start takes the instance, a second start hands its arguments to it and ends.</summary>
public sealed class SingleInstanceTests
{
    [Fact]
    public void A_second_start_hands_its_arguments_to_the_first_and_is_told_to_end()
    {
        var product = "MatDesktopTest" + Guid.NewGuid().ToString("N")[..8];
        using var first = new MatSingleInstance(product);
        AssertSecondStartArrives(first, () => new MatSingleInstance(product));
    }

    [Fact]
    public void The_names_carry_the_product_and_the_user_and_a_scope_keeps_two_copies_apart()
    {
        using var plain = new MatSingleInstance("Example Agent");
        using var scoped = new MatSingleInstance("Example Agent", "C:/dev/data");
        Assert.StartsWith(OperatingSystem.IsWindows() ? "Example_Agent.ShowWindow." : "Example_Agent-", Path.GetFileName(plain.PipeName), StringComparison.Ordinal);
        Assert.NotEqual(plain.PipeName, scoped.PipeName);
        Assert.DoesNotContain(' ', plain.PipeName);
    }

    [Fact]
    public void Windows_keeps_its_named_pipe()
    {
        if (!OperatingSystem.IsWindows())
        {
            return;
        }

        using var scoped = new MatSingleInstance("MatPhoto", @"C:\Users\anna\a very long data folder of a development run\that goes on and on\data");
        Assert.StartsWith("MatPhoto.ShowWindow.", scoped.PipeName, StringComparison.Ordinal);
        Assert.DoesNotContain('/', scoped.PipeName);
        Assert.DoesNotContain('\\', scoped.PipeName);
    }

    // The crash of MatPhoto on macOS (2026-12-13): $TMPDIR of about 50 characters, the product, the hash of MATPHOTO_DATA_DIR and the user made the socket path longer than 104.
    [Fact]
    public void A_very_long_temporary_folder_and_data_folder_still_give_a_socket_that_works()
    {
        if (OperatingSystem.IsWindows())
        {
            return;
        }

        var longTemp = Path.Combine(Path.GetTempPath(), "matdesktop-" + Guid.NewGuid().ToString("N"), new string('t', 120), new string('m', 60));
        Directory.CreateDirectory(longTemp);
        var dataFolder = "/Users/anna/Library/Application Support/" + new string('d', 200) + "/MatPhoto";
        var product = "MatPhotoTest" + Guid.NewGuid().ToString("N")[..8];
        try
        {
            using var first = new MatSingleInstance(product, dataFolder, longTemp);
            Assert.StartsWith("/", first.PipeName, StringComparison.Ordinal);
            Assert.True(System.Text.Encoding.UTF8.GetByteCount(first.PipeName) <= MatSingleInstance.SocketPathLimit, first.PipeName);
            Assert.False(first.PipeName.StartsWith(longTemp, StringComparison.Ordinal), "a path in the long folder would be too long");
            Assert.Equal(UnixFileMode.UserRead | UnixFileMode.UserWrite | UnixFileMode.UserExecute, File.GetUnixFileMode(Path.GetDirectoryName(first.PipeName)!));

            AssertSecondStartArrives(first, () => new MatSingleInstance(product, dataFolder, longTemp));
            Assert.Null(first.ListenFailure);

            // another data folder is another instance
            using var other = new MatSingleInstance(product, dataFolder + "2", longTemp);
            Assert.NotEqual(first.PipeName, other.PipeName);
        }
        finally
        {
            Directory.Delete(Path.GetDirectoryName(Path.GetDirectoryName(longTemp))!, recursive: true);
        }
    }

    [Fact]
    public void A_short_temporary_folder_is_used_and_a_link_in_its_place_is_never_followed()
    {
        if (OperatingSystem.IsWindows())
        {
            return;
        }

        var root = Path.Combine(Path.GetTempPath(), "mdt-" + Guid.NewGuid().ToString("N")[..8]);
        var elsewhere = Path.Combine(Path.GetTempPath(), "mdt-" + Guid.NewGuid().ToString("N")[..8]);
        Directory.CreateDirectory(root);
        Directory.CreateDirectory(elsewhere);
        try
        {
            var path = MatSingleInstance.SocketPath("Example", "Example.ShowWindow.anna", "anna", root);
            if (path.StartsWith(root, StringComparison.Ordinal))
            {
                var folder = Path.GetDirectoryName(path)!;
                Assert.Equal(UnixFileMode.UserRead | UnixFileMode.UserWrite | UnixFileMode.UserExecute, File.GetUnixFileMode(folder));

                // our own folder opened up is closed again
                File.SetUnixFileMode(folder, (UnixFileMode)0x1FF);
                Assert.Equal(path, MatSingleInstance.SocketPath("Example", "Example.ShowWindow.anna", "anna", root));
                Assert.Equal(UnixFileMode.UserRead | UnixFileMode.UserWrite | UnixFileMode.UserExecute, File.GetUnixFileMode(folder));

                // a link in its place: someone else's folder in a shared /tmp
                Directory.Delete(folder);
                Directory.CreateSymbolicLink(folder, elsewhere);
                Assert.False(MatSingleInstance.SocketPath("Example", "Example.ShowWindow.anna", "anna", root).StartsWith(root, StringComparison.Ordinal));
            }
            else
            {
                Assert.Fail("a short temporary folder was not taken: " + path);
            }
        }
        finally
        {
            Directory.Delete(root, recursive: true);
            Directory.Delete(elsewhere, recursive: true);
        }
    }

    private static void AssertSecondStartArrives(MatSingleInstance first, Func<MatSingleInstance> secondStart)
    {
        using var arrived = new ManualResetEventSlim();
        string[]? received = null;
        first.SecondStart += (_, args) =>
        {
            received = args;
            arrived.Set();
        };
        Assert.True(first.TryClaim([]));
        Assert.True(first.IsFirst);

        using var second = secondStart();
        Assert.False(second.TryClaim(["--show", "a file.txt"], TimeSpan.FromSeconds(5)));
        Assert.False(second.IsFirst);
        Assert.True(arrived.Wait(TimeSpan.FromSeconds(10)), "the first instance heard nothing");
        Assert.NotNull(received);
        Assert.Equal(["--show", "a file.txt"], received);
    }
}
