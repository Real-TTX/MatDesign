namespace MatDesktop.Tests;

/// <summary>Files dragged out of the file manager of Linux (<see cref="MatFileDrop"/>): the list it hands over. The drag itself is X11's: it was tried with Nautilus, Dolphin and Thunar.</summary>
public sealed class FileDropTests : IDisposable
{
    private readonly string _folder = Directory.CreateTempSubdirectory("matdesktop-drop-").FullName;

    public void Dispose() => Directory.Delete(_folder, recursive: true);

    [Fact]
    public void Of_a_list_of_addresses_the_files_and_folders_of_this_computer_are_taken()
    {
        var file = Path.Combine(_folder, "Rechnung #4 – Müller 100%.pdf");
        File.WriteAllText(file, "x");
        var folder = Directory.CreateDirectory(Path.Combine(_folder, "Neue Bilder")).FullName;

        var list = $"# a comment\r\n{new Uri(file).AbsoluteUri}\r\n{new Uri(folder).AbsoluteUri}/\r\nhttps://example.org/a.pdf\r\n{new Uri(Path.Combine(_folder, "gone.pdf")).AbsoluteUri}\r\nno address\r\n";
        Assert.Equal([file, folder], MatFileDrop.Paths(list).Select(Path.GetFullPath));
        Assert.Empty(MatFileDrop.Paths(string.Empty));
    }
}
