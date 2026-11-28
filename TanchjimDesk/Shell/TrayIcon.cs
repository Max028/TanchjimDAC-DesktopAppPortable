using System.Runtime.InteropServices;
using System.Windows.Interop;

namespace TanchjimDesk.Shell;

/// <summary>
/// Notification-area icon on top of Shell_NotifyIcon, using the window's own HWND for callbacks
/// (no WinForms dependency). Re-adds itself when Explorer restarts.
/// </summary>
sealed class TrayIcon : IDisposable
{
    const int CallbackMessage = 0x8000 + 1; // WM_APP + 1
    const int NIM_ADD = 0, NIM_MODIFY = 1, NIM_DELETE = 2, NIM_SETVERSION = 4;
    const int NIF_MESSAGE = 1, NIF_ICON = 2, NIF_TIP = 4, NIF_SHOWTIP = 0x80;
    const int WM_LBUTTONUP = 0x0202, WM_CONTEXTMENU = 0x007B, NIN_SELECT = 0x0400, NIN_KEYSELECT = 0x0401;

    static readonly int TaskbarCreated = RegisterWindowMessage("TaskbarCreated");

    readonly HwndSource _source;
    readonly IntPtr _icon;
    string _tip;
    bool _added;

    public event Action? Activated;
    public event Action? MenuRequested;

    public TrayIcon(IntPtr hwnd, string tip)
    {
        _source = HwndSource.FromHwnd(hwnd);
        _source.AddHook(Hook);
        // The SDK embeds <ApplicationIcon> as Win32 resource 32512 (IDI_APPLICATION) in the exe.
        _icon = LoadImage(GetModuleHandle(null), (IntPtr)32512, 1, GetSystemMetrics(49), GetSystemMetrics(50), 0);
        _tip = tip;
        Add();
    }

    public string Tooltip
    {
        set
        {
            if (value == _tip) return;
            _tip = value;
            if (_added) { var data = Data(NIF_TIP | NIF_SHOWTIP); Shell_NotifyIcon(NIM_MODIFY, ref data); }
        }
    }

    void Add()
    {
        var data = Data(NIF_MESSAGE | NIF_ICON | NIF_TIP | NIF_SHOWTIP);
        _added = Shell_NotifyIcon(NIM_ADD, ref data);
        data.uVersion = 4; // NOTIFYICON_VERSION_4: event in LOWORD(lParam), WM_CONTEXTMENU for menus
        if (_added) Shell_NotifyIcon(NIM_SETVERSION, ref data);
    }

    NOTIFYICONDATA Data(int flags) => new()
    {
        cbSize = Marshal.SizeOf<NOTIFYICONDATA>(),
        hWnd = _source.Handle,
        uID = 1,
        uFlags = flags,
        uCallbackMessage = CallbackMessage,
        hIcon = _icon,
        szTip = _tip.Length > 127 ? _tip[..127] : _tip
    };

    IntPtr Hook(IntPtr hwnd, int msg, IntPtr wParam, IntPtr lParam, ref bool handled)
    {
        if (msg == TaskbarCreated) Add();
        else if (msg == CallbackMessage)
        {
            switch ((int)(lParam.ToInt64() & 0xFFFF))
            {
                case WM_LBUTTONUP or NIN_SELECT or NIN_KEYSELECT: Activated?.Invoke(); break;
                case WM_CONTEXTMENU: MenuRequested?.Invoke(); break;
            }
            handled = true;
        }
        return IntPtr.Zero;
    }

    public void Dispose()
    {
        _source.RemoveHook(Hook);
        if (_added) { var data = Data(0); Shell_NotifyIcon(NIM_DELETE, ref data); _added = false; }
        if (_icon != IntPtr.Zero) DestroyIcon(_icon);
    }

    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
    struct NOTIFYICONDATA
    {
        public int cbSize;
        public IntPtr hWnd;
        public int uID;
        public int uFlags;
        public int uCallbackMessage;
        public IntPtr hIcon;
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 128)] public string szTip;
        public int dwState, dwStateMask;
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 256)] public string szInfo;
        public int uVersion;
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 64)] public string szInfoTitle;
        public int dwInfoFlags;
        public Guid guidItem;
        public IntPtr hBalloonIcon;
    }

    [DllImport("shell32.dll", CharSet = CharSet.Unicode)] static extern bool Shell_NotifyIcon(int message, ref NOTIFYICONDATA data);
    [DllImport("user32.dll", CharSet = CharSet.Unicode)] static extern int RegisterWindowMessage(string name);
    [DllImport("user32.dll", CharSet = CharSet.Unicode)] static extern IntPtr LoadImage(IntPtr instance, IntPtr name, int type, int cx, int cy, int flags);
    [DllImport("user32.dll")] static extern int GetSystemMetrics(int index);
    [DllImport("user32.dll")] static extern bool DestroyIcon(IntPtr icon);
    [DllImport("kernel32.dll", CharSet = CharSet.Unicode)] static extern IntPtr GetModuleHandle(string? name);
}
