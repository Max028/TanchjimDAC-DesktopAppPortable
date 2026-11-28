using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Media.Imaging;
using System.Windows.Threading;
using TanchjimDesk.Dac;
using TanchjimDesk.Shell;

namespace TanchjimDesk;

public partial class MainWindow : Window
{
    readonly DacController _dac = new((IDacTransport?)SimulatedDac.FromCommandLine() ?? new HidDacTransport());
    readonly SliderCommit _volume, _balance, _limit;
    readonly System.Windows.Media.Effects.BlurEffect _keyVisualBlur = new() { Radius = 0 };
    DacModel? _shownModel;
    bool _updating, _renderQueued, _deviceStarted, _exiting;
    TrayIcon? _tray;
    VolumeHotkeys? _hotkeys;

    public MainWindow()
    {
        Language = System.Windows.Markup.XmlLanguage.GetLanguage(L.Ietf);
        InitializeComponent();
        LangCode.Text = L.Code.ToUpperInvariant();
        _volume = new SliderCommit(VolumeSlider, () => _updating, v => _dac.SetVolume(v));
        _balance = new SliderCommit(BalanceSlider, () => _updating, v => _dac.SetBalance(v));
        _limit = new SliderCommit(LimitSlider, () => _updating, v => _dac.SetMaxVolumeLimit(v));

        VolumeSlider.ValueChanged += (_, _) =>
        {
            if (_updating) return;
            double max = _dac.State.MaxVolumeIndex;
            if (VolumeSlider.Value > max) VolumeSlider.Value = max;
            ShowVolume(DacVolume.Registers[(int)VolumeSlider.Value], (int)VolumeSlider.Value);
        };
        BalanceSlider.ValueChanged += (_, _) => BalanceText.Text = Format.Balance((int)BalanceSlider.Value);
        LimitSlider.ValueChanged += (_, _) => LimitText.Text = LimitLabel((int)LimitSlider.Value);

        _dac.Changed += QueueRender;
        SourceInitialized += (_, _) => { UseRoundedCorners(); SetUpShell(); };
        StateChanged += (_, _) => UpdateChromeState();
        Activated += (_, _) => TitleContent.Opacity = 1;
        Deactivated += (_, _) => TitleContent.Opacity = 0.5;
        Loaded += (_, _) => { Render(); Reveal(); StartAmbientMotion(); StartDevice(); };
        Closing += (_, e) =>
        {
            if (_exiting || !_dac.CloseToTray) return;
            e.Cancel = true;
            Hide();
        };
        Closed += (_, _) =>
        {
            _hotkeys?.Dispose();
            _tray?.Dispose();
            _dac.Dispose();
        };
    }

    /// <summary>Runs with only the notification-area icon until the user opens the window.</summary>
    public void StartInTray()
    {
        new WindowInteropHelper(this).EnsureHandle(); // raises SourceInitialized: icon and hotkeys
        StartDevice();
    }

    void StartDevice()
    {
        if (_deviceStarted) return;
        _deviceStarted = true;
        _dac.Start();
    }

    void QueueRender()
    {
        if (_renderQueued) return;
        _renderQueued = true;
        Dispatcher.BeginInvoke(DispatcherPriority.Background, () => { _renderQueued = false; Render(); });
    }

