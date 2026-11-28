using System.Globalization;

namespace TanchjimDesk.Dac;

/// <summary>
/// A supported model. The official app tells models apart by the USB product name, not by the product ID.
/// LUNA, LUNA AT and SPACE share the LUNA command set; they differ in which settings the official app shows.
/// </summary>
/// <param name="DreMinFirmware">Lowest firmware that accepts the DRE command (official app: LUNA 7, SPACE 9).</param>
/// <param name="Verified">Tested on real hardware with this app.</param>
/// <param name="SwitchOn">The official app's "on" switch for this model's theme (Assets/ui).</param>
public sealed record DacModel(string ProductName, string Title, string Cover, string SwitchOn,
    bool HasSampleRate, bool HasOutputMode, bool HasLed, int DreMinFirmware, bool Verified);

/// <summary>Wire format of the TANCHJIM LUNA command set (Comtrue chip, VID 2FC6). See research/tanchjim-web/PROTOCOL.md.</summary>
public static class LunaProtocol
{
    public const ushort VendorId = 0x2FC6;
    /// <summary>LUNA AT: the only product ID confirmed on a real unit. Used when Windows hides the product name.</summary>
    public const ushort LunaAtProductId = 0xF0F0;

    public const byte CmdFilter = 0x01, CmdGain = 0x02, CmdVolume = 0x04, CmdBalance = 0x05, CmdLed = 0x06,
        CmdOutputMode = 0x08, CmdDre = 0x09;
    public const byte ReadFirmware = 0xA0, ReadSampleRate = 0xA1, ReadVolume = 0xA2, ReadSettings = 0xA3, ReadModes = 0xA4;

    public static readonly DacModel LunaAt = new("TANCHJIM-LUNA AT", "LUNA AT", "luna-cover.jpg", "switch-on-luna-at.png", true, true, false, 7, true);
    public static readonly DacModel Luna = new("TANCHJIM-LUNA", "LUNA", "luna-cover.jpg", "switch-on-luna-at.png", true, true, false, 7, false);
    public static readonly DacModel Space = new("TANCHJIM-SPACE", "SPACE", "space-cover.jpg", "switch-on-space.png", false, false, true, 9, false);

    // SPACE II, SPACE PRO and SPACE PRO AT use other command sets: their names never match these exactly.
    static readonly DacModel[] Models = [LunaAt, Luna, Space];

    /// <summary>Same rule as the official app: the exact product name, optionally after a manufacturer prefix.</summary>
    public static DacModel? FromProductName(string name)
    {
        var n = string.Join(' ', name.Split(' ', StringSplitOptions.RemoveEmptyEntries)).ToUpperInvariant();
        return Models.FirstOrDefault(m => n == m.ProductName || n.EndsWith(" " + m.ProductName, StringComparison.Ordinal));
    }

    /// <summary>7-byte command: C1 A5 cmd p1 p2 00 00 (no checksum, unlike the LETECIEL variant).</summary>
    public static byte[] CreatePayload(byte commandId, byte value1 = 0, byte value2 = 0) =>
        [0xC1, 0xA5, commandId, value1, value2, 0, 0];
}

public static class DacVolume
{
    /// <summary>Attenuation register (0.5 dB steps) for the official app's 61 volume steps (index 0 = mute, 60 = 0 dB).</summary>
    public static readonly int[] Registers =
    [
        0xFF, 0xDC, 0xC8, 0xBE, 0xB6, 0xAE, 0xA6, 0x9E, 0x96, 0x90, 0x8A, 0x84, 0x7E, 0x78, 0x72, 0x6E,
        0x6C, 0x6A, 0x68, 0x66, 0x64, 0x63, 0x62, 0x61, 0x60, 0x5F, 0x5E, 0x5D, 0x5C, 0x5B, 0x5A, 0x59,
        0x58, 0x57, 0x56, 0x55, 0x54, 0x53, 0x52, 0x51, 0x50, 0x4E, 0x4C, 0x4A, 0x48, 0x46, 0x44, 0x40,
        0x3C, 0x38, 0x34, 0x30, 0x2C, 0x28, 0x24, 0x1E, 0x18, 0x12, 0x0C, 0x06, 0x00
    ];

    public const int MaxIndex = 60;

    public static int ClosestIndex(int raw)
    {
        int best = 0;
        for (int i = 1; i < Registers.Length; i++)
            if (Math.Abs(Registers[i] - raw) < Math.Abs(Registers[best] - raw)) best = i;
        return best;
    }

    /// <summary>Clamps a register so it never exceeds the user's maximum volume step.</summary>
    public static int Limit(int raw, int maxVolumeIndex) =>
        Math.Clamp(raw, Registers[Math.Clamp(maxVolumeIndex, 10, MaxIndex)], 0xFF);
}

public static class Format
{
    static readonly CultureInfo Inv = CultureInfo.InvariantCulture;

    public static string Db(int raw)
    {
        raw = Math.Clamp(raw, 0, 0xFF);
        if (raw == 0xFF) return "MUTE";
        return raw == 0 ? "0.0" : (-(raw * 0.5)).ToString("0.0", Inv);
    }

    /// <summary>Balance in 0.5 dB steps; negative leans left, as in the official app.</summary>
    public static string Balance(int steps) =>
        steps == 0 ? L.Center : L.F(steps < 0 ? L.BalanceTowardLeft : L.BalanceTowardRight, Math.Abs(steps) * 0.5);

    public static string SampleRate(int code) => code switch
    {
        0x00 => L.Standby,
        0x10 => "PCM 44.1 kHz", 0x11 => "PCM 48 kHz", 0x12 => "PCM 88.2 kHz", 0x13 => "PCM 96 kHz",
        0x14 => "PCM 176.4 kHz", 0x15 => "PCM 192 kHz", 0x16 => "PCM 352.8 kHz", 0x17 => "PCM 384 kHz",
        0x18 => "PCM 705.6 kHz", 0x19 => "PCM 768 kHz",
        0x20 => "DSD64 DoP", 0x21 => "DSD128 DoP", 0x22 => "DSD256 DoP", 0x23 => "DSD512 DoP",
        0x40 => "DSD64", 0x41 => "DSD128", 0x42 => "DSD256", 0x43 => "DSD512",
        _ => string.Format(Inv, "0x{0:X2}", code)
    };
}
