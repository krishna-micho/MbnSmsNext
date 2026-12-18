# Changelog

All notable changes to MbnSms Next are recorded here. The format follows
[Keep a Changelog](https://keepachangelog.com/en/1.1.0/), and the project uses
[semantic versioning](https://semver.org/).

[English](CHANGELOG.md) · [简体中文](CHANGELOG.zh-CN.md)

## [2.1.4] — 2026-12-18

### 重启后重复收取旧短信

- 导入去重不再依赖模组的记录号与时间戳：模组的记录号在重新枚举后会变、时间戳在 UTC 与本地时间之间摇摆，导致同一条消息每次开机都被当成新消息写入。现在用 `号码 | 方向 | 正文指纹` 加「同正文在本次导入中的第几次出现」作为身份，只有库里确实不够这么多条时才补写。
- 升级兼容：旧版 `importedIds` 里的键格式直接忽略，改为和库里已有消息比对，因此升级后不会把已存在的内容再导入一遍。
- 修复加载时间：`data.json` 里的 UTC 时间（`…Z`）此前会被 `AdjustToUniversal` 再转一次，界面显示成 UTC 钟点（03:10 而非 11:10）；现在按原始时区解析并统一转本地，历史消息显示恢复正确。
- 接收路径（`WinSms`）：`SmsTextMessage` 与 `ISmsTextMessage` 的 `Timestamp.DateTime` 改为 `LocalDateTime`，与 `SmsTextMessage2` 分支保持一致。

### 数据安全

- `data.json` 保存时用 `File.Replace` 同时留一份 `data.json.bak`；加载失败（JSON 损坏）时自动从 `.bak` 拷回并重试，不再静默重置为空库。
## [2.1.2] — 2026-12-12

### 黑名单

- 设置 → 数据 下方新增「黑名单」卡片：输入号码回车或点「添加」即可拦截，列表里可逐条移除；号码落盘在 `data.json` 的 `settings.blacklist`。
- 命中黑名单的来信只入库：**不弹通知、不播提示音、托盘不闪烁、不计未读**，会话里仍然保留消息内容。
- 会话页三处联动：列表条目显示红色锁图标；打开会话后标题栏出现「拦截此号码 / 解除拦截」按钮，一键切换；切换后立刻刷新列表标记。
- 号码匹配做了归一化（去空格/连字符、忽略 `+` 前缀与国码长度），带国码与不带国码的写法视为同一号码。
- 11 种语言补齐黑名单与历史导入文案（`Settings.Blacklist*`、`Msg.Block*`、`Settings.ImportHistory*`）。

### 最大化右侧黑边

- 2.1.1 给窗口加了 `MaxWidth/MaxHeight = 工作区` 的夹取，导致最大化时窗口仍从 `x=-9` 起算，右边缘落在 1911 处，右边露出约 9px 桌面形成黑边。现已去掉该夹取，只保留 `WindowFix` 的内边距补偿：最大化矩形回到 `-9,-9,1929,1159`，四边内容齐边。

## [2.1.1] — 2026-12-11

### 原生窗口动效

- 窗口从“无边框弹窗”恢复成标准顶层窗口：`WindowStyle=None` 下 WPF 不写 `WS_CAPTION`，DWM 因此把它当成弹窗，最小化 / 还原 / 最大化都没有系统过渡动画。现在启动时补回 `WS_CAPTION | WS_THICKFRAME | WS_SYSMENU | WS_MINIMIZEBOX | WS_MAXIMIZEBOX`，并清掉 `DWMWA_TRANSITIONS_FORCEDISABLED`，三个动作都回到 Windows 默认动效（缩放/淡入淡出与系统设置一致）。
- 顺手修掉无边框窗口最大化的老毛病：系统会把窗口撑到“工作区 + 边框厚度”，四边各裁掉约 7~9 像素。现在最大化时按真实差值给根视觉补内边距，标题栏、右侧面板、底部设备卡都完整可见，任务栏也不再被盖住。
- 还原时内边距清零，窗口回到最大化前的尺寸与位置；`Win+↑/↓/←/→` 贴边、双击标题栏最大化同样走系统路径。
## [2.1.0] — 2026-12-11

### 历史短信导入（PDU 解码）

- 新增 `SmsPdu`：完整的 GSM 03.38 PDU 解析，覆盖 SMS-DELIVER / SMS-SUBMIT、7-bit / 8-bit / UCS2、UDH 分片头、SCTS 时间戳与半字节地址解码。
- 模组（Sierra EM7430）的报文并不守规矩：DCS 标 `0x19`（UDHI 位置位）却没有 UDH、有的 UCS2 正文被标成 GSM7、还有几条在用户数据前多出几字节。因此不再相信 DCS，而是对「0–8 字节头偏移 × 3 种编码」全部尝试，用可读性评分挑选（CJK/假名/谚文/西里尔 +3~2、ASCII +1、罕见 Latin 补充字符与控制符扣分，`U+FFFD` 重罚）。
- 修好前：本机 17 条历史短信只解出 9 条，其中 2 条是 `RøòÄTL=1_Æñ…` 这样的乱码；修好后 17 条全部还原为正常中文。
- 导入侧同时加固：号码归一化（`+86 138-0013-8000` 与 `+8613800138000` 合并成同一会话）、丢弃全零/过短占位号码、长短信按分片参考号拼接、会话去重按「号码 + 正文 + 时间(±120s)」。
- 设置 → 数据 新增「导入历史短信」开关（默认开）：关闭后启动不再读取模组里已存的短信，只接收新消息。
- 启动时会把设置文件强制落盘一次，保证新版本新增的配置键在 `data.json` 里真实存在。
## [2.0.10] — 2026-12-11

### 演示数据不再进新装

- 旧版首次启动时会无条件写入一批示例数据（林晓 / 陈可 / Li Wei / Anna Petrova / 10086 / 快递小哥 六个联系人、五个会话、三个模板），真机安装也会留下，容易和真实短信混淆。
- 现在启动顺序改为「先探测短信通道，再决定是否播种」：检测到真实模组就**不写**任何示例数据，并把 `demoMode` 置为 false。
- 演示数据带 `demo` 标记随 `data.json` 持久化，不再靠“库里为空”判断。
- 升级用户无需手动处理：启动时按标记 + 内容指纹识别旧版遗留的示例联系人 / 会话 / 模板并自动清除（日志 `清除演示数据: 会话 X / 联系人 Y / 模板 Z`）；只要会话里出现过任何一条真实短信，该会话就保留，不会误删 10086 之类的真实记录。
- 设置 → 数据 新增「演示数据」行与「清除演示数据」按钮，可随时手动清理（没有可清理内容时按钮置灰）。
## [2.0.9] — 2026-12-11

### 新消息提示音

- 收到短信会播放提示音（之前只有通知卡片和托盘闪烁，没有声音）。
- 设置 → 消息 → 新消息提示音：总开关，关掉即静音；下方下拉可选音效，右侧「试听」立即播放。
- 音效来自本机 `%WINDIR%\Media`，默认优先 `Windows Notify System Generic.wav`，另有 Notify Messaging / Notify Calendar / Notify Email / Ding / chimes / tada，缺失的会自动回退到同级可用文件，因此 Win10 / Win11 / LTSC 都能出声。
- 下拉最后一项「自定义文件…」可选任意 `.wav`（会校验 RIFF/WAVE 头，选错会提示并恢复原选择），路径存入 `data.json` 的 `soundPath`。
- 托盘右键菜单新增「静音提示音 / 开启提示音」，一键切换并即时同步设置页；勾选状态随 `sound` 字段持久化。
- 免打扰时段内不播放提示音（与通知一致），被静音的会话（`Muted`）同样不响。
## [2.0.8] — 2026-12-04

### Added

- **Eleven UI languages** — Traditional Chinese (`zh-TW`), French (`fr-FR`), German (`de-DE`),
  Spanish (`es-ES`), Italian (`it-IT`), Japanese (`ja-JP`), Korean (`ko-KR`) and Arabic (`ar-SA`)
  join Simplified Chinese, English and Russian. Language files stay plain JSON with 258 keys, and
  an external `Lang\<code>.json` next to the executable still overrides any of them.
- **Right-to-left layout** — Arabic mirrors the whole window through the root element's
  `FlowDirection`, keeps European digits via `NumberSubstitution` (so phone numbers and counters do
  not turn into Arabic-Indic numerals), and wraps numbers in LTR runs so `+86…` keeps its order.
- **Font stack** covering the new scripts: Microsoft YaHei UI, Microsoft JhengHei UI, Yu Gothic UI,
  Meiryo UI, Malgun Gothic and Nirmala UI behind the existing Segoe UI entries.
- Setup wizard screens in nine languages (Simplified/Traditional Chinese, English, Russian, French,
  German, Spanish, Italian, Japanese, Korean, Arabic).

### Changed

- Language display names now come from a table in `Loc.cs` instead of three duplicated `Lang.*`
  keys per file, so adding a language only touches the language file, `Supported`, the resource
  list in `build.ps1` and the installer script.
- Log timestamps are formatted with the invariant culture, so an Arabic UI no longer writes Hijri
  dates into `app.log`.
### Installers

- **Separate 32-bit installer** — `MbnSmsNext-2.0.8-x86-Setup.exe` installs on 32-bit Windows
  (`ArchitecturesAllowed=x86compatible`) and drops into `Program Files` / `Program Files (x86)` as a
  plain 32-bit app. The program itself is AnyCPU, so both packages ship the same executable; only the
  architecture check and the install location differ. Build both with
  `installer\build-installer.ps1 -Arch both` (or `-Arch x86` / `-Arch x64`).
- The setup script now checks for .NET Framework 4.8 (Release >= 528040) and offers a download link
  instead of failing silently; silent uninstall (`/VERYSILENT`) no longer deletes user data — the
  prompt only appears in the interactive uninstaller, and its default answer is "keep".
## [2.0.7] — 2026-12-03

### Added

- **Hover actions on conversation cards** — moving the pointer to the left edge of a card
  reveals a star toggle (pin / unpin that conversation), and the right edge reveals a delete
  button. Both act immediately and never open the conversation by accident.
- **Multi-select in the conversation list** — the header gains a `Select` toggle. In select mode
  every card shows a check circle, clicking a card picks it instead of opening it, and a bar at the
  bottom of the list offers `Select all` / `Clear` plus batch actions: mark read, star, mute,
  delete (with a confirmation that names the count).
- New strings in Simplified Chinese, English and Russian for the batch bar and hover tooltips.

### Changed

- Conversation hover buttons are painted above the card content and only occupy the 50 px
  hot zones at either edge, so the middle of a card stays a normal click target.
## [2.0.6] — 2026-12-03

First public release. Everything below describes the state of the program at
this point; the intermediate 2.0.1–2.0.5 builds were local iterations.

### Added

- **Real SMS transport** through WinRT `Windows.Devices.Sms`: device discovery via
  `SmsDevice.GetDeviceSelector()`, receive through `SmsMessageReceived`, send through
  `SmsDevice2.SendMessageAndGetResultAsync()`, modem and SIM details from
  `netsh mbn show interfaces`.
- **Send state machine** — `sending` / `sent` / `failed`, 45 s timeout, failure reason kept on the
  message, **Resend** in the context menu, retry counter.
- **Long-message handling** — GSM-7 (160/153) and UCS-2 (70/67) part counting in the composer,
  fallback to part-by-part sending, and reassembly of incoming multipart messages by
  `PartReferenceId`.
- **Notification stack** — screen-corner cards merged per conversation ("N new messages · last
  line"), at most 4 visible with a queue of 20, hover pauses the 6.5 s timer, click opens the
  conversation, quiet hours.
- **Tray flashing** — the icon alternates between normal and unread every 520 ms until the window
  is opened, everything is marked read, or 2 minutes pass.
- **Unified icon set** — program icon, title-bar mark, tray icon and flashing icon are all drawn by
  `src/AppIcon.cs`; `Resources/app.ico` (16–256 px) is generated by `--write-icon`.
- **Multiple modems / SIMs** — a "SMS device" selector on the Device page; the choice survives
  restarts via `settings.smsDevice`.
- **Global search** across all conversations with snippets, plus copy / view full text / forward /
  resend from the context menu.
- **Close behaviour selector** — close either moves the window to the notification area or exits,
  asked once on first close and remembered; minimise always goes to the taskbar.
- **Autostart** — writes `HKCU\Software\Microsoft\Windows\CurrentVersion\Run\MbnSmsNext` with
  `--tray`, manageable from Settings or with `--autostart on|off`.
- **Diagnostic logging switch** — off by default; when off, numbers appear as `+86********953` and
  bodies as `<12 chars>`.
- **Data schema versioning** — old files are backed up to `data.json.v<old>.bak` before migration.
- **Command line** — `--send`, `--autostart`, `--tray`.
- **Build and release tooling** — `build.ps1` (csc, no SDK), `pack.ps1` (dist + portable ZIP +
  `SHA256SUMS.txt`), `sign.ps1` (Authenticode, three certificate sources), Inno Setup script under
  `installer/`, GitHub Actions CI and release workflows.

### UI and theme

- Custom title bar (borderless window with `WindowChrome`), Fluent-style card layout, fully
  restyled controls (no default WPF chrome), 1200×800 default size, `PerMonitorV2` DPI awareness.
- Light, dark and system-following themes, 7 accent colours, live updates without restart.
- Chinese, English and Russian UI, switchable at runtime; external `Lang\<code>.json` overrides
  built-in strings.

### Fixed

- Text was invisible in fixed-height `TextBox` controls (search box, recipient field): the template
  applied `Padding` as a `Margin` on `PART_ContentHost`, which shifted the text out of view.
- Black text on dark backgrounds: several foregrounds were snapshots of brushes instead of
  `DynamicResource` references, and the message bubble body inherited the default black.
- Tray menu appeared at random positions: `Width/Height` were read before layout (NaN) and physical
  pixels were mixed with DIPs.
- Notification cards stopped mid-screen on 125 % scaling: `GetMonitorInfo` returns physical pixels
  while `SystemParameters.WorkArea` returns DIPs.
- `Store.SaveNow()` never persisted changes because the dirty flag was not set.
- Settings were not written when closing if no other change had marked the store dirty.
- Combo boxes bound to public fields (language list) rendered blank items.

### Known limitations

- No MMS (`Windows.Devices.Sms` has no MMS API).
- USSD is a demo echo — Windows exposes no public USSD API for this hardware.
- No delivery reports; state stops at `sent`.
- Modem history bodies are empty on some drivers.
- Single instance by design; ARM64 untested.
