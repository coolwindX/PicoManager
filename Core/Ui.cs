namespace PicoManager;

// Keep both translations together. Only UI text is localized, never user or protocol data.
public static class Ui
{
    private static bool Chinese => LanguageSettings.Current.Chinese;

    // BoardInfo
    public static string BoardUnsupported =>
        Chinese ? "当前设备不支持 RP2350 Pico FIDO v8.4 扩展信息。"
                : "This key does not support extended status for RP2350 Pico FIDO v8.4.";
    public static string BadBoardStatus =>
        Chinese ? "固件返回的存储或启动状态无效。"
                : "The firmware returned invalid storage or boot information.";
    public static string BadSlot => Chinese ? "OTP 槽位响应格式错误。" : "Invalid OTP slot response.";
    public static string PartialConfig => Chinese ? "配置响应不完整。" : "The configuration response is incomplete.";
    public static string Brightness(byte level) => Chinese ? $"亮度 {level} / 15" : $"Brightness {level} / 15";
    public static string Off => Chinese ? "关闭" : "Off";
    public static string LedDriver(byte driver) => Chinese ? $"驱动 {driver}" : $"Driver {driver}";
    public static string Keyboard => Chinese ? "键盘" : "Keyboard";
    public static string Network => Chinese ? "网络" : "Network";
    public static string FirmwareDefault => Chinese ? "使用固件默认值" : "Firmware default";
    public static string NotReported => Chinese ? "未报告" : "Not reported";
    public static string SlotUnavailable => Chinese ? "未启用或不可用" : "Disabled or unavailable";
    public static string Unconfigured => Chinese ? "未配置" : "Not configured";
    public static string ButtonSlot => Chinese ? "已配置 · 按键触发" : "Configured · Button required";
    public static string Configured => Chinese ? "已配置" : "Configured";

    // Models
    public static string Unnamed => Chinese ? "未命名账户" : "Unnamed account";
    public static string PinIncorrect =>
        Chinese ? "PIN 不正确，已停止操作。请先查看剩余尝试次数。"
                : "Incorrect PIN. Check the remaining attempts before trying again.";
    public static string PinBlocked =>
        Chinese ? "PIN 已锁定。请勿继续尝试，请先确认各个网站的备用登录方式。"
                : "PIN blocked. Stop trying and check your backup sign-in methods for each site.";
    public static string PinTemporary =>
        Chinese ? "PIN 已暂时锁定。请重新插入安全密钥后再试。"
                : "PIN temporarily blocked. Reconnect the key before trying again.";
    public static string PinExpired => Chinese ? "PIN 授权失效，请重新验证。" : "PIN authorization expired. Verify your PIN again.";
    public static string PinRequired => Chinese ? "设备需要 PIN，请前往“安全设置”。" : "This key needs a PIN. Open Security settings.";
    public static string PinPolicy => Chinese ? "PIN 不符合设备策略，请更换 PIN。" : "Choose a PIN that meets the device policy.";
    public static string CredentialMissing =>
        Chinese ? "设备上已找不到此凭据，请重新读取列表。"
                : "This credential is no longer on the key. Reload the list.";
    public static string Rejected =>
        Chinese ? "设备拒绝了请求，请检查安全策略。"
                : "The key rejected the request. Check its security policy.";
    public static string Timeout =>
        Chinese ? "设备响应超时，请检查连接，必要时按下设备确认键。"
                : "The key timed out. Check the connection and press the confirmation button if needed.";
    public static string Busy => Chinese ? "设备正忙，请关闭其他正在使用安全密钥的程序。" : "The key is busy. Close other apps that are using it.";
    public static string Communication =>
        Chinese ? "无法与安全密钥通信，请检查 USB 连接和管理员权限。"
                : "Cannot reach the key. Check the USB connection and administrator privileges.";
    public static string BadResponse =>
        Chinese ? "无法解析设备返回的数据，固件或凭据算法可能不兼容。"
                : "Cannot read the response. The firmware or credential algorithm may be incompatible.";
    public static string FidoError(int code) =>
        Chinese ? $"安全密钥操作失败（libfido2 错误码 {code}）。"
                : $"Security key operation failed (libfido2 error {code}).";
    public static string InvalidPin =>
        Chinese ? "请输入有效的设备 PIN，最多 63 个 UTF-8 字节。"
                : "Enter a valid FIDO PIN of up to 63 UTF-8 bytes.";
    public static string PinMismatch => Chinese ? "两次输入的新 PIN 不一致。" : "The new PINs do not match.";
    public static string ShortPin(int minimum) =>
        Chinese ? $"新 PIN 至少需要 {minimum} 个字符。"
                : $"The new PIN must contain at least {minimum} characters.";
    public static string SamePin => Chinese ? "请使用与当前 PIN 不同的新 PIN。" : "Choose a PIN different from your current PIN.";
    public static string InvalidName =>
        Chinese ? "名称不能为空、包含控制字符或超过 64 个 UTF-8 字节。"
                : "Enter a nonblank name of up to 64 UTF-8 bytes without control characters.";

