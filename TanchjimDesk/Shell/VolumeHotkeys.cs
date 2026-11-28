using System.Runtime.InteropServices;
using System.Windows.Interop;

namespace TanchjimDesk.Shell;

/// <summary>System-wide Ctrl+Alt+Up / Ctrl+Alt+Down, delivered to the window as WM_HOTKEY.</summary>
sealed class VolumeHotkeys : IDisposable
{
    const int WM_HOTKEY = 0x0312, MOD_ALT = 1, MOD_CONTROL = 2, MOD_NOREPEAT = 0x4000;
    const int VK_UP = 0x26, VK_DOWN = 0x28, IdUp = 0x4C01, IdDown = 0x4C02;

    readonly HwndSource _source;
    readonly Action<int> _onStep;

    VolumeHotkeys(HwndSource source, Action<int> onStep)
    {
        _source = source;
        _onStep = onStep;
        _source.AddHook(Hook);
    }

    /// <summary>Registers both keys, or returns null when another app already owns either of them.</summary>
    public static VolumeHotkeys? TryRegister(IntPtr hwnd, Action<int> onStep)
    {
        const int mods = MOD_CONTROL | MOD_ALT | MOD_NOREPEAT;
        if (!RegisterHotKey(hwnd, IdUp, mods, VK_UP)) return null;
        if (!RegisterHotKey(hwnd, IdDown, mods, VK_DOWN)) { UnregisterHotKey(hwnd, IdUp); return null; }
        return new VolumeHotkeys(HwndSource.FromHwnd(hwnd), onStep);
    }

    IntPtr Hook(IntPtr hwnd, int msg, IntPtr wParam, IntPtr lParam, ref bool handled)
    {
        if (msg != WM_HOTKEY) return IntPtr.Zero;
        int id = wParam.ToInt32();
        if (id == IdUp) { _onStep(+1); handled = true; }
        else if (id == IdDown) { _onStep(-1); handled = true; }
        return IntPtr.Zero;
    }

    public void Dispose()
    {
        _source.RemoveHook(Hook);
        UnregisterHotKey(_source.Handle, IdUp);
        UnregisterHotKey(_source.Handle, IdDown);
    }

    [DllImport("user32.dll")] static extern bool RegisterHotKey(IntPtr hwnd, int id, int modifiers, int key);
    [DllImport("user32.dll")] static extern bool UnregisterHotKey(IntPtr hwnd, int id);
}