    void Render()
    {
        var s = _dac.State;
        var model = s.Model;
        bool ready = s.HasDeviceState;
        _updating = true;
        try
        {
            StatusDot.Fill = Brush(ready ? "Ok" : s.Connected ? "Blue" : "Faint");
            StatusText.Text = ready ? L.Connected : s.Status;
            FirmwareText.Text = s.Firmware >= 0 ? L.F(L.Firmware, s.Firmware) : "";
            ShowModel(model);

            Controls.IsEnabled = ready;
            Controls.Opacity = ready ? 1 : 0.55;

            // Rows the official app shows for this model.
            SampleRateRow.Visibility = model is { HasSampleRate: false } ? Visibility.Collapsed : Visibility.Visible;
            DacModeRow.Visibility = model is { HasOutputMode: false } ? Visibility.Collapsed : Visibility.Visible;
            LightingRow.Visibility = model is { HasLed: true } ? Visibility.Visible : Visibility.Collapsed;
            SampleRateValue.Text = ready && s.SampleRate.Length > 0 ? s.SampleRate : "—";
            GainValue.Text = ready ? (s.HighGain ? L.GainHigh : L.GainLow) : "—";
            FilterValue.Text = ready ? L.Filters[s.Filter] : "—";
            DacModeValue.Text = ready ? (s.ClassH ? "Class H" : "Class AB") : "—";
            LightingValue.Text = ready ? (s.LedOn ? L.LightOn : L.LightOff) : "—";

            if (!_volume.IsBusy)
            {
                VolumeSlider.Value = s.VolumeIndex;
                ShowVolume(s.RawVolume, s.VolumeIndex);
            }
            if (!_balance.IsBusy) BalanceSlider.Value = s.Balance;
            BalanceText.Text = Format.Balance((int)BalanceSlider.Value);
            if (!_limit.IsBusy) LimitSlider.Value = s.MaxVolumeIndex;
            LimitText.Text = LimitLabel((int)LimitSlider.Value);

            bool dre = !ready || s.DreAvailable;
            DreSwitch.IsEnabled = dre;
            DreSwitch.IsChecked = ready && dre && s.DreOn;
            DreNote.Visibility = dre ? Visibility.Collapsed : Visibility.Visible;
            if (!dre) DreNote.Text = L.F(L.DreNeedsFirmware, model!.DreMinFirmware, s.Firmware);

            ErrorBanner.Visibility = s.Error is null ? Visibility.Collapsed : Visibility.Visible;
            ErrorText.Text = s.Error ?? "";

            if (_tray != null) _tray.Tooltip = TrayTooltip(s);
        }
        finally { _updating = false; }
    }

    static string TrayTooltip(DacState s)
    {
        if (!s.HasDeviceState) return "Tanchjim Desk\n" + (s.Status.Length > 0 ? s.Status : L.ConnectDac);
        var db = Format.Db(s.RawVolume);
        return $"Tanchjim Desk\n{s.Model!.Title} · {(s.RawVolume == 0xFF ? db : db + " dB")}";
    }

    void ShowVolume(int raw, int index)
    {
        DbText.Text = Format.Db(raw);
        DbUnit.Text = raw == 0xFF ? "" : " dB";
        int max = _dac.State.MaxVolumeIndex;
        StepText.Text = max < 60 ? $"{index}/60 · max {max}" : $"{index}/60";
    }

    static string LimitLabel(int index) => $"{index}/60 · {Format.Db(DacVolume.Registers[index])} dB";

    Brush Brush(string key) => (Brush)FindResource(key);

    // ---- key visual + motion ----------------------------------------------------------------------

    void ShowModel(DacModel? model)
    {
        if (model == _shownModel) return;
        _shownModel = model;
        if (model != null)
        {
            var image = new BitmapImage();
            image.BeginInit();
            image.UriSource = new Uri($"pack://application:,,,/Assets/{model.Cover}");
            image.DecodePixelWidth = 720;
            image.CacheOption = BitmapCacheOption.OnLoad;
            image.EndInit();
            KeyVisualBrush.ImageSource = image;
            ModelTitle.Text = model.Title;
            var note = _dac.State.IsSimulation ? L.Simulation : model.Verified ? "" : L.Unverified;
            ModelNote.Text = note;
            ModelNote.Visibility = note.Length > 0 ? Visibility.Visible : Visibility.Collapsed;
            Resources["SwitchOnImage"] = new BitmapImage(new Uri($"pack://application:,,,/Assets/ui/{model.SwitchOn}"));
            Rings.Visibility = Visibility.Hidden;
            KeyVisualIntro();
        }
        else
        {
            KeyVisualBrush.ImageSource = null;
            ModelTitle.Text = "TANCHJIM";
            ModelNote.Visibility = Visibility.Collapsed;
            Rings.Visibility = Visibility.Visible;
        }
    }

    /// <summary>The product shot settles into focus: blurred, slightly zoomed and dim at first.</summary>
    void KeyVisualIntro()
    {
        if (!SystemParameters.ClientAreaAnimation) return;
        var ease = new CubicEase { EasingMode = EasingMode.EaseOut };
        var duration = TimeSpan.FromSeconds(1.1);
        KeyVisual.BeginAnimation(OpacityProperty, new DoubleAnimation(0.4, 1, duration) { EasingFunction = ease });
        // The blur shader costs a full re-render per frame even at radius 0, so it only exists during the intro.
        KeyVisual.Effect = _keyVisualBlur;
        var unblur = new DoubleAnimation(12, 0, duration) { EasingFunction = ease };
        unblur.Completed += (_, _) => KeyVisual.Effect = null;
        _keyVisualBlur.BeginAnimation(System.Windows.Media.Effects.BlurEffect.RadiusProperty, unblur);
        KeyVisualScale.BeginAnimation(ScaleTransform.ScaleXProperty, new DoubleAnimation(1.06, 1, duration) { EasingFunction = ease });
        KeyVisualScale.BeginAnimation(ScaleTransform.ScaleYProperty, new DoubleAnimation(1.06, 1, duration) { EasingFunction = ease });
    }