    // OathAccount
    public static string Unknown => Chinese ? "未知" : "Unknown";
    public static string NamePeriod => Chinese ? "名称不能改变验证码周期。" : "The name cannot change the code period.";
    public static string InvalidUri =>
        Chinese ? "请输入完整的 otpauth://totp/ 或 otpauth://hotp/ 链接。"
                : "Enter a complete otpauth://totp/ or otpauth://hotp/ link.";
    public static string UriParameters => Chinese ? "链接包含重复或不完整的参数。" : "The link has duplicate or incomplete parameters.";
    public static string IssuerMismatch => Chinese ? "链接中的发行方不一致。" : "The issuers in the link do not match.";
    public static string UriUnsupported => Chinese ? "此链接包含不支持的验证码参数。" : "The link contains unsupported code settings.";
    public static string InvalidAlgorithm => Chinese ? "仅支持 SHA1、SHA256 和 SHA512。" : "Choose SHA1, SHA256 or SHA512.";
    public static string InvalidDigits => Chinese ? "验证码须为 6、7 或 8 位。" : "Codes must have 6, 7 or 8 digits.";
    public static string InvalidCounter => Chinese ? "请填写有效的 HOTP 初始计数器。" : "Enter a valid starting counter for HOTP.";
    public static string InvalidPeriod => Chinese ? "周期须为 1 至 86400 秒。" : "The period must be between 1 and 86,400 seconds.";
    public static string NumericPrefix =>
        Chinese ? "名称不能以数字和斜杠开头。"
                : "The name cannot start with digits followed by a slash.";
    public static string BadSecret =>
        Chinese ? "请输入有效的 Base32 密钥，解码后最多 64 字节。"
                : "Enter a valid Base32 secret of up to 64 decoded bytes.";
    public static string BadBase32 => Chinese ? "Base32 密钥只能包含 A–Z 和 2–7。" : "Base32 secrets may contain only A–Z and 2–7.";
    public static string BadBase32End =>
        Chinese ? "Base32 密钥末尾无效，请检查是否粘贴完整。"
                : "Invalid Base32 ending. Check that you pasted the entire secret.";

    // OathSession
    public static string BadApplet =>
        Chinese ? "未识别为 Pico FIDO v8.4 的 OATH 应用。"
                : "The OATH applet does not match Pico FIDO v8.4.";
    public static string InvalidOath =>
        Chinese ? "设备返回的 OATH 数据不完整或格式不支持。"
                : "The key returned incomplete or unsupported OATH data.";
    public static string CheckOath => Chinese ? "请检查 OATH 验证信息。" : "Check your OATH credentials.";
    public static string MutualAuth => Chinese ? "设备未通过 OATH 双向验证。" : "OATH mutual authentication failed.";
    public static string PasswordMismatch => Chinese ? "两次输入的密码不一致。" : "The passwords do not match.";
    public static string ShortOathPin(int minimum) =>
        Chinese ? $"OATH PIN 至少需要 {minimum} 个字符，最多 127 个 UTF-8 字节。"
                : $"Use at least {minimum} characters and at most 127 UTF-8 bytes for the OATH PIN.";
    public static string CannotChange =>
        Chinese ? "不能更改使用 OTP PIN 的密钥。"
                : "This key uses a separate OTP PIN. Its protection cannot be changed here.";
    public static string StaleAccount => Chinese ? "账户不可操作或列表已过期。" : "This account is unavailable or the list has expired.";
    public static string AccountsChanged =>
        Chinese ? "设备上的账户已变化，请重新读取。"
                : "The accounts on the key have changed. Reload the list.";
    public static string DuplicateAccount =>
        Chinese ? "已存在同名账户，已阻止覆盖。"
                : "An account with this name already exists. It was not overwritten.";
    public static string OathFull => Chinese ? "OATH 账户数量已达上限。" : "The key has reached its OATH account limit.";
    public static string WriteMismatch =>
        Chinese ? "写入后的账户列表与预期不符，请重新连接并核对。"
                : "The account list differs from the expected result. Reconnect and check it before continuing.";

    // PicoKey
    public static string UsbMismatch => Chinese ? "设备 USB 标识不匹配。" : "The USB IDs do not match.";
    public static string GuidMismatch =>
        Chinese ? "设备 AAGUID 与 PICO FIDO 不符，已阻止访问。"
                : "Access blocked. The AAGUID does not match PICO FIDO.";
    public static string MissingFido => Chinese ? "设备未报告有效的 FIDO 功能。" : "The key did not report valid FIDO capabilities.";
    public static string MissingPinStatus => Chinese ? "设备未报告 PIN 支持状态。" : "The key did not report PIN support.";
    public static string CheckManagement =>
        Chinese ? "请先检查设备 PIN 和凭据管理支持状态。"
                : "Check the FIDO PIN and credential management support first.";
    public static string MissingSite => Chinese ? "设备返回了空的网站标识。" : "The key returned an empty site ID.";
    public static string MissingData => Chinese ? "凭据数据不完整。" : "Credential data is incomplete.";
    public static string CountMismatch =>
        Chinese ? "凭据数量与设备报告不一致，请重新读取。"
                : "The credential count does not match the device report. Reload the list.";
    public static string ListExpired => Chinese ? "列表已过期，请重新读取后操作。" : "The list has expired. Reload it before continuing.";
    public static string UnsafeRename =>
        Chinese ? "无法确认此凭据使用稳定密钥，已禁止改名。"
                : "Renaming is disabled because the credential may not retain the same key.";
    public static string PinChanged => Chinese ? "PIN 状态已变化，请检查设备。" : "PIN status changed. Check the device.";
    public static string InvalidId => Chinese ? "设备返回的标识无效。" : "The key returned an invalid identifier.";

