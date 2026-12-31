# PicoManager

**English** · [简体中文](README.zh-CN.md)

<img align="right" src="Desktop/Assets/key.png" width="200" alt="Illustration of a PICO FIDO USB security key">

PicoManager is a native Windows app for managing passkeys and OATH accounts on a **PICO FIDO** USB security key. Use it to find a saved account, check how many PIN attempts remain, or remove a passkey you no longer use.

Built with C#, WinUI 3 and [libfido2](https://developers.yubico.com/libfido2/). The app runs locally and its interface is in Simplified Chinese. The steps below include the labels you'll see on screen.

## Features

| View | What you can do |
| --- | --- |
| Passkeys · 通行密钥 | Search by site, account, display name or credential ID. Check free slots, edit supported names and delete individual credentials. |
| OATH · OATH 验证码 | Add, search, rename and delete TOTP and HOTP accounts. Generate codes on the key and manage an OATH access password. |
| Security · 安全设置 | Manage FIDO and OATH PINs separately, check remaining FIDO attempts and choose the auto-lock interval. |
| Device · 设备信息 | Inspect the firmware version, USB IDs, AAGUID and CTAP2 support. Read storage usage, LED and USB settings, secure boot status and four OTP slots over CCID. |

Only **discoverable passkey credentials** stored on the selected key appear in the Passkeys view. Create new passkeys on the website where you want to sign in. Windows Hello, non-discoverable credentials, firmware updates and factory resets are outside the scope of this app.

## Requirements