    /// <summary>A slow breathing zoom keeps the product shot alive without drawing attention.</summary>
    void StartAmbientMotion()
    {
        if (!SystemParameters.ClientAreaAnimation) return;
        var breathe = new DoubleAnimation(1, 1.035, TimeSpan.FromSeconds(9))
        {
            AutoReverse = true, RepeatBehavior = RepeatBehavior.Forever,
            EasingFunction = new SineEase { EasingMode = EasingMode.EaseInOut }
        };
        Timeline.SetDesiredFrameRate(breathe, 20);
        KeyVisualBreath.BeginAnimation(ScaleTransform.ScaleXProperty, breathe);
        KeyVisualBreath.BeginAnimation(ScaleTransform.ScaleYProperty, breathe);
    }

    /// <summary>Cards rise and fade in with a short stagger.</summary>
    void Reveal()
    {
        if (!SystemParameters.ClientAreaAnimation) return;
        var card = (Style)FindResource("Card");
        int index = 0;
        foreach (var border in Descendants(this).OfType<FrameworkElement>().Where(b => b.Style == card))
        {
            var begin = TimeSpan.FromSeconds(0.05 * index++);
            var ease = new CubicEase { EasingMode = EasingMode.EaseOut };
            var lift = new TranslateTransform(0, 16);
            border.RenderTransform = lift;
            border.Opacity = 0;
            border.BeginAnimation(OpacityProperty, new DoubleAnimation(0, 1, TimeSpan.FromSeconds(0.6)) { BeginTime = begin, EasingFunction = ease });
            lift.BeginAnimation(TranslateTransform.YProperty, new DoubleAnimation(16, 0, TimeSpan.FromSeconds(0.6)) { BeginTime = begin, EasingFunction = ease });
        }
    }

    static IEnumerable<DependencyObject> Descendants(DependencyObject root)
    {
        foreach (var child in LogicalTreeHelper.GetChildren(root).OfType<DependencyObject>())
        {
            yield return child;
            foreach (var d in Descendants(child)) yield return d;
        }
    }

    // ---- control events ---------------------------------------------------------------------------

    void GainRow_Click(object sender, RoutedEventArgs e)
    {
        bool high = _dac.State.HighGain;
        ShowOptions(GainRow, (L.GainLow, !high, () => _dac.SetGain(false)), (L.GainHigh, high, () => _dac.SetGain(true)));
    }

    void FilterRow_Click(object sender, RoutedEventArgs e)
    {
        int current = _dac.State.Filter;
        ShowOptions(FilterRow, L.Filters.Select((name, i) => (name, i == current, (Action)(() => _dac.SetFilter(i)))).ToArray());
    }

    void DacModeRow_Click(object sender, RoutedEventArgs e)
    {
        bool classH = _dac.State.ClassH;
        ShowOptions(DacModeRow, ("Class AB", !classH, () => _dac.SetOutputMode(false)), ("Class H", classH, () => _dac.SetOutputMode(true)));
    }

    void LightingRow_Click(object sender, RoutedEventArgs e)
    {
        bool on = _dac.State.LedOn;
        ShowOptions(LightingRow, (L.LightOn, on, () => _dac.SetLed(true)), (L.LightOff, !on, () => _dac.SetLed(false)));
    }

    /// <summary>The option list of a settings row (the app's dialog_decoding_parameter), opened under the row.</summary>
    static void ShowOptions(FrameworkElement row, params (string Name, bool Selected, Action Choose)[] options)
    {
        const double width = 360, shadowMargin = 8; // the menu template keeps 8 px around the sheet for its shadow
        var menu = new ContextMenu
        {
            PlacementTarget = row, Placement = System.Windows.Controls.Primitives.PlacementMode.Bottom,
            Width = width, HorizontalOffset = row.ActualWidth - width + shadowMargin, VerticalOffset = -shadowMargin
        };
        foreach (var (name, selected, choose) in options)
            menu.Items.Add(MenuEntry(name, selected, () => { if (!selected) choose(); }));
        menu.IsOpen = true;
    }

