# PicoManager

[English](README.md) · **简体中文**

<img align="right" src="Desktop/Assets/key.png" width="200" alt="PICO FIDO USB 安全密钥插图">

PicoManager 是一款管理 **PICO FIDO** USB 安全密钥上通行密钥和 OATH 账户的 Windows 原生应用。你可以查找保存在密钥上的账户、查看 PIN 剩余尝试次数，或删除不再使用的通行密钥。

应用使用 C#、WinUI 3 和 [libfido2](https://developers.yubico.com/libfido2/) 开发，所有管理操作都在本机完成。界面支持简体中文和英文。

## 主要功能

| 页面 | 可用操作 |
| --- | --- |
| 通行密钥 | 按网站、账户、显示名称或凭据 ID 搜索，查看剩余容量，编辑受支持的名称或删除单条凭据。 |
| OATH 验证码 | 添加、搜索、重命名和删除 TOTP、HOTP 账户，在设备上生成验证码，管理 OATH 访问密码。 |
| 安全设置 | 分别管理 FIDO PIN 和 OATH PIN，查看 FIDO PIN 剩余尝试次数，选择界面语言和自动锁定时间。 |
| 设备信息 | 查看固件版本、USB 标识、AAGUID 和 CTAP2 支持情况。通过 CCID 查看存储、LED、USB 接口、启动保护与四个 OTP 槽位。 |

通行密钥列表仅显示所选密钥上的**可发现凭据**。请在相应网站的安全设置中创建新通行密钥。PicoManager 不管理 Windows Hello 或非驻留凭据，也不提供刷写固件或恢复出厂设置功能。

## 运行要求