    // SmartCard
    public static string NoReader =>
        Chinese ? "未找到与所选密钥匹配的 CCID 接口。请检查智能卡读卡器驱动和固件的 CCID 设置。"
                : "No matching CCID reader found. Check the smart card driver and the firmware’s CCID settings.";
    public static string HidMismatch =>
        Chinese ? "无法核对 HID 设备实例，请重新连接密钥。"
                : "Cannot verify the HID device. Reconnect the key.";
    public static string ReaderChanged =>
        Chinese ? "读卡器已更换或协议不匹配，已停止访问。"
                : "Access stopped because the reader changed or the protocol did not match.";
    public static string SmartCardService =>
        Chinese ? "请检查 Windows 智能卡服务（SCardSvr）是否正在运行。"
                : "Check that the Windows Smart Card service (SCardSvr) is running.";
    public static string ReaderBusy =>
        Chinese ? "读卡器正被占用，请关闭其他管理工具后重试。"
                : "The reader is busy. Close other management tools and try again.";
    public static string CardDisconnected(uint code) =>
        Chinese ? $"智能卡连接中断（0x{code:X8}）。请重新连接并检查操作结果，避免重复写入。"
                : $"Smart card disconnected (0x{code:X8}). Reconnect and check the result before repeating any write.";
    public static string CardLength => Chinese ? "智能卡响应长度错误。" : "Invalid smart card response length.";
    public static string OathLocked =>
        Chinese ? "OATH 未解锁或 OTP PIN 错误。请勿反复尝试。"
                : "OATH is locked or the OTP PIN is incorrect. Avoid repeated attempts.";
    public static string ConfirmationMissing =>
        Chinese ? "未检测到按键确认，或设备状态不允许此操作。"
                : "No button press detected, or the device cannot perform this operation now.";
    public static string OathChanged =>
        Chinese ? "账户已变化或 OATH 密码不正确，请重新读取。"
                : "The account changed or the OATH password is incorrect. Reload the list.";
    public static string UnsupportedCommand =>
        Chinese ? "固件未启用此智能卡应用或命令。"
                : "The firmware has not enabled this applet or command.";
    public static string StorageFull => Chinese ? "密钥存储空间不足。" : "The key has insufficient storage.";
    public static string CardStatus(ushort status) =>
        Chinese ? $"设备返回状态 {status:X4}。若刚执行写入，请先核对设备状态。"
                : $"Device status {status:X4}. If you just wrote data, check the result before continuing.";
    public static string CommandLength => Chinese ? "命令长度超限。" : "Command too long.";
    public static string CardResponse => Chinese ? "智能卡响应无效。" : "Invalid smart card response.";
    public static string TooManyPages => Chinese ? "智能卡分页过多。" : "Too many pages in the smart card response.";

    // App
    public static string Diagnostics =>
        Chinese ? "PICO FIDO · WinUI 3 诊断窗口（空白为正常）"
                : "PICO FIDO · WinUI 3 diagnostics (a blank window is normal)";

    // BoardView
    public static string ReadStatus => Chinese ? "读取状态" : "Read status";
    public static string UpdateStatus => Chinese ? "更新状态" : "Update status";
    public static string ReadingStatus => Chinese ? "读取设备状态…" : "Reading device status…";
    public static string Hardware => Chinese ? "硬件与存储" : "Hardware and storage";
    public static string ReaderInUse =>
        Chinese ? "OATH 会话正在使用智能卡接口。请先点击上方的“锁定”再读取硬件状态。"
                : "OATH is using the smart card reader. Select Lock above before reading hardware status.";
    public static string HardwareHint =>
        Chinese ? "通过智能卡接口读取存储用量、启动保护和 OTP 槽位的状态。"
                : "Read storage usage, secure boot and OTP slot status over the smart card interface.";
    public static string DataPool => Chinese ? "设备数据区" : "Device storage";
    public static string Files(uint count) => Chinese ? $"{count} 个文件" : $"Files · {count}";
    public static string Space(string used, string free, string total) =>
        Chinese ? $"已用 {used}    ·    可用 {free}    ·    总计 {total}"
                : $"{used} used    ·    {free} free    ·    {total} total";
    public static string Build(uint number) => Chinese ? $"RP2350  ·  构建 {number}" : $"RP2350  ·  Build {number}";
    public static string Flash(string flash, string firmware) =>
        Chinese ? $"Flash {flash}    ·    固件 {firmware}"
                : $"Flash {flash}    ·    Firmware {firmware}";
    public static string SecureBoot => Chinese ? "安全启动" : "Secure boot";
    public static string Enabled => Chinese ? "已启用" : "Enabled";
    public static string Disabled => Chinese ? "未启用" : "Disabled";
    public static string BootLocked => Chinese ? "    ·    启动配置已锁定" : "    ·    Boot configuration locked";
    public static string BootUnlocked => Chinese ? "    ·    启动配置未锁定" : "    ·    Boot configuration unlocked";
    public static string Led => Chinese ? "LED 配置" : "LED settings";
    public static string UsbInterfaces => Chinese ? "USB 接口配置" : "USB interfaces";
    public static string FirmwareAllowed => Chinese ? "（固件允许的接口）" : " (allowed by firmware)";
    public static string Slots => Chinese ? "OTP 槽位" : "OTP slots";
    public static string Slot(int number, string state) => Chinese ? $"槽位 {number}   {state}" : $"Slot {number}   {state}";