    void DreSwitch_Click(object sender, RoutedEventArgs e) => _dac.SetDre(DreSwitch.IsChecked == true);

    void BalanceLeft_Click(object sender, RoutedEventArgs e) => BalanceSlider.Value = Math.Max(BalanceSlider.Minimum, BalanceSlider.Value - 1);
    void BalanceRight_Click(object sender, RoutedEventArgs e) => BalanceSlider.Value = Math.Min(BalanceSlider.Maximum, BalanceSlider.Value + 1);

    void VolumeUp_Click(object sender, RoutedEventArgs e) => _dac.NudgeVolume(+1);
    void VolumeDown_Click(object sender, RoutedEventArgs e) => _dac.NudgeVolume(-1);
    void DismissError_Click(object sender, RoutedEventArgs e) => _dac.ClearError();

    // ---- notification area, hotkeys, settings menu ------------------------------------------------

    void SetUpShell()
    {
        var hwnd = new WindowInteropHelper(this).Handle;
        _tray = new TrayIcon(hwnd, "Tanchjim Desk");
        _tray.Activated += ShowFromTray;
        _tray.MenuRequested += ShowTrayMenu;
        if (_dac.VolumeHotkeys) _hotkeys = VolumeHotkeys.TryRegister(hwnd, OnHotkey);
        WindowsStartup.RefreshPath();
    }

    void OnHotkey(int direction) => _dac.NudgeVolume(direction * 2); // 1 dB per press

    void ShowFromTray()
    {
        Show();
        if (WindowState == WindowState.Minimized) SystemCommands.RestoreWindow(this);
        Activate();
    }

    void ExitApp()
    {
        _exiting = true;
        Close();
    }

    void ShowTrayMenu()
    {
        var menu = new ContextMenu { Placement = System.Windows.Controls.Primitives.PlacementMode.MousePoint };
        menu.Items.Add(MenuEntry(L.TrayOpen, false, ShowFromTray, checkable: false));
        menu.Items.Add(new Separator());
        menu.Items.Add(MenuEntry(L.TrayExit, false, ExitApp, checkable: false));
        // The menu only closes on an outside click when this app owns the foreground.
        SetForegroundWindow(new WindowInteropHelper(this).Handle);
        menu.IsOpen = true;
    }

    void Settings_Click(object sender, RoutedEventArgs e)
    {
        var menu = new ContextMenu { PlacementTarget = SettingsButton, Placement = System.Windows.Controls.Primitives.PlacementMode.Bottom };
        menu.Items.Add(MenuEntry(L.CloseToTray, _dac.CloseToTray,
            () => _dac.ChangeSettings(s => s.CloseToTray = !s.CloseToTray)));
        menu.Items.Add(MenuEntry(L.StartWithWindows, WindowsStartup.IsEnabled, ToggleStartup));
        menu.Items.Add(MenuEntry(L.VolumeHotkeys, _hotkeys != null, ToggleHotkeys));
        menu.IsOpen = true;
    }

    void ToggleStartup()
    {
        try { WindowsStartup.SetEnabled(!WindowsStartup.IsEnabled); }
        catch (Exception e) { _dac.ReportError(L.F(L.ErrSaveSettings, e.Message)); }
    }

    void ToggleHotkeys()
    {
        if (_hotkeys != null)
        {
            _hotkeys.Dispose();
            _hotkeys = null;
        }
        else
        {
            _hotkeys = VolumeHotkeys.TryRegister(new WindowInteropHelper(this).Handle, OnHotkey);
            if (_hotkeys == null) { _dac.ReportError(L.ErrHotkeysTaken); return; }
        }
        _dac.ChangeSettings(s => s.VolumeHotkeys = _hotkeys != null);
    }

    static MenuItem MenuEntry(object header, bool isChecked, Action onClick, bool checkable = true)
    {
        // IsCheckable only selects the choice circle in the template; the click handler owns the state.
        var item = new MenuItem { Header = header, IsChecked = isChecked, IsCheckable = checkable, StaysOpenOnClick = false };
        item.Checked += (_, _) => item.IsChecked = isChecked;
        item.Unchecked += (_, _) => item.IsChecked = isChecked;
        item.Click += (_, _) => onClick();
        return item;
    }

    // Language names are shown in their own language, so they stay readable whatever is selected.
    static readonly (string Code, string Name)[] LanguageNames =
        [("en", "English"), ("fr", "Français"), ("de", "Deutsch"), ("it", "Italiano"),
         ("pt", "Português (Brasil)"), ("es", "Español"), ("zh", "简体中文"), ("ja", "日本語")];

