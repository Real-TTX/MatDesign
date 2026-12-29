using Avalonia;
using Avalonia.Controls;

namespace MatDesktop.Tests;

/// <summary>On Linux a window with its own title bar has no frame of the window manager: its edges are found here (<see cref="MatWindow.UseOwnTitleBar"/>).</summary>
public sealed class LinuxFrameTests
{
    [Theory]
    [InlineData(0, 0, WindowEdge.NorthWest)]
    [InlineData(400, 2, WindowEdge.North)]
    [InlineData(797, 5, WindowEdge.NorthEast)]
    [InlineData(3, 300, WindowEdge.West)]
    [InlineData(799, 300, WindowEdge.East)]
    [InlineData(1, 599, WindowEdge.SouthWest)]
    [InlineData(400, 594, WindowEdge.South)]
    [InlineData(799, 599, WindowEdge.SouthEast)]
    public void An_edge_or_a_corner_is_where_the_hand_expects_it(double x, double y, WindowEdge expected) =>
        Assert.Equal(expected, MatWindow.EdgeAt(new Point(x, y), new Size(800, 600)));

    [Theory]
    [InlineData(6, 6)]
    [InlineData(793, 593)]
    [InlineData(400, 300)]
    public void Everything_else_belongs_to_the_content(double x, double y) => Assert.Null(MatWindow.EdgeAt(new Point(x, y), new Size(800, 600)));
}