    // Dialogs
    public static string Cancel => Chinese ? "取消" : "Cancel";
    public static string UnlockPasskeys => Chinese ? "解锁通行密钥" : "Unlock passkeys";
    public static string RemainingAttempts(string attempts) =>
        Chinese ? $"剩余尝试次数  ·  {attempts}"
                : $"Attempts left  ·  {attempts}";
    public static string ReadCredentials => Chinese ? "读取凭据" : "Read credentials";
    public static string ReadingCredentials => Chinese ? "正在读取凭据…" : "Reading credentials…";
    public static string CurrentPin => Chinese ? "当前 FIDO PIN" : "Current FIDO PIN";
    public static string NewPin => Chinese ? "新 FIDO PIN" : "New FIDO PIN";
    public static string ConfirmPin => Chinese ? "确认新 FIDO PIN" : "Confirm new FIDO PIN";
    public static string ChangeFido => Chinese ? "更改 FIDO PIN" : "Change FIDO PIN";
    public static string SetFido => Chinese ? "设置 FIDO PIN" : "Set FIDO PIN";
    public static string PinHint(int minimum) =>
        Chinese ? $"至少 {minimum} 个字符，最多 63 个 UTF-8 字节。请妥善保管，应用无法找回 PIN。"
                : $"Use at least {minimum} characters and at most 63 UTF-8 bytes. Keep your PIN safe. The app cannot recover it.";
    public static string Save => Chinese ? "保存" : "Save";
    public static string SavingPin => Chinese ? "正在保存 PIN…" : "Saving PIN…";
    public static string SavedPin => Chinese ? "PIN 已保存" : "PIN saved";
    public static string NewPinHint => Chinese ? "请使用新 FIDO PIN 解锁通行密钥。" : "Use your new FIDO PIN to unlock passkeys.";
    public static string CredentialDetails => Chinese ? "凭据详情" : "Credential details";
    public static string Account => Chinese ? "账户" : "Account";
    public static string NotProvided => Chinese ? "未提供" : "Not provided";
    public static string DisplayName => Chinese ? "显示名称" : "Display name";
    public static string CredentialId => Chinese ? "凭据 ID" : "Credential ID";
    public static string LegacyId =>
        Chinese ? "旧版或未知格式，不能安全改名。凭据 ID"
                : "Legacy or unknown format. Renaming is unsafe. Credential ID";
    public static string EditNames => Chinese ? "编辑名称" : "Edit names";
    public static string Delete => Chinese ? "删除" : "Delete";
    public static string AccountName => Chinese ? "账户名称" : "Account name";
    public static string DeleteWarning =>
        Chinese ? "将从设备永久删除此通行密钥，无法撤销。请先确认可用其他方式登录该网站。"
                : "This permanently deletes the passkey from your key. Make sure you can sign in to this site another way first.";
    public static string RenameHint =>
        Chinese ? "仅更改安全密钥记录的名称，不改变网站账户。"
                : "This updates only the names stored on the key. Your website account stays the same.";
    public static string DeletePasskey => Chinese ? "确认删除通行密钥？" : "Delete this passkey?";
    public static string DeleteForever => Chinese ? "永久删除" : "Delete permanently";
    public static string Deleting => Chinese ? "正在删除凭据…" : "Deleting credential…";
    public static string SavingNames => Chinese ? "正在保存名称…" : "Saving names…";
    public static string PasskeyDeleted => Chinese ? "通行密钥已删除" : "Passkey deleted";
    public static string NamesUpdated => Chinese ? "名称已更新" : "Names updated";
    public static string ListLocked =>
        Chinese ? "列表已锁定，重新解锁可查看设备最新状态。"
                : "List locked. Unlock again to see the latest data on the key.";

