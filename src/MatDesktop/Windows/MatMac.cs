using System.Reflection;
using System.Runtime.InteropServices;
using Avalonia.Controls;

namespace MatDesktop;

/// <summary>The few calls into AppKit that Avalonia does not offer: the application (hide, hide others, show all) and the traffic lights of a window. Every one does nothing elsewhere than on macOS.</summary>
internal static class MacApp
{
    private const string ObjC = "/usr/lib/libobjc.A.dylib";

    /// <summary>Sends <paramref name="selector"/> (with a nil sender) to the shared NSApplication: <c>hide:</c>, <c>hideOtherApplications:</c>, <c>unhideAllApplications:</c>.</summary>
    public static void Send(string selector)
    {
        if (!OperatingSystem.IsMacOS())
        {
            return;
        }

        var app = SendPtr(objc_getClass("NSApplication"), sel_registerName("sharedApplication"));
        if (app != IntPtr.Zero)
        {
            SendPtrPtr(app, sel_registerName(selector), IntPtr.Zero);
        }
    }

    /// <summary>
    /// Puts the traffic lights of <paramref name="window"/> in the middle of a title bar <paramref name="barHeight"/> high, <paramref name="left"/> from the left edge: the container of the
    /// system's title bar is made as high as the bar and the three buttons are centred in it (what Electron does for its <c>trafficLightPosition</c>). The rest of the container lets the
    /// clicks through to the window's content. AppKit lays the title bar out again when the window changes, so the window calls it again then (<see cref="MatWindow.UseOwnTitleBar"/>).
    /// </summary>
    public static bool PlaceTrafficLights(Window window, double barHeight, double left)
    {
        if (!OperatingSystem.IsMacOS() || window.WindowState == WindowState.FullScreen)
        {
            return false;
        }

        var handle = window.TryGetPlatformHandle();
        if (handle?.GetType().GetProperty("NSWindow", BindingFlags.Public | BindingFlags.Instance)?.GetValue(handle) is not IntPtr nsWindow || nsWindow == IntPtr.Zero)
        {
            return false;
        }

        var buttonSel = sel_registerName("standardWindowButton:");
        var close = SendPtrLong(nsWindow, buttonSel, 0);
        if (close == IntPtr.Zero)
        {
            return false;
        }

        var frameSel = sel_registerName("frame");
        var titleBar = SendPtr(close, sel_registerName("superview"));
        var container = titleBar == IntPtr.Zero ? IntPtr.Zero : SendPtr(titleBar, sel_registerName("superview"));
        if (container == IntPtr.Zero)
        {
            return false;
        }

        var windowFrame = SendRect(nsWindow, frameSel);
        var containerFrame = SendRect(container, frameSel);
        var wanted = containerFrame with { H = barHeight, Y = windowFrame.H - barHeight };
        if (wanted != containerFrame)
        {
            SendSetRect(container, sel_registerName("setFrame:"), wanted);
        }

        var originSel = sel_registerName("setFrameOrigin:");
        var x = left;
        for (long kind = 0; kind < 3; kind++)
        {
            var button = SendPtrLong(nsWindow, buttonSel, kind);
            if (button == IntPtr.Zero)
            {
                continue;
            }

            var frame = SendRect(button, frameSel);
            var y = Math.Round((barHeight - frame.H) / 2);
            if (frame.X != x || frame.Y != y)
            {
                SendSetPoint(button, originSel, x, y);
            }

            x += frame.W + 6;
        }

        return true;
    }

    [StructLayout(LayoutKind.Sequential)]
    private readonly record struct CGRect(double X, double Y, double W, double H);

    [DllImport(ObjC)]
    private static extern IntPtr objc_getClass(string name);

    [DllImport(ObjC)]
    private static extern IntPtr sel_registerName(string name);

    [DllImport(ObjC, EntryPoint = "objc_msgSend")]
    private static extern IntPtr SendPtr(IntPtr receiver, IntPtr selector);

    [DllImport(ObjC, EntryPoint = "objc_msgSend")]
    private static extern IntPtr SendPtrPtr(IntPtr receiver, IntPtr selector, IntPtr argument);

    [DllImport(ObjC, EntryPoint = "objc_msgSend")]
    private static extern IntPtr SendPtrLong(IntPtr receiver, IntPtr selector, long argument);

    // a CGRect (32 bytes) comes back in registers on arm64 (objc_msgSend) and through memory on x64 (objc_msgSend_stret)
    [DllImport(ObjC, EntryPoint = "objc_msgSend")]
    private static extern CGRect SendRectArm(IntPtr receiver, IntPtr selector);

    [DllImport(ObjC, EntryPoint = "objc_msgSend_stret")]
    private static extern void SendRectX64(out CGRect result, IntPtr receiver, IntPtr selector);

    [DllImport(ObjC, EntryPoint = "objc_msgSend")]
    private static extern void SendSetRect(IntPtr receiver, IntPtr selector, CGRect rect);

    [DllImport(ObjC, EntryPoint = "objc_msgSend")]
    private static extern void SendSetPoint(IntPtr receiver, IntPtr selector, double x, double y);

    private static CGRect SendRect(IntPtr receiver, IntPtr selector)
    {
        if (RuntimeInformation.ProcessArchitecture == Architecture.Arm64)
        {
            return SendRectArm(receiver, selector);
        }

        SendRectX64(out var rect, receiver, selector);
        return rect;
    }
}