- Windows 10 version 2004 (build 19041) or later, x64.
- [Windows App Runtime 1.8 x64](https://aka.ms/windowsappsdk/1.8/latest/windowsappruntimeinstall-x64.exe) and the [Visual C++ x64 Redistributable](https://aka.ms/vs/17/release/vc_redist.x64.exe).
- A USB key running [Pico FIDO](https://github.com/polhenarejos/pico-fido). PicoManager 1.1.1 targets the RP2350 USB build of firmware v8.4.

The app checks both USB VID:PID `2E8A:10FE` and AAGUID `89fb94b7-06c9-3673-9b7e-30526d968145`. Custom IDs, BOOTSEL mode or a board running MicroPython can prevent detection. These identifiers describe a device model and do not prove authenticity.

## Getting started

1. Use a Windows x64 application ZIP or [build from source](#build-from-source). GitHub's **Code → Download ZIP** contains source files. For an application ZIP, compare the output of `Get-FileHash .\PicoManager-1.1.1-win-x64-unsigned.zip -Algorithm SHA256` with the published checksum if available.
2. Extract the **entire** application ZIP to a new folder that other users cannot modify. The package includes .NET 8 and libfido2. Start **PicoManager.exe**. Direct USB HID access requires administrator privileges. GitHub builds are unsigned by default, so Windows may display an unknown publisher. Only run a build you trust.
3. Insert your key. If several keys are connected, select the intended one. The six-character label comes from the local HID path and may change when you switch USB ports.
4. For a new key, choose **安全设置 → FIDO PIN → 设置 PIN**. Otherwise open **通行密钥 → 解锁凭据** and enter the key's PIN. If the device requests physical confirmation, briefly press and release its BOOT button.
5. Select a result to see its details. **编辑名称** changes the account and display names on the key while preserving the user and credential IDs. It is available only for the 42-byte `CRED_PROTO_26_S` format. **删除** permanently removes the passkey from the device. Both actions require the PIN again. Unlock the list again to verify the result.

> [!WARNING]
> Verify another way to sign in **before deleting a passkey**. The site may still list the registration after deletion. If a write times out or the key disconnects, reconnect and check its state before repeating the operation.

## OATH accounts

You can switch windows to copy the enrollment link or setup key while adding an account. Use a spare key and a test account first. Retain recovery codes separately.

1. Open **OATH 验证码 → 读取账户**. Windows must expose the key as a CCID smart card reader. Close other smart card tools first. PicoManager matches the reader to the selected HID device through its USB parent and opens it exclusively. It stops if it cannot establish a unique match.
2. If prompted, enter the OATH access password or the separate OTP PIN. Never guess a PIN. This firmware allows only three OTP PIN attempts. Your FIDO PIN is independent.
3. Choose **添加账户**. Paste an `otpauth://totp/…` or `otpauth://hotp/…` URI, or enter the Base32 secret and account details manually. Check the name, type, algorithm, digits and period or initial counter. Enable physical confirmation if desired. Confirm the preview to write the account. The app rejects duplicate names instead of overwriting them.
4. Choose **生成验证码** for TOTP. Check the PC clock if codes fail. The code disappears when its period ends. **生成下一码** for HOTP asks for confirmation because each request advances the device counter. If a request times out, the counter may already have advanced. No failed command is automatically retried.
5. **复制** requests that Windows exclude the code from clipboard history and synchronization. Other local apps can still read the clipboard. Clear it after use. **…** opens rename and delete actions. Deletion is permanent and does not disable two-factor authentication at the website.

Supported parameters include SHA-1, SHA-256 and SHA-512, 6–8 digits and secrets up to 64 decoded bytes. TOTP uses 30 seconds by default. Custom periods use a `seconds/name` prefix. Entries with password-safe metadata or an unsupported type are view-only. Imported secrets pass through the PC during enrollment. The app does not save them to disk or read them back from the key.

> [!IMPORTANT]
> Locking the app does not add device protection. Under **安全设置 → OATH PIN**, set or change the YKOATH access password for all OATH accounts. New passwords require at least six characters, including the option of a six-digit PIN. Keep a recovery method. Firmware v8.4 clears a separate OTP PIN when setting a password. PicoManager disables this action when it detects OTP PIN protection. If you previously configured an OTP PIN, do not change protection here.

### Hardware status

Choose **设备信息 → 读取状态** to inspect the RP2350 build number, flash and data pool usage, file count, secure boot and lock flags, LED settings, USB interface configuration and OTP slot status. The four OTP slots are separate from OATH accounts. This view sends only selection and status requests. Firmware may migrate older records when an applet is selected. No firmware upgrade, OTP fuse programming, slot configuration or boot policy changes are provided. If OATH is unlocked, select **锁定** first to release the smart card reader.

## FIDO PIN attempts and privacy

The **security key** keeps one retry counter across apps and computers. PicoManager reads it using `fido_dev_get_retry_count` and never retries a failed PIN automatically. The following limits apply to the target v8.4 firmware and may vary on other builds.

- The default limit is **8 attempts**. Successful PIN verification before lockout restores the counter.
- Three consecutive failures in one power cycle cause a temporary block. Reconnecting permits another attempt without restoring the counter. A further error can immediately block the key again.
- At zero, the device refuses PIN verification and changes. Lockout alone does not erase credentials. Recovery generally requires a FIDO reset, which **erases FIDO credentials and invalidates prior registrations**. Recover access to each account first.

### Session locking

Under **安全设置 → 自动锁定**, choose 30 seconds, 1 minute, 2 minutes (default) or 5 minutes. The app saves the interval locally. The timer starts at the first unlock. Switching windows or pages and unlocking a second view leave the timer running. When it expires, the app closes any open dialog and locks both views.

Choose **锁定** in the toolbar to lock both views immediately. Exiting the app, unplugging the key or changing devices also clears both sessions. Settings show PIN protection status without revealing the PINs.

PicoManager does not upload or persist PINs or account lists, or export private keys. Native PIN buffers are cleared after use. Managed strings may remain in memory until garbage collection.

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

- `dotnet run --project Tests -c Release` runs managed checks including scripted smart card responses, RFC 4226/6238 examples, OATH authentication, writes, pagination and hardware status decoding. These tests do not replace Windows CCID testing. On Linux it also builds a libfido2 test double using `cc` to exercise device selection, PIN errors, disconnects, capacity, renaming and deletion without hardware.
- On Windows, run `.\Tests\Smoke.ps1 -Exe 'C:\path\to\PicoManager.exe'` in an elevated PowerShell session to check the WinUI title bar, window activation, first view and initial device scan. The test expects a system with custom title bar support.
- To package on Linux x64, install the .NET 8 SDK, Python 3, a C compiler and Wine with MSXML support. Set `MAKEPRI_EXE` to the absolute path of the Windows SDK x64 `makepri.exe` (tested with 10.0.19041.1). Set `WINE64` if the launcher is not named `wine64`. Run `python3 release.py` to test, publish, verify resources and write `dist/PicoManager-1.1.1-win-x64-unsigned.zip` and its `.sha256` file. No signing tools or credentials are needed.

For a hardware check, connect two keys and verify that OATH actions affect only the selected key. With a disposable account, compare a TOTP code against an independent authenticator, test button confirmation, rename it, reconnect and verify persistence before deleting it. Check that HOTP advances once per confirmed request. Verify that switching windows during enrollment keeps the dialog open, and that manual lock, timeout and removal of the key clear both sessions. Avoid incorrect PIN attempts.

## Troubleshooting

- **CCID unavailable** — Check Smart card readers in Device Manager, the Windows Smart Card service and the firmware CCID interface. HID passkey management can work independently.

- **Missing device** — Check the USB IDs, firmware and administrator prompt. Close other apps using the key, reconnect and select **刷新**. A native operation may take up to 30 seconds.
- **App closes at startup** — Extract to a clean folder and run **Diagnose.cmd** from the application ZIP. Save `%LOCALAPPDATA%\PicoManager\startup.log` before the next launch overwrites it. If UAC used another administrator account, check that account's profile. If no log appears, check the Windows Application event log.
- **Isolate a startup failure** — Run `Start-Process .\PicoManager.exe -ArgumentList '--minimal' -Verb RunAs` from the app folder. A blank window is expected. This skips control resources, the main view and USB access.

## Contributing

[Open an issue](https://github.com/coolwindX/PicoManager/issues) with your Windows build, firmware version and steps to reproduce. Remove secrets, enrollment links, codes, PINs, credential IDs and account information from reports and screenshots. For pull requests, run the tests and describe any checks performed with a spare key and test accounts.

## License and acknowledgments

PicoManager is licensed under the [GNU GPL v3](LICENSE). See [Notices](Notices/) for third-party licenses. This independent project takes inspiration from [PicoKey App](https://www.picokeys.com/picokeyapp/) and uses the [FIDO CTAP specifications](https://fidoalliance.org/specifications/).
