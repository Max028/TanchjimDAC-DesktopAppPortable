using System.IO;

namespace TanchjimDesk.Dac;

public sealed record DacState
{
    public DacModel? Model { get; init; }
    public bool IsSimulation { get; init; }
    public bool HasDeviceState { get; init; }
    public int Firmware { get; init; } = -1;
    public string SampleRate { get; init; } = "";
    public int VolumeIndex { get; init; }
    public int RawVolume { get; init; } = 0xFF;
    /// <summary>0.5 dB steps; negative leans left.</summary>
    public int Balance { get; init; }
    public bool HighGain { get; init; }
    public int Filter { get; init; }
    public bool ClassH { get; init; }
    public bool DreOn { get; init; }
    public bool LedOn { get; init; }
    public int MaxVolumeIndex { get; init; } = 60;
    public string Status { get; init; } = L.Searching;
    public string? Error { get; init; }

    public bool Connected => Model != null;
    public bool DreAvailable => Model != null && Firmware >= Model.DreMinFirmware;
}

/// <summary>
/// Owns the DAC session. Every USB exchange runs on a background thread under one lock; the device is
/// polled once per second and reconnected automatically. Settings are only reported after being read back.
/// </summary>
public sealed class DacController : IDisposable
{
    public const int BalanceLimit = 40; // ±20 dB in 0.5 dB steps, as in the official app

    readonly IDacTransport _transport;
    readonly AppSettings _settings = AppSettings.Load();
    readonly SemaphoreSlim _lock = new(1, 1);
    readonly CancellationTokenSource _cts = new();
    readonly object _stateGate = new();
    DacState _state;
    string? _lastOpenError;

    public event Action? Changed;
    public DacState State { get { lock (_stateGate) return _state; } }

    public DacController(IDacTransport transport)
    {
        _transport = transport;
        _state = new DacState { MaxVolumeIndex = _settings.MaxVolumeIndex };
    }

    public void Start() => _ = Task.Run(() => PollLoop(_cts.Token));

    async Task PollLoop(CancellationToken ct)
    {
        while (!ct.IsCancellationRequested)
        {
            try { await _lock.WaitAsync(ct); }
            catch (OperationCanceledException) { return; }
            try
            {
                if (_transport.IsOpen) SyncHardware(includeFirmware: false);
                else Connect();
            }
            catch (Exception e) { LoseDevice(e); }
            finally { _lock.Release(); }

            try { await Task.Delay(1000, ct); }
            catch (OperationCanceledException) { return; }
        }
    }

    void Connect()
    {
        DacModel? model;
        try { model = _transport.TryOpen(); }
        catch (IOException e)
        {
            if (e.Message != _lastOpenError) ShowError(e.Message);
            _lastOpenError = e.Message;
            return;
        }
        if (model == null)
        {
            Update(s => s with { Status = L.ConnectDac });
            return;
        }
        _lastOpenError = null;
        Update(s => s with { Model = model, IsSimulation = _transport.IsSimulation, Status = L.ReadingSettings, Error = null });
        SyncHardware(includeFirmware: true);
        Update(s => s with { HasDeviceState = true, Status = "" });
    }

    void LoseDevice(Exception e)
    {
        bool wasReady = State.HasDeviceState;
        _transport.Close();
        Update(s => new DacState
        {
            MaxVolumeIndex = s.MaxVolumeIndex,
            Status = L.ConnectDac,
            Error = wasReady ? L.F(L.ErrConnectionLost, e.Message) : e.Message
        });
    }

    void SyncHardware(bool includeFirmware)
    {
        var model = State.Model!;
        if (includeFirmware)
        {
            int firmware = _transport.Read(LunaProtocol.ReadFirmware)[3];
            Update(s => s with { Firmware = firmware });
        }
        if (model.HasSampleRate)
        {
            int rate = _transport.Read(LunaProtocol.ReadSampleRate)[3];
            Update(s => s with { SampleRate = Format.SampleRate(rate) });
        }
        SyncVolume();

        // A3: [3] filter, [4] gain, [5] LED (00 on, 02 off). A4: [3] output mode (00 Class AB, 01 Class H), [4] DRE (00 on).
        var settings = _transport.Read(LunaProtocol.ReadSettings);
        int filter = settings[3], gain = settings[4];
        if (filter > 4 || gain > 1) throw new IOException(L.ErrBadSettings);
        var modes = _transport.Read(LunaProtocol.ReadModes);
        Update(s => s with
        {
            Filter = filter, HighGain = gain == 1, LedOn = settings[5] == 0,
            ClassH = modes[3] == 1, DreOn = modes[4] == 0
        });
    }