    // MainWindow
    public static string NoDevice => Chinese ? "未选择设备" : "No device selected";
    public static string Detecting => Chinese ? "正在检测" : "Detecting…";
    public static string Passkeys => Chinese ? "通行密钥" : "Passkeys";
    public static string Settings => Chinese ? "安全设置" : "Security settings";
    public static string DeviceInfo => Chinese ? "设备信息" : "Device info";
    public static string WindowTitle => Chinese ? "PICO FIDO  ·  凭据管理器" : "PICO FIDO  ·  Credential Manager";
    public static string Lock => Chinese ? "锁定" : "Lock";
    public static string Refresh => Chinese ? "刷新" : "Refresh";
    public static string AutoLocked => Chinese ? "已自动锁定" : "Locked automatically";
    public static string LockExpired(string interval) =>
        Chinese ? $"已达到设置的 {interval} 时限，请重新解锁。"
                : $"The {interval} limit has been reached. Unlock to continue.";
    public static string Failed => Chinese ? "操作未完成" : "Operation incomplete";
    public static string MissingLibrary =>
        Chinese ? "无法加载 libfido2，请完整解压 x64 发布包，并安装 Microsoft Visual C++ x64 运行库。"
                : "Cannot load libfido2. Extract the entire x64 package and install the Microsoft Visual C++ x64 Redistributable.";
    public static string Retry =>
        Chinese ? "请刷新设备后重试。若刚执行写入，请先核对设备上的实际状态。"
                : "Refresh the device and try again. If you just wrote data, check the result first.";
    public static string Refreshing => Chinese ? "正在刷新设备状态…" : "Refreshing device status…";
    public static string Connecting => Chinese ? "正在连接安全密钥" : "Connecting to key…";
    public static string Disconnected => Chinese ? "未连接" : "Disconnected";
    public static string Connected => Chinese ? "已连接  ·  " : "Connected  ·  ";
    public static string Manager => Chinese ? "凭据管理器" : "Credential Manager";
    public static string SelectKey => Chinese ? "选择一把安全密钥" : "Choose a security key";
    public static string ConnectPico => Chinese ? "连接 PICO FIDO" : "Connect a PICO FIDO key";
    public static string SelectHint =>
        Chinese ? "请从上方选择要管理的设备。编号来自本机 USB 路径。"
                : "Select a key above. Its identifier comes from the local USB path.";
    public static string ConnectHint =>
        Chinese ? "请将运行 PICO FIDO 固件的安全密钥插入 USB 接口。连接后会自动识别设备。"
                : "Plug a security key running PICO FIDO firmware into a USB port. It will appear here automatically.";
    public static string RetryDetection => Chinese ? "重新检测" : "Detect again";
    public static string Interfaces => Chinese ? "支持的接口" : "Supported interface";
    public static string Local => Chinese ? "本地管理" : "Local management";
    public static string Privacy =>
        Chinese ? "PIN 仅用于本次操作，应用不会保存账户列表或导出私钥。"
                : "The PIN is used only for this operation. The app does not save account lists or export private keys.";
    public static string NoManagement => Chinese ? "固件未启用凭据管理" : "Credential management is disabled";
    public static string FidoBlocked => Chinese ? "FIDO PIN 已锁定" : "FIDO PIN blocked";
    public static string UpdatePin => Chinese ? "需要更新 PIN" : "PIN change required";
    public static string VerifyPin => Chinese ? "验证 PIN 查看凭据" : "Verify your PIN to view passkeys";
    public static string UnlockCredentials => Chinese ? "解锁凭据" : "Unlock passkeys";
    public static string PasskeyHint(string interval) =>
        Chinese ? $"查看保存在这把安全密钥上的网站和账户。解锁 {interval} 后自动锁定。"
                : $"View the sites and accounts stored on this key. The app locks {interval} after you unlock it.";
    public static string FinishSetup =>
        Chinese ? "请前往安全设置查看设备状态，完成设置后再读取通行密钥。"
                : "Open Security settings to check the key and finish setup before reading passkeys.";
    public static string FidoRetries => Chinese ? "FIDO PIN 剩余尝试次数" : "FIDO PIN attempts left";
    public static string Discoverable =>
        Chinese ? "这里只显示可发现凭据。请在对应网站的安全设置中创建新的通行密钥。"
                : "Only discoverable credentials appear here. Create new passkeys in each site’s security settings.";
    public static string Sites => Chinese ? "网站" : "Sites";
    public static string Available => Chinese ? "剩余可用" : "Free slots";
    public static string NoPasskeys => Chinese ? "还没有通行密钥" : "No passkeys yet";
    public static string CreatePasskey =>
        Chinese ? "在网站上添加通行密钥时，选择 USB 安全密钥。"
                : "Choose USB security key when adding a passkey on a website.";
    public static string SearchPasskeys =>
        Chinese ? "搜索网站、账户、显示名称或凭据 ID"
                : "Search sites, accounts, display names or credential IDs";
    public static string NoMatches => Chinese ? "没有符合条件的通行密钥。" : "No matching passkeys.";
    public static string NotSet => Chinese ? "尚未设置" : "Not set";
    public static string ZeroLeft => Chinese ? "0 次，FIDO PIN 已锁定" : "0 attempts left. FIDO PIN blocked.";
    public static string OneLeft =>
        Chinese ? "仅剩 1 次，再次输错将锁定 PIN"
                : "One attempt left. Another incorrect entry will block your PIN.";
    public static string Attempts(int count) => Chinese ? $"{count} 次" : $"{count} attempts";
    public static string Unreported => Chinese ? "设备未报告" : "The key did not report a value";
    public static string Firmware(string version) =>
        Chinese ? $"固件 {version}   ·   USB HID"
                : $"Firmware {version}   ·   USB HID";
    public static string ManagePasskeys => Chinese ? "管理通行密钥" : "Manage passkeys";
    public static string UsbId => Chinese ? "USB 标识" : "USB IDs";
    public static string Management => Chinese ? "凭据管理" : "Credential management";
    public static string SupportsCtap => Chinese ? "支持 CTAP2 Credential Management" : "Supports CTAP2 Credential Management";
    public static string DeviceHint =>
        Chinese ? "设备编号由当前 USB 路径生成，仅用于区分连接的设备。AAGUID 表示认证器型号，不能证明设备真伪。"
                : "Device IDs come from local USB paths and distinguish connected keys. The AAGUID identifies the model but cannot prove authenticity.";