    void Language_Click(object sender, RoutedEventArgs e)
    {
        var menu = new ContextMenu { PlacementTarget = LangButton, Placement = System.Windows.Controls.Primitives.PlacementMode.Bottom };
        void Add(string code, object header) => menu.Items.Add(MenuEntry(header, _dac.Language == code, () => ChangeLanguage(code)));
        Add("", L.SystemLanguage);
        menu.Items.Add(new Separator());
        foreach (var (code, name) in LanguageNames)
            Add(code, new TextBlock { Text = name, Language = System.Windows.Markup.XmlLanguage.GetLanguage(code) });
        menu.IsOpen = true;
    }

    /// <summary>Strings are resolved once at startup, so a new language takes effect by restarting the app.</summary>
    void ChangeLanguage(string code)
    {
        if (code == _dac.Language || !_dac.SetLanguage(code)) return;
        var start = new System.Diagnostics.ProcessStartInfo(Environment.ProcessPath!) { UseShellExecute = false };
        // Drop a forced --lang so the new choice wins.
        foreach (var arg in Environment.GetCommandLineArgs().Skip(1))
            if (!arg.StartsWith("--lang=", StringComparison.OrdinalIgnoreCase)) start.ArgumentList.Add(arg);
        System.Diagnostics.Process.Start(start);
        Application.Current.Shutdown();
    }

    // ---- integrated title bar ---------------------------------------------------------------------

    void UseRoundedCorners()
    {
        var hwnd = new WindowInteropHelper(this).Handle;
        int round = 2; // DWMWA_WINDOW_CORNER_PREFERENCE = DWMWCP_ROUND
        DwmSetWindowAttribute(hwnd, 33, ref round, sizeof(int));
    }

    void Minimize_Click(object sender, RoutedEventArgs e) => SystemCommands.MinimizeWindow(this);
    void Close_Click(object sender, RoutedEventArgs e) => SystemCommands.CloseWindow(this);

    void Maximize_Click(object sender, RoutedEventArgs e)
    {
        if (WindowState == WindowState.Maximized) SystemCommands.RestoreWindow(this);
        else SystemCommands.MaximizeWindow(this);
    }

    void UpdateChromeState()
    {
        bool maximized = WindowState == WindowState.Maximized;
        // A maximized custom-chrome window overhangs the screen by its resize frame; pad it back in.
        double frame = SystemParameters.WindowNonClientFrameThickness.Left;
        Root.Margin = maximized ? new Thickness(frame) : new Thickness(0);
        MaxButton.Content = maximized ? "" : "";
        MaxButton.ToolTip = maximized ? L.Restore : L.Maximize;
        System.Windows.Automation.AutomationProperties.SetName(MaxButton, (string)MaxButton.ToolTip);
    }

    [DllImport("user32.dll")]
    static extern bool SetForegroundWindow(IntPtr hwnd);

    [DllImport("dwmapi.dll")]
    static extern int DwmSetWindowAttribute(IntPtr hwnd, int attribute, ref int value, int size);
}

/// <summary>
/// Sends a slider's value once the user settles (debounced, and never mid-drag), and reports when the
/// slider must not be overwritten by device polling.
/// </summary>
sealed class SliderCommit
{
    readonly Slider _slider;
    readonly Action<int> _commit;
    readonly DispatcherTimer _timer = new() { Interval = TimeSpan.FromMilliseconds(150) };
    DateTime _holdUntil;
    bool _armed;

    public SliderCommit(Slider slider, Func<bool> isProgrammatic, Action<int> commit)
    {
        _slider = slider;
        _commit = commit;
        _timer.Tick += (_, _) =>
        {
            if (_slider.IsMouseCaptureWithin) return; // still dragging
            _timer.Stop();
            _armed = false;
            _holdUntil = DateTime.UtcNow.AddMilliseconds(700); // let the device read-back catch up
            _commit((int)Math.Round(_slider.Value));
        };
        slider.ValueChanged += (_, _) =>
        {
            if (isProgrammatic()) return;
            _armed = true;
            _timer.Stop();
            _timer.Start();
        };
        slider.PreviewMouseWheel += (_, e) =>
        {
            _slider.Value += Math.Sign(e.Delta) * _slider.SmallChange;
            e.Handled = true;
        };
    }

    public bool IsBusy => _armed || _slider.IsMouseCaptureWithin || DateTime.UtcNow < _holdUntil;
}
