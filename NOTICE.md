# Notices

## Independent project

Tanchjim Desk is an independent, free and open-source project. It is **not affiliated with, endorsed by or
supported by TANCHJIM** or by the authors of any other app mentioned here. "TANCHJIM", "LUNA", "SPACE" and the related
logos and artwork are names and trademarks of their respective owners and are used only to identify the hardware
this app works with.

## Third-party artwork

`TanchjimDesk/Assets/luna-cover.jpg` and `TanchjimDesk/Assets/space-cover.jpg` are illustrations of TANCHJIM's
character Asano Tanchi, taken from the official TANCHJIM Android app (`com.tanchjim.android`): the LUNA AT artwork
(`ic_product_luna_at`), used for LUNA and LUNA AT, and the SPACE PRO AT artwork (`ic_product_space_pro_at`), used for
SPACE. They remain the property of TANCHJIM and its artists. They are included only
to show which device is connected and are **not** covered by this repository's license. Rights holders who want them
removed can open an issue and they will be taken down.

`TanchjimDesk/Assets/app.ico` is built from the official app's logo (`ic_app_icon`), and the images in
`TanchjimDesk/Assets/ui` (switches, list choice marks, arrows, help and balance icons) come from the same app. The same
terms apply to them.

## Prior work

The LUNA command set was documented by [tanchjim-web](https://github.com/IHaBiS02/tanchjim-web) (LUNA Control),
which first verified it on a real LUNA AT. Tanchjim Desk contains no code from that project: it is a separate
C#/WPF implementation for Windows, built on the same structure as Leteciel Desk. Its HID transport was verified on a
LUNA AT (firmware 7) under Windows.

## Runtime

The Windows release bundles the .NET runtime (MIT License, © .NET Foundation and Contributors),
as produced by a self-contained `dotnet publish`.