    // OathDialogs
    public static string NameTaken => Chinese ? "该名称已存在，请使用其他名称。" : "This name is already in use. Choose a different name.";
    public static string NewOathPin => Chinese ? "新 OATH PIN（访问密码）" : "New OATH PIN (access password)";
    public static string ConfirmOathPin => Chinese ? "确认 OATH PIN" : "Confirm OATH PIN";
    public static string SetOath => Chinese ? "设置 OATH PIN" : "Set OATH PIN";
    public static string ChangeOath => Chinese ? "更改 OATH PIN" : "Change OATH PIN";
    public static string OathPinHint(int minimum) =>
        Chinese ? $"至少 {minimum} 个字符，可使用 6 位数字。密码适用于这把密钥的所有 OATH 账户，与 FIDO PIN 无关。请先备份恢复码，忘记密码可能导致所有验证码无法使用。"
                : $"Use at least {minimum} characters. A six-digit PIN is accepted. This protects all OATH accounts independently of the FIDO PIN. Save your recovery codes first. If you forget this password you may lose access to all codes.";
    public static string OtpWarning =>
        Chinese ? "v8.4 写入访问密码会撤销已有的 OTP PIN。如果曾设置独立 OTP PIN，请取消。"
                : "Firmware v8.4 removes the existing OTP PIN when you set an access password. Cancel if you previously set a separate OTP PIN.";
    public static string SaveLock => Chinese ? "保存并锁定" : "Save and lock";
    public static string SavingOath => Chinese ? "正在保存 OATH 密码…" : "Saving OATH password…";
    public static string LockedOath => Chinese ? "OATH 已锁定" : "OATH locked";
    public static string VerifyOath => Chinese ? "请重新读取账户并用新密码验证。" : "Reload accounts and enter your new password.";
    public static string Secret => Chinese ? "Base32 密钥或 otpauth:// 链接" : "Base32 secret or otpauth:// link";
    public static string Example => Chinese ? "例如 Example:alice" : "For example, Example:alice";
    public static string Type => Chinese ? "类型" : "Type";
    public static string Algorithm => Chinese ? "算法" : "Algorithm";
    public static string Digits => Chinese ? "位数" : "Digits";
    public static string Period => Chinese ? "周期（秒）" : "Period (seconds)";
    public static string Counter => Chinese ? "初始计数器" : "Initial counter";
    public static string RequireTouch => Chinese ? "每次生成前需按下设备按钮" : "Require a button press for each code";
    public static string LinkHint =>
        Chinese ? "粘贴链接时自动使用链接中的账户与参数。请妥善保管原始密钥。"
                : "Pasting a link fills in the account and settings automatically. Keep the original secret safe.";
    public static string AddOath => Chinese ? "添加 OATH 账户" : "Add OATH account";
    public static string Next => Chinese ? "下一步" : "Next";
    public static string CodeDigits(byte digits) => Chinese ? $"  ·  {digits} 位" : $"  ·  {digits} digits";
    public static string StartingAt(ulong counter) => Chinese ? $"初始计数器  ·  {counter}" : $"Initial counter  ·  {counter}";
    public static string SystemTime => Chinese ? "生成时使用电脑的系统时间。" : "Codes use your computer’s clock.";
    public static string Unprotected =>
        Chinese ? "此设备的 OATH 未设置访问保护，持有密钥的人可读取验证码。"
                : "Anyone who has this key can read codes because OATH protection is off.";
    public static string ConfirmWrite => Chinese ? "确认写入安全密钥" : "Save to security key?";
    public static string AddAccount => Chinese ? "添加账户" : "Add account";
    public static string Adding => Chinese ? "正在添加账户…" : "Adding account…";
    public static string AccountAdded => Chinese ? "账户已添加" : "Account added";
    public static string CompleteSetup => Chinese ? "请用新验证码在网站上完成验证。" : "Use a new code to finish verification on the site.";
    public static string ManageOath => Chinese ? "管理 OATH 账户" : "Manage OATH account";
    public static string Rename => Chinese ? "重命名" : "Rename";
    public static string NewName => Chinese ? "新名称" : "New name";
    public static string DeleteAccountWarning =>
        Chinese ? "此操作永久删除密钥上的验证码账户。请先确认备用登录方式或恢复码可用。"
                : "This permanently deletes the code generator from the key. First check that your backup sign-in method or recovery codes work.";
    public static string ConfirmDelete => Chinese ? "确认删除账户？" : "Delete this account?";
    public static string RenameAccount => Chinese ? "重命名账户" : "Rename account";
    public static string Updating => Chinese ? "正在更新账户…" : "Updating account…";
    public static string Success => Chinese ? "操作成功" : "Done";
    public static string AccountRemoved => Chinese ? "账户已删除。" : "Account deleted.";
    public static string NameSaved => Chinese ? "名称已更新。" : "Name updated.";

