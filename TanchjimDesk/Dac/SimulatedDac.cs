using System.IO;

namespace TanchjimDesk.Dac;

/// <summary>The link to a DAC: the real HID interface or the demo simulation. Not thread-safe: callers serialise access.</summary>
public interface IDacTransport : IDisposable
{
    bool IsOpen { get; }
    /// <summary>True when no hardware is involved.</summary>
    bool IsSimulation { get; }
    DacModel? TryOpen();
    void Send(byte commandId, byte value1 = 0, byte value2 = 0);
    /// <summary>Sends a read command and returns the 8-byte reply (A1 A5 cmd d0 d1 d2 d3 x).</summary>
    byte[] Read(byte commandId);
    void Close();
}

/// <summary>
/// A DAC that lives in memory and answers the LUNA command set like the hardware does (replies laid out as read
/// from a real LUNA AT). Started with --demo=space|luna|luna-at, to show the app without the device plugged in.
/// </summary>
public sealed class SimulatedDac(DacModel model) : IDacTransport
{
    bool _open;
    int _volume = 0x60, _right, _left, _filter = 1, _gain, _led, _outputMode = 1, _dre;
    readonly int _firmware = model.DreMinFirmware;

    public static SimulatedDac? FromCommandLine()
    {
        var arg = Environment.GetCommandLineArgs()
            .FirstOrDefault(a => a.StartsWith("--demo=", StringComparison.OrdinalIgnoreCase))?[7..].ToLowerInvariant();
        return arg switch
        {
            "space" => new SimulatedDac(LunaProtocol.Space),
            "luna" => new SimulatedDac(LunaProtocol.Luna),
            "luna-at" => new SimulatedDac(LunaProtocol.LunaAt),
            _ => null
        };
    }

    public bool IsOpen => _open;
    public bool IsSimulation => true;

    public DacModel? TryOpen()
    {
        _open = true;
        return model;
    }

    public void Send(byte commandId, byte value1 = 0, byte value2 = 0)
    {
        if (!_open) throw new IOException(L.ErrDisconnected);
        switch (commandId)
        {
            case LunaProtocol.CmdFilter: _filter = Math.Min((int)value1, 4); break;
            case LunaProtocol.CmdGain: _gain = value1 & 1; break;
            case LunaProtocol.CmdVolume: _volume = value1; break;
            case LunaProtocol.CmdBalance: _right = value1; _left = value2; break;
            case LunaProtocol.CmdLed: _led = value1; break;
            case LunaProtocol.CmdOutputMode: _outputMode = value1 & 1; break;
            case LunaProtocol.CmdDre: _dre = value1 & 1; break;
        }
    }

    public byte[] Read(byte commandId)
    {
        if (!_open) throw new IOException(L.ErrDisconnected);
        int[] data = commandId switch
        {
            LunaProtocol.ReadFirmware => [_firmware, 0, 0, 0],
            LunaProtocol.ReadSampleRate => [0x15, 0, 0, 0], // PCM 192 kHz
            LunaProtocol.ReadVolume => [0, _volume, _right, _left],
            LunaProtocol.ReadSettings => [_filter, _gain, _led, 0],
            LunaProtocol.ReadModes => [_outputMode, _dre, 0, 0],
            _ => throw new IOException(L.F(L.ErrNoReply, commandId))
        };
        return [0xA1, 0xA5, commandId, (byte)data[0], (byte)data[1], (byte)data[2], (byte)data[3], 0];
    }

    public void Close() => _open = false;
    public void Dispose() => Close();
}