- Windows 10 版本 2004（内部版本 19041）或更高版本，x64 架构。
- [Windows App Runtime 1.8 x64](https://aka.ms/windowsappsdk/1.8/latest/windowsappruntimeinstall-x64.exe) 和 [Visual C++ x64 运行库](https://aka.ms/vs/17/release/vc_redist.x64.exe)。
- 运行 [Pico FIDO](https://github.com/polhenarejos/pico-fido) 的 USB 安全密钥。PicoManager 1.2.2 针对 RP2350 USB 版固件 v8.4 适配。

应用同时检查 USB VID:PID `2E8A:10FE` 和 AAGUID `89fb94b7-06c9-3673-9b7e-30526d968145`。自定义标识、处于 BOOTSEL 模式或运行 MicroPython 的开发板可能无法识别。这些标识用于筛选设备型号，无法证明设备真伪。

## 快速上手

1. 从 [Releases](https://github.com/coolwindX/PicoManager/releases/latest) 下载 Windows x64 无签名应用压缩包，或[从源码构建](#从源码构建)。GitHub 的 **Code → Download ZIP** 下载的是源码。拿到应用包后，可用 `Get-FileHash .\PicoManager-1.2.2-win-x64-unsigned.zip -Algorithm SHA256` 与发布方提供的校验值比对。
2. 将应用包**完整解压**到其他用户不可写的新目录，保留所有子目录。包内已包含 .NET 8 和 libfido2。运行 **PicoManager.exe**，直接访问 USB HID 需要管理员权限。GitHub 版默认不签名，Windows 可能显示“未知发布者”。请只运行来源可信的程序。
3. 插入安全密钥。如果同时连接了多把密钥，请先选中要操作的设备。六位编号来自本机 HID 路径，换用 USB 接口后可能变化。
4. 新设备请先选择 **安全设置 → FIDO PIN → 设置 PIN**。已有 PIN 时，选择 **通行密钥 → 解锁凭据** 并输入设备 PIN。如果设备要求确认，请短按并松开 BOOT 按钮。
5. 选择搜索结果查看详情。**编辑名称**只修改密钥上的账户名称和显示名称，保留用户 ID 和凭据 ID，仅适用于 42 字节的 `CRED_PROTO_26_S` 格式。**删除**会永久移除设备上的这条通行密钥。两项操作均需重新输入 PIN，完成后请重新解锁列表核实结果。

> [!WARNING]
> **删除前请先验证备用登录方式。** 删除设备上的凭据后，网站可能仍保留注册信息。若写入超时或设备断开，请重新连接并检查实际状态，再决定是否重复操作。

## 界面语言

在 **安全设置 → 界面语言** 中选择 **跟随系统**（默认）、**English** 或 **简体中文**。跟随系统时，应用在启动时读取 Windows 显示语言，中文系统使用简体中文，其他语言默认使用英文。即使未连接密钥也能切换语言，选择后立即生效并保存到 `%LOCALAPPDATA%\PicoManager\language.txt`。切换语言不会重置锁定计时，也不会更改账户名称。

## OATH 账户

添加账户时可以切换到其他窗口复制配置链接或设置密钥。首次使用建议先用备用密钥和测试账户验证，并单独保存恢复码。

1. 打开 **OATH 验证码 → 读取账户**。Windows 需将设备识别为 CCID 智能卡读卡器，请先关闭其他智能卡工具。应用通过 USB 父设备核对所选 HID 接口与读卡器，再独占连接。无法唯一匹配时会停止访问。
2. 根据提示输入 OATH 访问密码或独立的 OTP PIN。请勿猜测 PIN，目标固件的 OTP PIN 只有 3 次尝试机会，与 FIDO PIN 相互独立。
3. 选择 **添加账户**。粘贴 `otpauth://totp/…`、`otpauth://hotp/…` 链接，或手动填写 Base32 密钥和账户参数。核对名称、类型、算法、位数、周期或初始计数器，可选按键确认。预览并确认后才写入密钥，遇到同名账户会阻止覆盖。
4. TOTP 选择 **生成验证码**，验证码和倒计时会显示在对应账户行内。点击旁边的图标可复制或隐藏验证码，周期结束后自动隐藏。名称过长时，将鼠标悬停在名称上可查看完整内容。如果验证失败，请检查电脑时间。HOTP 选择 **生成下一码**，每次请求都会推进设备计数器，因此需要单独确认。操作超时时计数可能已推进，应用不会自动重试。
5. 点击 **复制** 时，应用会请求 Windows 禁用本次剪贴板历史和跨设备同步。本机其他程序仍能读取剪贴板，用完请清空。点击 **…** 可重命名或删除。删除无法撤销，也不会关闭网站的双重验证。

支持 SHA-1、SHA-256、SHA-512，6 至 8 位验证码，以及解码后最多 64 字节的密钥。TOTP 默认周期为 30 秒，自定义周期采用 `秒数/名称` 前缀。带密码库附加数据或不支持的类型仅供查看。导入时原始密钥会经过本机，应用不会将其写入磁盘，也不从设备回读。

> [!IMPORTANT]
> 锁定应用不会为设备添加保护。在 **安全设置 → OATH PIN** 中可为所有 OATH 账户设置或更改 YKOATH 访问密码。新密码至少需要 6 个字符，可使用 6 位数字。请保留恢复方式。固件 v8.4 写入访问密码时会清除已有的独立 OTP PIN。检测到独立 OTP PIN 保护时，应用会禁用此操作。如果曾设置独立的 OTP PIN，请勿在此更改访问保护。

### 硬件状态

打开 **设备信息 → 读取状态**，查看 RP2350 构建号、Flash 和数据区用量、文件数、安全启动与锁定标志、LED、USB 接口配置及 OTP 槽位状态。四个 OTP 槽位与 OATH 账户相互独立。此页面只发送应用选择和状态读取请求，固件可能在选中应用时迁移旧记录。应用不提供固件升级、OTP 熔丝编程、槽位写入或启动策略更改。 如果已解锁 OATH，请先点击工具栏的 **锁定** 以释放智能卡读卡器。

## FIDO PIN 尝试次数与隐私

计数由**安全密钥本身**保存，所有应用和电脑共用。PicoManager 通过 `fido_dev_get_retry_count` 读取次数，输入错误后不会自动重试。以下规则适用于目标固件 v8.4，其他版本可能不同。

- 默认上限为 **8 次**。在次数耗尽前成功验证 PIN，可将计数恢复至上限。
- 同一次通电连续输错 3 次会临时锁定。重新插拔可以再试，但不会补回次数。之后再输错一次就可能再次临时锁定。
- 次数归零后，设备拒绝验证和更改 PIN。锁定本身不会自动清空凭据。恢复使用通常需要重置 FIDO，这会**清除设备上的 FIDO 凭据并使原有注册失效**。请先通过其他方式恢复各个账户的访问权限。

### 屏幕捕获保护

PicoManager 在显示窗口前通过 [Windows 窗口捕获保护接口](https://learn.microsoft.com/zh-cn/windows/win32/api/winuser/nf-winuser-setwindowdisplayaffinity) 设置 `WDA_EXCLUDEFROMCAPTURE`。如果 Windows 拒绝设置，应用会关闭。支持该机制的截图、录屏和屏幕共享工具会跳过整个窗口，本机仍可正常使用。

检测到 Windows 远程桌面或会话远控时，应用不会打开窗口。若在使用中检测到远程接入，应用会隐藏窗口、关闭对话框并锁定通行密钥和 OATH。返回本机后，窗口以锁定状态恢复。已发送给密钥的操作仍可能完成，请先核实结果，再决定是否重复写入或生成下一条 HOTP。

部分远控软件和录屏工具可能忽略 Windows 的捕获保护。剪贴板内容、外部摄像头拍摄也不在保护范围内。建议先用测试账户在共享接收端检查实际效果。

### 会话锁定

在 **安全设置 → 自动锁定** 中选择 30 秒、1 分钟、2 分钟（默认）或 5 分钟。应用会在本机保存该选项。从首次解锁开始计时，切换窗口、切换页面或解锁另一个功能都不会重置计时。到时会关闭当前对话框，同时锁定通行密钥和 OATH。

点击工具栏的 **锁定** 可立即锁定两项功能。退出应用、拔出密钥或切换设备时也会清除两边的会话。设置页只展示 PIN 保护状态，不显示 PIN 明文。

应用不会上传或持久化 PIN 和账户列表，也不导出私钥。原生 PIN 缓冲区用完即清零，托管字符串可能保留到垃圾回收时。

## 自动发布

将 `Desktop/Desktop.csproj` 中的版本号更新为新的三段数字版本（如 `1.2.3`）并推送到 `main`，即可触发 [Release Windows x64](https://github.com/coolwindX/PicoManager/actions/workflows/release.yml)。工作流在测试、资源检查和 SHA-256 校验通过后，创建对应的 `v1.2.3` 标签并发布无签名 ZIP 和校验文件。已有标签会跳过。也可以在 Actions 中选择 `main` 手动运行工作流，发布尚未打标签的版本。GitHub 构建无需签名凭据。

## 从源码构建

在 Windows 上安装 [.NET 8 SDK](https://dotnet.microsoft.com/download/dotnet/8.0)、Windows SDK 和 Python 3。使用 PowerShell 执行以下命令。

```powershell
git clone https://github.com/coolwindX/PicoManager.git
cd PicoManager
python prepare.py
dotnet run --project Tests -c Release
dotnet build Desktop -c Debug -r win-x64
Start-Process .\Desktop\bin\Debug\net8.0-windows10.0.19041.0\win-x64\PicoManager.exe -Verb RunAs
```

`prepare.py` 会校验 Yubico 官方 libfido2 1.17.0 Windows 压缩包的 SHA-256，再提取四个 x64 DLL 到 `native/`。也可用 Visual Studio 打开 `PicoManager.sln`，将 **Desktop** 设为启动项目。

### 测试与打包

- `dotnet run --project Tests -c Release` 运行托管测试，使用模拟智能卡响应验证 RFC 4226/6238 样例、OATH 身份验证、写入、分页和硬件状态解析。仍需另行验证 Windows CCID 实机通信。Linux 下还会用 `cc` 编译模拟 libfido2 的测试库，无需真机即可验证设备筛选、PIN 错误、断连、容量、改名和删除。
- 在 Windows 管理员 PowerShell 中运行 `.\Tests\Smoke.ps1 -Exe 'C:\path\to\PicoManager.exe'`，在本机桌面检查窗口捕获保护标志（0x11）、WinUI 标题栏、窗口激活、首页加载与首次设备扫描。此测试要求系统支持自定义标题栏。
- 在 Linux x64 上打包需安装 .NET 8 SDK、Python 3、C 编译器和支持 MSXML 的 Wine。将 `MAKEPRI_EXE` 设为 Windows SDK x64 版 `makepri.exe` 的绝对路径（已测试 10.0.19041.1）。若启动命令不是 `wine64`，请设置 `WINE64`。运行 `python3 release.py` 即可测试、发布、校验资源并生成 `dist/PicoManager-1.2.2-win-x64-unsigned.zip` 和对应的 `.sha256` 文件。默认无需签名工具或证书。

实机验收建议连接两把密钥，核实操作仅影响所选设备。使用测试账户，将 TOTP 与另一款验证器的结果比对，检查按键确认、重命名和重新插入后的持久性，最后只删除测试账户。确认 HOTP 每次手动生成只推进一次，检查添加账户时切换窗口能否保留对话框，并确认手动锁定、到达时限和拔出密钥均会清除两边的会话。不要故意输错 PIN。

## 常见问题

- **无法连接 CCID** — 检查设备管理器中的智能卡读卡器、Windows 智能卡服务和固件的 CCID 接口。通行密钥使用独立的 HID 接口。

- **找不到设备** — 核对 USB 标识、固件和管理员权限，关闭其他占用密钥的软件，重新插拔后点击**刷新**。单次原生调用可能需要约 30 秒。
- **启动闪退** — 解压到全新目录，运行应用包中的 **Diagnose.cmd**。下次启动会覆盖 `%LOCALAPPDATA%\PicoManager\startup.log`，请及时保存。若 UAC 使用其他管理员账户，请到该账户的用户目录查找。没有日志时，检查 Windows 应用程序事件日志。
- **单独检查窗口启动** — 在应用目录中运行 `Start-Process .\PicoManager.exe -ArgumentList '--minimal' -Verb RunAs`。正常情况下会出现空白窗口，此模式会跳过控件资源、主界面和 USB 访问。

## 参与贡献

欢迎[提交 Issue](https://github.com/coolwindX/PicoManager/issues)，请附 Windows 内部版本、固件版本和复现步骤。提交前请从报告和截图中移除密钥、配置链接、验证码、PIN、凭据 ID 和账户信息。提交拉取请求前请运行测试，并说明使用备用密钥和测试账户完成了哪些实机验证。

## 许可证与致谢

PicoManager 采用 [GNU GPL v3](LICENSE) 许可证。第三方许可见 [Notices](Notices/)。本项目独立开发，功能设计参考 [PicoKey App](https://www.picokeys.com/picokeyapp/) 和 [FIDO CTAP 规范](https://fidoalliance.org/specifications/)。