    // OathView
    public static string OathCodes => Chinese ? "OATH 验证码" : "OATH codes";
    public static string ConnectingOath => Chinese ? "连接 OATH…" : "Connecting to OATH…";
    public static string SeparatePin => Chinese ? "独立 OTP PIN" : "Separate OTP PIN";
    public static string OathPin => Chinese ? "OATH PIN（访问密码）" : "OATH PIN (access password)";
    public static string UnlockOath => Chinese ? "解锁 OATH" : "Unlock OATH";
    public static string OtpPrompt =>
        Chinese ? "请使用独立的 OTP PIN。固件限制尝试次数，请勿输入 FIDO PIN 试错。"
                : "Enter the separate OTP PIN. The firmware limits attempts. Do not try your FIDO PIN.";
    public static string OathPrompt =>
        Chinese ? "请使用此密钥的 OATH 访问密码，应用不会保存密码。"
                : "Enter the OATH access password for this key. The app does not save it.";
    public static string Unlock => Chinese ? "解锁" : "Unlock";
    public static string EnterSecret => Chinese ? "请输入验证信息。" : "Enter your password or PIN.";
    public static string Verifying => Chinese ? "验证 OATH…" : "Verifying OATH…";
    public static string TotpPeriod(int seconds) => Chinese ? $"TOTP  ·  {seconds} 秒" : $"TOTP  ·  {seconds} s";
    public static string Touch => Chinese ? "  ·  按键确认" : "  ·  Button required";
    public static string GenerateOnKey => Chinese ? "在安全密钥上生成验证码" : "Generate codes on your key";
    public static string CodesHint =>
        Chinese ? "查看和管理 TOTP 与 HOTP 账户。需要启用 CCID，已设置访问保护的设备还需单独验证。"
                : "View and manage TOTP and HOTP accounts. Enable CCID first. Protected keys require separate verification.";
    public static string ReadAccounts => Chinese ? "读取账户" : "Read accounts";
    public static string LocalOnly => Chinese ? "仅在本机显示" : "Shown only on this PC";
    public static string OathLockHint(string interval) =>
        Chinese ? $"首次解锁 {interval} 后自动锁定。添加账户时可切换窗口复制并粘贴密钥。"
                : $"The app locks {interval} after the first unlock. You can switch windows to copy and paste a secret while adding an account.";
    public static string ProtectionHint =>
        Chinese ? "OATH 与 FIDO PIN 相互独立。列表锁定仅关闭本次访问，未设保护的密钥仍可被重新读取。"
                : "OATH and FIDO use separate PINs. Locking ends this session. Anyone with an unprotected key can still read its accounts.";
    public static string PasswordVerified => Chinese ? "访问密码已验证" : "Access password verified";
    public static string OtpVerified => Chinese ? "OTP PIN 已验证" : "OTP PIN verified";
    public static string NoProtection => Chinese ? "未设置访问保护" : "No access protection";
    public static string Accounts(int count) => Chinese ? $"账户  ·  {count}" : $"Accounts  ·  {count}";
    public static string NoAccounts => Chinese ? "还没有 OATH 账户" : "No OATH accounts yet";
    public static string SetupHint =>
        Chinese ? "从网站的两步验证设置中获取 Base32 密钥或 otpauth 链接。"
                : "Get a Base32 secret or otpauth link from the site’s two-step verification settings.";
    public static string SearchOath => Chinese ? "搜索发行方或账户" : "Search issuers or accounts";
    public static string ReadOnly => Chinese ? "含附加数据或格式不受支持，仅供查看" : "View only · Extra data or unsupported format";
    public static string NextCode => Chinese ? "生成下一码" : "Next code";
    public static string Generate => Chinese ? "生成验证码" : "Generate code";
    public static string RenameOrDelete => Chinese ? "重命名或删除" : "Rename or delete";
    public static string ManageAccount => Chinese ? "管理账户" : "Manage account";
    public static string NoAccountMatches => Chinese ? "没有符合条件的账户。" : "No matching accounts.";
    public static string GenerateNext => Chinese ? "生成下一条 HOTP？" : "Generate the next HOTP code?";
    public static string CounterWarning =>
        Chinese ? "每次生成都会推进密钥的计数器。请只在网站需要时生成，连续生成可能导致不同步。"
                : "Each code advances the counter on the key. Generate a code only when the site requests one to avoid losing sync.";
    public static string GenerateOnce => Chinese ? "生成一次" : "Generate once";
    public static string PressBoot => Chinese ? "请短按 BOOT" : "Press BOOT";
    public static string Generating => Chinese ? "正在生成验证码…" : "Generating code…";
    public static string Copy => Chinese ? "复制" : "Copy";
    public static string Copied => Chinese ? "已复制验证码" : "Code copied";
    public static string ClipboardHint =>
        Chinese ? "剪贴板内容可被其他本机程序读取。使用后请清空剪贴板。"
                : "Other apps on this PC can read the clipboard. Clear it after use.";
    public static string ClipboardFailed => Chinese ? "无法访问剪贴板" : "Cannot access the clipboard";
    public static string TypeCode => Chinese ? "请手动输入验证码。" : "Enter the code manually.";
    public static string Advanced => Chinese ? "已推进 HOTP 计数器" : "HOTP counter advanced";
    public static string Hide => Chinese ? "隐藏" : "Hide";
    public static string Expired => Chinese ? "已过期" : "Expired";
    public static string Regenerate => Chinese ? "请重新生成验证码。" : "Generate a new code.";
    public static string TimeLeft(long seconds) => Chinese ? $"剩余 {seconds} 秒" : $"{seconds} s left";