    /// <summary>Reads volume and balance, pulling the volume back under the user's limit if needed.</summary>
    void SyncVolume()
    {
        var response = _transport.Read(LunaProtocol.ReadVolume);
        int raw = response[4];
        int limited = DacVolume.Limit(raw, State.MaxVolumeIndex);
        if (raw != limited)
        {
            Send(LunaProtocol.CmdVolume, (byte)limited);
            response = _transport.Read(LunaProtocol.ReadVolume);
            raw = response[4];
            if (raw < limited) throw new IOException(L.ErrLimitRejected);
        }
        // [5] steps towards the right, [6] steps towards the left (official app).
        int right = response[5], left = response[6];
        Update(s => s with
        {
            RawVolume = raw,
            VolumeIndex = DacVolume.ClosestIndex(raw),
            Balance = left > 0 ? -left : right
        });
    }

    void Send(byte command, byte value1, byte value2 = 0)
    {
        _transport.Send(command, value1, value2);
        Thread.Sleep(60);
    }

    // ---- user operations -------------------------------------------------------------------------

    public void SetVolume(int index) => RunOnDevice(() =>
    {
        int clamped = Math.Clamp(index, 0, State.MaxVolumeIndex);
        Send(LunaProtocol.CmdVolume, (byte)DacVolume.Registers[clamped]);
        SyncVolume();
    });

    /// <summary>Changes the volume by half-decibel steps: +1 = 0.5 dB louder, -2 = 1 dB quieter.</summary>
    public void NudgeVolume(int halfDbSteps) => RunOnDevice(() =>
    {
        int raw = DacVolume.Limit(State.RawVolume - Math.Clamp(halfDbSteps, -20, 20), State.MaxVolumeIndex);
        Send(LunaProtocol.CmdVolume, (byte)raw);
        SyncVolume();
    });

    public void SetBalance(int steps) => RunOnDevice(() =>
    {
        steps = Math.Clamp(steps, -BalanceLimit, BalanceLimit);
        byte amount = (byte)Math.Abs(steps);
        Send(LunaProtocol.CmdBalance, steps > 0 ? amount : (byte)0, steps < 0 ? amount : (byte)0);
        SyncVolume();
    });

    public void SetGain(bool high) => RunOnDevice(() =>
    {
        Send(LunaProtocol.CmdGain, high ? (byte)1 : (byte)0);
        SyncHardware(false);
    });

    public void SetFilter(int position) => RunOnDevice(() =>
    {
        Send(LunaProtocol.CmdFilter, (byte)Math.Clamp(position, 0, 4));
        SyncHardware(false);
    });

    public void SetOutputMode(bool classH) => RunOnDevice(() =>
    {
        if (!State.Model!.HasOutputMode) return;
        Send(LunaProtocol.CmdOutputMode, classH ? (byte)1 : (byte)0);
        SyncHardware(false);
    });

    public void SetDre(bool on) => RunOnDevice(() =>
    {
        if (!State.DreAvailable) return; // older firmware does not know the command
        Send(LunaProtocol.CmdDre, on ? (byte)0 : (byte)1);
        SyncHardware(false);
    });

    public void SetLed(bool on) => RunOnDevice(() =>
    {
        if (!State.Model!.HasLed) return;
        Send(LunaProtocol.CmdLed, on ? (byte)0 : (byte)2);
        SyncHardware(false);
    });

    public void SetMaxVolumeLimit(int index)
    {
        index = Math.Clamp(index, 10, 60);
        _settings.MaxVolumeIndex = index;
        SaveSettings();
        Update(s => s with { MaxVolumeIndex = index });
        if (State.HasDeviceState) RunOnDevice(SyncVolume);
    }

    public bool CloseToTray => _settings.CloseToTray;
    public bool VolumeHotkeys => _settings.VolumeHotkeys;

    /// <summary>Changes app-level settings and saves them. Returns false if they could not be saved.</summary>
    public bool ChangeSettings(Action<AppSettings> change)
    {
        change(_settings);
        try { _settings.Save(); return true; }
        catch (Exception e) { ShowError(L.F(L.ErrSaveSettings, e.Message)); return false; }
    }

    /// <summary>The UI language chosen in the app ("" = system).</summary>
    public string Language => _settings.Language;

    public bool SetLanguage(string code) =>
        ChangeSettings(s => s.Language = AppSettings.Languages.Contains(code) ? code : "");

    public void ClearError() => Update(s => s with { Error = null });

    public void ReportError(string message) => ShowError(message);

    // ---- helpers ---------------------------------------------------------------------------------

    void RunOnDevice(Action operation) => Task.Run(async () =>
    {
        if (!State.HasDeviceState) { ShowError(L.ErrConnectFirst); return; }
        await _lock.WaitAsync();
        try
        {
            if (_transport.IsOpen) operation();
        }
        catch (Exception e) { ShowError(e.Message); }
        finally { _lock.Release(); }
    });

    void SaveSettings()
    {
        try { _settings.Save(); }
        catch (Exception e) { ShowError(L.F(L.ErrSaveSettings, e.Message)); }
    }

    void ShowError(string message) => Update(s => s with { Error = message });

    void Update(Func<DacState, DacState> change)
    {
        lock (_stateGate) _state = change(_state);
        Changed?.Invoke();
    }

    public void Dispose()
    {
        _cts.Cancel();
        if (_lock.Wait(2000))
        {
            _transport.Dispose();
            _lock.Release();
        }
    }
}
