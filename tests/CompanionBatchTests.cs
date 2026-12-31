using System;
using System.Runtime.InteropServices;
using System.Windows;
using BowCursor;

static partial class Checks
{
    [StructLayout(LayoutKind.Sequential)]
    struct BatchBounds { public int Left, Top, Right, Bottom; }

    [DllImport("user32.dll", CharSet = CharSet.Unicode, ExactSpelling = true)]
    static extern IntPtr CreateWindowExW(uint extended, string className, string title, uint style,
        int x, int y, int width, int height, IntPtr parent, IntPtr menu, IntPtr instance, IntPtr data);
    [DllImport("user32.dll")] static extern bool GetWindowRect(IntPtr window, out BatchBounds bounds);
    [DllImport("user32.dll")] static extern bool IsWindowVisible(IntPtr window);
    [DllImport("user32.dll")] static extern bool IsWindow(IntPtr window);
    [DllImport("user32.dll")] static extern bool DestroyWindow(IntPtr window);

    static void CompanionBatchTests()
    {
        const uint popup = 0x80000000, noActivate = 0x08000000, toolWindow = 0x80;
        var handles = new IntPtr[5];
        var initial = new Rect[handles.Length];
        void Verify(Rect[] expected)
        {
            for (int i = 0; i < handles.Length; i++)
            {
                Check(!IsWindowVisible(handles[i]), "Batch window must stay hidden");
                Check(GetWindowRect(handles[i], out var b), "Read batch window bounds");
                Check(new Rect(b.Left, b.Top, b.Right - b.Left, b.Bottom - b.Top) == expected[i],
                    $"Unexpected bounds for batch window {i}");
            }
        }

        try
        {
            // System STATIC controls with WS_POPUP only, deliberately no WS_VISIBLE.
            var origin = TestDisplay().WorkingArea;
            for (int i = 0; i < handles.Length; i++)
            {
                int x = origin.Left + 32 + 16 * i, y = origin.Top + 48 + 16 * i, width = 64 + 8 * i, height = 48 + 8 * i;
                initial[i] = new Rect(x, y, width, height);
                handles[i] = CreateWindowExW(noActivate | toolWindow, "STATIC", "", popup,
                    x, y, width, height, IntPtr.Zero, IntPtr.Zero, IntPtr.Zero, IntPtr.Zero);
                Check(handles[i] != IntPtr.Zero, "Create hidden batch window");
            }
            Verify(initial);
            var moved = (Rect[])initial.Clone();
            for (int i = 0; i < moved.Length; i++) moved[i].Offset(80, 32);
            Check(Companion.PositionBatch(handles, moved, initial), "Move all five windows together");
            Verify(moved);

            var resized = (Rect[])moved.Clone();
            for (int i = 0; i < resized.Length; i++)
            {
                resized[i].Width += 24;
                resized[i].Height += 8;
            }
            Check(Companion.PositionBatch(handles, resized, moved), "Resize all five windows together");
            Verify(resized);
        }
        finally
        {
            bool closed = true;
            foreach (var handle in handles)
                if (handle != IntPtr.Zero) closed &= DestroyWindow(handle) && !IsWindow(handle);
            Check(closed, "Destroy every hidden batch window");
        }
        Console.WriteLine("OK    Companion: synchronous move and resize of five hidden windows.");
    }
}