    public static string CaptureFailed => Chinese
        ? "Windows 无法启用窗口捕获保护。为避免泄露凭据，应用将关闭。请在本机 Windows 10 版本 2004 或更高版本中重试。"
        : "Windows could not enable screen capture protection. PicoManager will close to protect your credentials. Try again locally on Windows 10 version 2004 or later.";

    // SecurityView
    public static string Language => Chinese ? "界面语言" : "Display language";
    public static string FollowSystem => Chinese ? "跟随系统" : "Use system language";
    public static string LanguageHint => Chinese ? "跟随 Windows 显示语言。未匹配时使用英文。"
        : "Uses the Windows display language when available. Other languages default to English.";
    public static string LanguageSaveFailed => Chinese ? "无法保存语言设置，本次运行仍使用所选语言。"
        : "The language could not be saved. Your selection applies only to this session.";
    public static string Seconds(int seconds) => Chinese ? $"{seconds} 秒" : $"{seconds} seconds";
    public static string Minutes(int minutes) => Chinese ? $"{minutes} 分钟" : $"{minutes} minute{(minutes == 1 ? "" : "s")}";
    public static string LockDuration => Chinese ? "自动锁定时间" : "Auto-lock interval";
    public static string Unsaved => Chinese ? "设置未保存" : "Settings not saved";
    public static string LockSaveFailed =>
        Chinese ? "本次运行已应用新时限，但无法写入本地设置。"
                : "The new interval applies to this session only. Local settings could not be saved.";
    public static string AutoLock => Chinese ? "自动锁定" : "Auto-lock";
    public static string TimerHint =>
        Chinese ? "从首次解锁开始计时。切换窗口或页面不会锁定，也不会重置计时。"
                : "The timer starts at the first unlock. Switching windows or pages keeps the session open without restarting the timer.";
    public static string ConnectForPins =>
        Chinese ? "连接并选择安全密钥后，可管理 FIDO PIN 和 OATH PIN。"
                : "Connect and select a key to manage its FIDO and OATH PINs.";
    public static string ChangePin => Chinese ? "更改 PIN" : "Change PIN";
    public static string SetPin => Chinese ? "设置 PIN" : "Set PIN";
    public static string ChangeRequired => Chinese ? "需要更改" : "Change required";
    public static string Locked => Chinese ? "已锁定" : "Blocked";
    public static string Set => Chinese ? "已设置" : "Set";
    public static string PinState(string state, int minimum) =>
        Chinese ? $"{state}  ·  最少 {minimum} 个字符"
                : $"{state}  ·  At least {minimum} characters";
    public static string LegacyPin =>
        Chinese ? "使用独立 OTP PIN 保护，无法直接改为访问密码。"
                : "Protected by a separate OTP PIN. Switching to a password is unavailable.";
    public static string Checking => Chinese ? "正在读取保护状态…" : "Reading protection status…";
    public static string ViewAccounts => Chinese ? "查看账户" : "View accounts";
    public static string OathMinimum(int minimum) =>
        Chinese ? $"最少 {minimum} 个字符  ·  独立于 FIDO PIN"
                : $"At least {minimum} characters  ·  Independent of your FIDO PIN";
    public static string AlwaysUv => Chinese ? "FIDO 始终验证用户" : "Always verify FIDO users";
    public static string AttemptsHint =>
        Chinese ? "FIDO PIN 的尝试次数由设备保存，重新插拔不会补回。次数耗尽后 PIN 将锁定，重置 FIDO 会清除原有凭据。"
                : "The key stores the remaining FIDO PIN attempts. Reconnecting does not restore them. When attempts run out the PIN is blocked. Resetting FIDO erases existing credentials.";
    public static string ReadingOath => Chinese ? "正在读取 OATH 保护状态…" : "Reading OATH protection status…";
    public static string CheckReader =>
        Chinese ? "无法读取 OATH 状态，请检查智能卡服务和 CCID 接口。"
                : "Cannot read OATH status. Check the smart card service and CCID interface.";
    public static string CannotSetOath => Chinese ? "无法设置 OATH PIN" : "Cannot set OATH PIN";
    public static string PreservedOtp =>
        Chinese ? "检测到独立 OTP PIN，已保留现有保护。"
                : "A separate OTP PIN was detected. Existing protection was preserved.";
}
