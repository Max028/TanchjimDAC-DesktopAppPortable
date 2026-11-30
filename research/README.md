# Research material (resource gathering, 2026-11-27)

Reference only. This is not app code.

| Path | What it is |
|---|---|
| `tanchjim-web/PROTOCOL.md` | Full LUNA / LUNA AT / SPACE protocol (7-byte `C1 A5 ..`), verified on a real LUNA AT. Also covers the SPACE II protocol. |
| `tanchjim-web/js/` | Reference implementation: `protocol.js` (commands and parsing), `devices.js` (models by USB name), `drivers.js` |
| `contour/` | Android EQ app. For Tanchjim it covers only the SPACE II (WalkPlay protocol, verified on hardware) |
| `apk-assets/tail_volume.json` | 61-step volume table from the official app |
| `apk-assets/*.png` | Product photos. Names checked in resources.arsc: `Zo` = LUNA, `w8` = SPACE, `2q` = SPACE II, `D5` = SPACE PRO, `iU` = DSP S, `st` = DSP MASTER |
| `apk-assets/_contact-sheet.png` | The 48 largest images in the APK, with their file names |

These folders are not in the repository (see `.gitignore`): they hold third-party material and stay on the
maintainer's PC.

Asano Tanchi illustrations in the APK exist only for the AT models: `res/Wj.png` = `ic_product_luna_at`,
`res/Yj.png` = `ic_product_space_pro_at`, `q3` = RITA AT, `6C` = MINO AT, `cy` = ORIGIN AT. The app uses `Wj` for
LUNA/LUNA AT and `Yj` for SPACE (the maintainer's choice).

Source APK: `Downloads\TANCHJIM.apk` (com.tanchjim.android). The Luna logic is in `device/typec/luna/LUNACommand`.

## Write commands: verified on the LUNA AT (2026-11-28, firmware 7)

Every write was sent as a HID output report, read back with the matching read command, then restored. 21/21 checks
passed: volume (`04`, tested downwards only), balance (`05 p1 p2` -> reply A2 `[5]`=p1, `[6]`=p2), gain (`02`),
all five filters (`01` 00-04), output mode (`08`) and DRE (`09`, 00 = on). The LED command (`06`) was not sent.
After a write the reply buffer holds a write acknowledgement `00 A5 <cmd> <p1> <p2> 00 00 xx`: the first byte is `00`,
not `A1`. Balance direction confirmed by listening on 2026-11-28: towards L keeps the left ear loud, towards R the right ear.

## Windows transport: verified on the LUNA AT (2026-11-27, firmware 7)

Same method as Leteciel Desk, with no extra driver. The HID interface MI_02 uses the standard Windows driver (HidUsb, usage page 0x000C,
input report 9 bytes, output 8, no feature report); the audio interface uses CTUAC2. Write: `WriteFile` with `00 C1 A5 cmd 00 00 00 00`.
Read: `HidD_GetInputReport`, 60 ms after the write. Only read commands were sent:

```
C1 A5 A0 -> 00 A1 A5 A0 07 00 00 00 AC   firmware 7
C1 A5 A1 -> 00 A1 A5 A1 00 00 00 00 91   not playing
C1 A5 A2 -> 00 A1 A5 A2 00 60 00 00 D5   volume 0x60 (-48 dB, level 24), balance 0/0
C1 A5 A3 -> 00 A1 A5 A3 04 01 02 00 E8   filter NOS, gain High, LED 02
C1 A5 A4 -> 00 A1 A5 A4 01 01 00 00 5D   Class H, DRE off
```
