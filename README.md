# PicoManager

**English** · [简体中文](README.zh-CN.md)

<img align="right" src="Desktop/Assets/key.png" width="200" alt="Illustration of a PICO FIDO USB security key">

PicoManager is a native Windows app for managing passkeys on a **PICO FIDO** USB security key. Use it to find a saved account, check how many PIN attempts remain, or remove a passkey you no longer use.

Built with C#, WinUI 3 and [libfido2](https://developers.yubico.com/libfido2/). The app runs locally and its interface is in Simplified Chinese. The steps below include the labels you'll see on screen.

## Features

| View | What you can do |
| --- | --- |
| Passkeys · 通行密钥 | Search by site, account, display name or credential ID. Check free slots, edit supported names and delete individual credentials. |
| Security · 安全设置 | Set or change the device PIN, check its minimum length and read the remaining attempts without entering a PIN. |
| Device · 设备信息 | Inspect the firmware version, USB IDs, AAGUID and CTAP2 credential management support. |

Only **discoverable credentials** stored on the selected key appear in the list. Create new passkeys on the website where you want to sign in. Windows Hello, non-discoverable credentials, firmware updates and factory resets are outside the scope of this app.

## Requirements

- Windows 10 version 2004 (build 19041) or later, x64.
- [Windows App Runtime 1.8 x64](https://aka.ms/windowsappsdk/1.8/latest/windowsappruntimeinstall-x64.exe) and the [Visual C++ x64 Redistributable](https://aka.ms/vs/17/release/vc_redist.x64.exe).
- A USB key running [Pico FIDO](https://github.com/polhenarejos/pico-fido). PicoManager 1.0.2 targets the RP2350 USB build of firmware v8.4.

The app checks both USB VID:PID `2E8A:10FE` and AAGUID `89fb94b7-06c9-3673-9b7e-30526d968145`. Custom IDs, BOOTSEL mode or a board running MicroPython can prevent detection. These identifiers describe a device model and do not prove authenticity.

## Getting started

1. Use a Windows x64 application ZIP or [build from source](#build-from-source). GitHub's **Code → Download ZIP** contains source files. For an application ZIP, compare the output of `Get-FileHash .\PicoManager-1.0.2-win-x64-unsigned.zip -Algorithm SHA256` with the published checksum if available.
2. Extract the **entire** application ZIP to a new folder that other users cannot modify. The package includes .NET 8 and libfido2. Start **PicoManager.exe**. Direct USB HID access requires administrator privileges. GitHub builds are unsigned by default, so Windows may display an unknown publisher. Only run a build you trust.
3. Insert your key. If several keys are connected, select the intended one. The six-character label comes from the local HID path and may change when you switch USB ports.
4. For a new key, choose **安全设置 → 设置 PIN**. Otherwise open **通行密钥 → 解锁凭据** and enter the key's PIN. If the device requests physical confirmation, briefly press and release its BOOT button.
5. Select a result to see its details. **编辑名称** changes the account and display names on the key while preserving the user and credential IDs. It is available only for the 42-byte `CRED_PROTO_26_S` format. **删除** permanently removes the passkey from the device. Both actions require the PIN again. Unlock the list again to verify the result.

> [!WARNING]
> Verify another way to sign in **before deleting a passkey**. The site may still list the registration after deletion. If a write times out or the key disconnects, reconnect and check its state before repeating the operation.

## PIN attempts and privacy

The **security key** keeps one retry counter across apps and computers. PicoManager reads it using `fido_dev_get_retry_count` and never retries a failed PIN automatically. The following limits apply to the target v8.4 firmware and may vary on other builds.

- The default limit is **8 attempts**. Successful PIN verification before lockout restores the counter.
- Three consecutive failures in one power cycle cause a temporary block. Reconnecting permits another attempt without restoring the counter. A further error can immediately block the key again.
- At zero, the device refuses PIN verification and changes. Lockout alone does not erase credentials. Recovery generally requires a FIDO reset, which **erases FIDO credentials and invalidates prior registrations**. Recover access to each account first.

PicoManager keeps the list in memory and clears it when you lock it, switch windows, unplug the key or reach about two minutes after unlocking. It does not upload or persist PINs or account lists, or export private keys. Native PIN buffers are cleared after use. Managed strings may remain in memory until garbage collection.

## Build from source

On Windows, install the [.NET 8 SDK](https://dotnet.microsoft.com/download/dotnet/8.0), the Windows SDK and Python 3. Run these commands in PowerShell.

```powershell
git clone https://github.com/coolwindX/PicoManager.git
cd PicoManager
python prepare.py
dotnet run --project Tests -c Release
dotnet build Desktop -c Debug -r win-x64
Start-Process .\Desktop\bin\Debug\net8.0-windows10.0.19041.0\win-x64\PicoManager.exe -Verb RunAs
```

`prepare.py` verifies the SHA-256 of Yubico's libfido2 1.17.0 Windows archive before extracting four x64 DLLs into `native/`. You can also open `PicoManager.sln` in Visual Studio and set **Desktop** as the startup project.

### Tests and packaging

- `dotnet run --project Tests -c Release` runs managed checks. On Linux it also builds a libfido2 test double using `cc` to exercise device selection, PIN errors, disconnects, capacity, renaming and deletion without hardware.
- On Windows, run `.\Tests\Smoke.ps1 -Exe 'C:\path\to\PicoManager.exe'` in an elevated PowerShell session to check the WinUI title bar, window activation, first view and initial device scan. The test expects a system with custom title bar support.
- To package on Linux x64, install the .NET 8 SDK, Python 3, a C compiler and Wine with MSXML support. Set `MAKEPRI_EXE` to the absolute path of the Windows SDK x64 `makepri.exe` (tested with 10.0.19041.1). Set `WINE64` if the launcher is not named `wine64`. Run `python3 release.py` to test, publish, verify resources and write `dist/PicoManager-1.0.2-win-x64-unsigned.zip` and its `.sha256` file. No signing tools or credentials are needed.

## Troubleshooting

- **Missing device** — Check the USB IDs, firmware and administrator prompt. Close other apps using the key, reconnect and select **刷新**. A native operation may take up to 30 seconds.
- **App closes at startup** — Extract to a clean folder and run **Diagnose.cmd** from the application ZIP. Save `%LOCALAPPDATA%\PicoManager\startup.log` before the next launch overwrites it. If UAC used another administrator account, check that account's profile. If no log appears, check the Windows Application event log.
- **Isolate a startup failure** — Run `Start-Process .\PicoManager.exe -ArgumentList '--minimal' -Verb RunAs` from the app folder. A blank window is expected. This skips control resources, the main view and USB access.

## Contributing

[Open an issue](https://github.com/coolwindX/PicoManager/issues) with your Windows build, firmware version and steps to reproduce. Remove PINs, credential IDs and account information from reports and screenshots. For pull requests, run the tests and describe any checks performed with a spare key and test accounts.

## License and acknowledgments

PicoManager is licensed under the [GNU GPL v3](LICENSE). See [Notices](Notices/) for third-party licenses. This independent project takes inspiration from [PicoKey App](https://www.picokeys.com/picokeyapp/) and uses the [FIDO CTAP specifications](https://fidoalliance.org/specifications/).
