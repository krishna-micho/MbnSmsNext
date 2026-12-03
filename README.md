# MbnSms Next
[![ci](https://github.com/krishna-micho/MbnSmsNext/actions/workflows/ci.yml/badge.svg)](https://github.com/krishna-micho/MbnSmsNext/actions/workflows/ci.yml)
[![release](https://img.shields.io/github/v/release/krishna-micho/MbnSmsNext?include_prereleases&sort=semver)](https://github.com/krishna-micho/MbnSmsNext/releases)
[![license](https://img.shields.io/badge/license-MIT-blue.svg)](LICENSE)
[![platform](https://img.shields.io/badge/platform-Windows%2010%20%2F%2011-lightgrey.svg)](#%E8%A6%81%E6%B1%82)

**下载**：[安装版](https://github.com/krishna-micho/MbnSmsNext/releases/latest) · 便携版见 Release 附件 · 校验值 `SHA256SUMS.txt`


面向 **Windows 10 / 11** 的桌面短信工具（移动宽带 SMS Toolkit）。界面按 Fluent / WinUI 风格重写，支持中英俄三语、深浅色主题、托盘常驻与开机自启。

- **开源**：MIT License，源码与发布包见 <https://github.com/krishna-micho>。
- **致敬**：功能范围参考 black-it 的 *Mobile Broadband SMS Toolkit*（<https://awx.black-it.eu/en/software/mobile%20broadband%20sms%20toolkit/index.htm>），本工程是独立实现，未使用其任何代码或资源。

- **单文件程序**：`build\MbnSmsNext.exe`，约 1 MB，只依赖系统自带的 .NET Framework 4.8，无需安装运行时、无需安装程序。
- **零第三方依赖**：不使用 NuGet、不使用 MSBuild，源码用 `csc` 直接编译成 EXE，XAML 以资源形式在运行时加载。

---

## 截图

| 界面 | 说明 |
| --- | --- |
| ![消息](docs/screenshots/01-messages.png) | 会话列表 + 气泡对话（浅色） |
| ![深色](docs/screenshots/08-dark.png) | 深色主题下的会话视图 |
| ![联系人](docs/screenshots/02-contacts.png) | 联系人列表（含 CSV 导入导出） |
| ![模板](docs/screenshots/03-templates.png) | 模板卡片 |
| ![设备](docs/screenshots/06-device.png) | 设备信息与 USSD 执行 |
| ![设置](docs/screenshots/07-settings.png) | 外观 / 消息 / 托盘 / 数据 / 关于 |

## 功能

| 模块 | 说明 |
| --- | --- |
| 会话（消息） | 会话列表 + 气泡对话视图，按日期分组，未读数徽标，置顶、免打扰、删除、全部已读，搜索筛选，草稿字数与分段计数（70 字/条），发送状态（发送中 / 已发送 / 已送达 / 失败） |
| 新建消息 | 独立弹窗，收件人输入带联系人联想，正文多行输入，可从模板一键插入 |
| 联系人 | 增删改查、按姓名/号码/分组/备注搜索、CSV 导入导出（兼容 MbnSms 的 7 字段与常见 4 字段）、从联系人直接发起会话 |
| 模板 | 常用回复卡片式管理，一键插入到当前会话的输入框 |
| 设备 | 设备/SIM 概览、运营商、本机号码、网络注册状态、网络类型、信号强度、IMEI/IMSI、USSD 指令执行 |
| 设置 | 主题（跟随系统/浅色/深色）、7 种强调色、界面语言、发送前确认、Enter 发送、新消息提醒、最小化/关闭到托盘、演示模式、数据导出、恢复默认 |
| 托盘 | 托盘图标 + 右键菜单（显示主窗口 / 新建消息 / 全部已读 / 退出），关闭到托盘后继续后台运行 |
| 其它 | 单实例运行（再次启动会把已有窗口唤到前台）、窗口尺寸记忆、深浅色跟随系统设置实时切换、全局异常兜底与日志 |

## 许可证与致谢

[MIT](LICENSE)（Copyright (c) 2026 Krishna Micho）。第三方组件、字体与灵感来源的完整说明见 [THIRD-PARTY.md](THIRD-PARTY.md)。

本项目以 **MIT License** 发布，完整条款见 [LICENSE](LICENSE)。

- 版权：`Copyright (c) 2026 Krishna Micho` — <https://github.com/krishna-micho>
- 功能与交互参考：*Mobile Broadband SMS Toolkit* by awx.black-it.eu（仅参考功能，未复用代码、资源或二进制）
- 运行时依赖：.NET Framework 4.8 与 Windows 自带的 WinRT 短信组件；构建期仅使用 `Microsoft.Windows.SDK.Contracts` 的 winmd 引用程序集，不随包分发

## 隐私与数据

| 项目 | 说明 |
| --- | --- |
| 数据存放 | `%APPDATA%\MbnSmsNext\data.json`（短信、联系人、模板、设置），全部在本机，不上传任何服务器 |
| 日志 | `%APPDATA%\MbnSmsNext\logs\app.log`，2 MB 轮转一次保留 `.1` 备份 |
| 日志内容 | **默认脱敏**：号码写成 `+86********953`、正文只记长度（`<12 字>`）；仅当设置里打开「诊断日志」才记录完整内容 |
| 升级兼容 | 数据结构带 `version` 字段；升版时自动把旧文件备份成 `data.json.v<旧版本>.bak` 再迁移 |
| 卸载 | 安装包卸载时询问是否同时删除 `%APPDATA%\MbnSmsNext`（短信属用户数据，默认保留） |

## 已知限制

| 限制 | 原因 | 现状 |
| --- | --- | --- |
| 不支持彩信（MMS） | `Windows.Devices.Sms` 只有 SMS 命名空间，没有 MMS API；彩信需自行实现 MM1 over HTTP + MMSC 账户 | 未实现，界面不提供入口 |
| USSD 为演示回显 | Windows 无公开 USSD API，MBN COM 亦无对应接口；真机需模组 AT 口执行 `AT+CUSD` | 演示模式返回样例文本 |
| 无送达回执 | WinRT 只返回发送是否成功，不暴露 `SMS-STATUS-REPORT` | 状态停在「已发送」 |
| 模组历史短信读不到正文 | 部分驱动 `SmsDeviceMessageStore.GetMessagesAsync` 返回的 `SmsTextMessage` 字段为空 | 只导入条数，不导入正文 |
| 长短信分段 | 整条发送失败时按 153/67 字符手动分片 | 已实现；分段短信接收时按 `PartCount` 合并 |
| 单实例 | 第二次启动只唤醒已有窗口，不再开新进程 | 设计如此 |
| 架构 | AnyCPU，x64 实机验证通过；ARM64 未验证 | — |

## 已知限制之外的小提示

- 托盘图标若在进程被强杀后残留，鼠标悬停即可让系统刷新掉。
- 开机自启写的是当前 EXE 的**绝对路径**，移动/改名程序后需要到设置里关掉再打开一次。
### 快捷键

| 快捷键 | 功能 |
| --- | --- |
| `Ctrl + N` | 新建消息 |
| `Ctrl + F` | 聚焦会话搜索 |
| `Ctrl + 1..5` | 切换 消息 / 联系人 / 模板 / 设备 / 设置 |
| `Enter` | 发送（可在设置里改为插入换行） |
| `Shift + Enter` | 插入换行 |
| `Esc` | 关闭当前对话框 |

---

## 界面

- 自定义标题栏（无边框窗口 + WindowChrome），标题栏内集成主题切换与最小化/最大化/关闭。
- 左侧固定导航 + 右侧内容卡片，卡片圆角、1px 描边、克制阴影，全部控件样式自绘（不复用 WPF 默认外观）。
- 1200×800 默认窗口（1020×660 最小），支持高 DPI（PerMonitorV2）。
- 颜色全部来自动态资源（`Theme.Apply` 一次性写入），切换主题/强调色会即时重绘，无需重启。

## 多语言

内置 `zh-CN`（简体中文）、`en-US`（English）、`ru-RU`（Русский），可在「设置 → 界面语言」即时切换。

翻译以扁平键值 JSON 存放（编译时内嵌）：

```
lang/zh-CN.json
lang/en-US.json
lang/ru-RU.json
```

如需追加语言或覆盖文案，把同名文件放到程序目录下的 `Lang\<code>.json` 即可，运行时会优先读取外部文件（重启生效）。

---

## 关于真实短信收发

界面与业务层已经和传输层解耦，`src/Transport.cs` 中的 `ITransportProvider` 就是设备入口：

```csharp
public interface ITransportProvider
{
    bool TryGetDevice(out DeviceInfo info);
    bool TrySend(string number, string body, SmsMessage message);
    bool TryMarkRead(Thread t);
}
```

把实现挂到 `Transport.Current.Provider` 上即可接管真实收发。可选的接入方式：

1. **WinRT（推荐）**：`Windows.Networking.NetworkOperators.SmsDevice`（`SmsDevice2.FromIdAsync` / `SmsDevice.FromIdAsync`），配合 `MobileBroadbandAccount` 获取设备与 SIM 信息，`SendMessageAndGetResultAsync` 发送并取回状态；USSD 用 `UssdSession`。
2. **MBN COM API**：`IMbnSms`（`mbnapi.dll`），通过 `IMbnInterfaceManager` 枚举接口，适合老旧 WWAN 驱动。
3. **AT 指令**：通过串口直接对模组执行 `AT+CMGS`、`AT+CMGL`、`AT+CUSD`。

未接入真实通道时，程序运行在**演示模式**：设备信息为内置示例，短信走完整的界面流程（含发送状态推进），但不会真正发到网络上，适合开发调试与演示。

---

## 数据与日志

| 内容 | 位置 |
| --- | --- |
| 会话、联系人、模板、设置 | `%APPDATA%\MbnSmsNext\data.json` |
| 日志 | `%APPDATA%\MbnSmsNext\logs\app.log`（单文件 2 MB 轮转） |

写入采用防抖 + 临时文件替换，异常退出不会写坏数据文件。首次启动会自动生成一组演示会话与联系人。

---

## 发布与打包

```powershell
# 1) 干净重建
powershell -ExecutionPolicy Bypass -File .\build.ps1 -Clean

# 2) 生成发布包 dist\ + 便携版 zip（只含 exe / LICENSE / README，可选 Lang\）
powershell -ExecutionPolicy Bypass -File .\pack.ps1 -WithLang

# 3) 代码签名（需要 .pfx 与 Windows SDK 的 signtool）
powershell -ExecutionPolicy Bypass -File .\sign.ps1 -Pfx .\cert\codesign.pfx -Password "***"

# 4) 可选：安装包（Inno Setup 6）
iscc .\installer\MbnSmsNext.iss
```

- 签名脚本对 `build\MbnSmsNext.exe`、`dist\MbnSmsNext.exe` 以及 `dist\*Setup.exe` 依次签名，使用 SHA256 + RFC3161 时间戳，签完立即 `signtool verify /pa` 校验。
- `signtool` 与 Inno Setup 已随仓库放在 `tools\` 下（免安装、免管理员）：`tools\signtool\signtool.exe`、`tools\InnoSetup\ISCC.exe`。
- 三样外部件怎么获取、每条证书路线的费用与命令，见 **[docs/SIGNING.md](docs/SIGNING.md)**。
- 未签名发布时，`pack.ps1` 会生成 `dist\SHA256SUMS.txt`，用户可自行校验：
  `Get-FileHash .\MbnSmsNext.exe -Algorithm SHA256`
- 安装包：`powershell -ExecutionPolicy Bypass -File .\installer\build-installer.ps1 -SkipPack`（产物 `dist\MbnSmsNext-<版本>-Setup.exe`，含中/英/俄三语安装界面）。
- CI：`.github/workflows/release.yml`（手动触发，构建 → 打包 → 安装包 → 可选 SignPath / Azure Trusted Signing → 生成校验和 → 建 Draft Release）。
- 发布包里**不要**带 `src\`、`lib\winmd\`、`build.ps1`、`docs\`：winmd 只用于编译期，源码在仓库里。
- 版本号集中在 `src\AssemblyInfo.cs`（`AssemblyVersion` / `AssemblyFileVersion`）、`src\AppEnv.cs`（`Version`）、`app.manifest`、`installer\MbnSmsNext.iss`（`AppVersion`）四处，发布前一起改。
## 构建

需要 Windows 自带的 .NET Framework 4.8（Win10 1903+ / Win11 默认就有），无需安装 SDK：

```powershell
cd MbnSmsNext
powershell -ExecutionPolicy Bypass -File .\build.ps1
```

产物：`build\MbnSmsNext.exe`。常用参数：

| 参数 | 说明 |
| --- | --- |
| `-Run` | 编译后直接启动 |
| `-Clean` | 先清空 `build` |
| `-SkipIcon` | 不重新生成图标 |

`build.ps1` 会自动定位 `csc.exe` 与 GAC 里的 WPF 程序集，把 `src/ui/*.xaml`、`lang/*.json`、`Resources/app.ico` 作为嵌入资源打包，生成单文件 EXE。源码按 UTF-8 交给 csc（/codepage:65001），中文文案直接写在代码里也不会乱码。

## 目录结构

```
MbnSmsNext/
├─ build.ps1                 # 零依赖构建脚本（csc）
├─ app.manifest              # PerMonitorV2 DPI、Win10 兼容声明
├─ lang/                     # 界面语言（内嵌资源）
├─ Resources/app.ico         # 应用图标（tools/MakeIcon.cs 生成）
├─ tools/MakeIcon.cs         # 多尺寸 ICO 生成器
└─ src/
   ├─ App.cs                 # 入口、单实例、全局异常
   ├─ AppEnv.cs              # 路径、日志
   ├─ Loc.cs                 # 多语言
   ├─ Theme.cs               # 主题与配色
   ├─ Store.cs               # 数据模型、持久化、CSV
   ├─ Models.cs              # 会话/消息/联系人/设备模型
   ├─ Json.cs                # 极简 JSON 解析/序列化
   ├─ Transport.cs           # 传输层接口、真实通道与演示 Provider
   ├─ WinSms.cs              # WinRT Windows.Devices.Sms 实现（收发/分段/多模组）
   ├─ SmsPacker.cs           # GSM-7/UCS-2 计费长度与分段
   ├─ Shell.cs               # 主窗口、导航、托盘、Toast
   ├─ MessagesPage.cs        # 消息
   ├─ ContactsPage.cs        # 联系人
   ├─ TemplatesPage.cs       # 模板
   ├─ DevicePage.cs          # 设备与 USSD
   ├─ SettingsPage.cs        # 设置
   ├─ Dialogs.cs             # 模态对话框/确认框
   ├─ Tray.cs                # 托盘图标与菜单
   ├─ Ui.cs                  # XAML 加载、查找、画刷工具
   └─ ui/*.xaml              # 样式表与各页面布局（运行时加载）
```

## 说明

- 界面文本、按钮、对话框标题全部走 `Loc.T(key)`，新增页面时同步在三个 JSON 里补键即可。
- XAML 以 `XamlReader` 加载，因此布局文件里**不能**写事件处理器，事件统一在对应的 `*Page.cs` 里绑定（这是当前零依赖构建方式的取舍）。

## 真实短信通道（Windows.Devices.Sms）

程序启动时会自动探测本机的 MBN 模组：

1. `SmsDevice.GetDeviceSelector()` 枚举短信设备，逐个 `SmsDevice.FromIdAsync()` 并挂 `SmsMessageReceived` 事件（收信）；
2. `SmsDevice2.GetDefault()` 作为发送通道，`SmsTextMessage2` + `SendMessageAndGetResultAsync()` 发送并取回 `IsSuccessful`；
3. 运营商、本机号码、IMEI、信号强度来自 `netsh mbn show interfaces`；
4. 探测成功会自动关闭演示模式，侧边栏设备卡与「设备」页显示真机信息。

> 系统若缺少 `Windows.Devices.Sms.winmd`（LTSC 精简版常见），本工程已把官方 `Microsoft.Windows.SDK.Contracts` 19041 的 4 个 winmd 放进 `lib\winmd\`，编译期直接引用，不需要改系统文件。

同一平台上的老式 MBN COM 接口（`IMbnSms` / `MbnInterfaceManager`，由 `wwanapi.dll` 提供）也做过验证：发送可用，但本机所有 MBN 对象都不实现 `IConnectionPointContainer`，取不到 `IMbnSmsEvents`，收信只能靠 WinRT 事件，故最终选用 WinRT。

### 命令行发送

```bat
MbnSmsNext.exe --send +8613800000000 "测试内容"
```

输出 `device: <号码> <运营商>` / `queued=True` / `status=sent`，同时写入 `%APPDATA%\MbnSmsNext\logs\app.log`。

## 发送状态机与长短信

发送不是「点一下就当成功」，而是完整的状态推进：

| 状态 | 含义 | 界面表现 |
| --- | --- | --- |
| `sending` | 已提交给模组，等待结果 | 气泡右下角转圈图标，列表摘要正常显示 |
| `sent` | 模组回报发送成功 | 单勾 |
| `failed` | 模组回报失败/超时（45 秒） | 红色边框 + 失败图标，右键菜单出现「重新发送」 |

- 结果在后台线程取回，再切回 UI 线程写属性，气泡状态是实时的；
- 失败原因（`SmsModemErrorCode`、超时、异常文本）存在 `SmsMessage.LastError`，右键「查看全文」里能看到；
- 每点一次重发 `Retries` 加一，重发前清空上次错误，不会堆积假状态。

**长短信**由 `src/SmsPacker.cs` 统一计算：GSM-7 单条 160 / 分段 153，UCS-2 单条 70 / 分段 67，汉字自动按 UCS-2 计。输入框右下角的计数就是真实条数（超过 8 条变红提示），发送时：

- 正常情况交给模组/网络做 UDH 拼接，Windows 会自动分包；
- 若整条发送失败且正文超过 1 条，自动改为逐段发送，避免一个字符超限导致整条丢失。

**接收长短信**同样处理：`SmsTextMessage2.PartCount > 1` 时按 `PartReferenceId` 缓存各段，凑齐后拼成一条再入库，不会在会话里出现一串断句碎片。

## 通知闭环

收到短信时按优先级依次触发（可在设置里关）：

1. 应用内右下角 Toast（标题 + 号码 + 摘要，3.4 秒淡出）；
2. 托盘气泡（窗口最小化/在后台时）；
3. 任务栏按钮闪烁（`FlashWindowEx`，即使窗口被遮挡也能注意到）；
4. 侧边栏「消息」角标与系统托盘 tooltip 同步更新未读数。

设置里的 **免打扰** 可以指定时间段（默认 23:00–07:00，支持跨午夜），这段时间只计数不打扰。

## 消息检索与操作

- **全局搜索**：搜索框输入即跨全部会话搜正文（不区分大小写，最多 300 条），右侧给出「搜索结果」列表 —— 会话名 + 命中片段 + 时间 + 收发图标，点一条直接跳到对应会话并定位到那条消息；
- **右键菜单**：复制 / 查看全文（长文本完整展示）/ 转发（带正文打开新建消息）/ 重新发送（失败消息）；
- **双击气泡**：直接查看全文。

## 多模组 / 多 SIM

`设备` 页新增「短信设备」下拉：程序启动时枚举所有 `SmsDevice`（本机同时存在 `SMS_DEVICE` 与 `SMS_OPERATOR` 两个端点），选中后立即解绑旧监听、挂到新设备上，选择写入 `settings.smsDevice` 下次启动保持。只有一个设备时该卡片自动隐藏，不打扰。

### 已知限制

- **彩信**：`Windows.Devices.Sms` 只有 SMS 命名空间，没有 MMS API；彩信要自己实现 MM1 over HTTP（WAP PDU 封装 + MMSC 地址/端口 + APN 代理认证），还要运营商开通 MMSC 账户。本机只提供短信通道，因此程序不做彩信；需要的话应由手机端接收后用短信/局域网把内容转过来。
- **USSD**：Windows 没有公开的 USSD API（`UssdSession` 属于 `Windows.Networking.NetworkOperators`，仅在部分 Mobile Broadband 账户场景可用且本机不可用），MBN COM 也没有 USSD 接口；唯一可靠途径是模组暴露 AT 口执行 `AT+CUSD`，而本机 EM7430 的 AT 口（`MI_00/MI_02/MI_03`）处于无驱动状态（ProblemCode 28）。因此 USSD 保留演示回显，不作为真实功能承诺。
- **历史短信**：`SmsDeviceMessageStore.GetMessagesAsync()` 在部分固件/精简系统上返回空内容，程序只做尽力而为的导入，不覆盖已有记录。
- **送达回执**：`SmsSendMessageResult` 不含 `MessageReference`，暂只能区分「已发送 / 失败」。
- **重复事件**：WinRT 会为每个短信设备各触发一次 `SmsMessageReceived`，入库前用「同号码 + 同正文 + 90 秒内」去重。
## 界面修复记录（2.0.1）

- **输入框看不到字**：`TextBox` 模板里 `PART_ContentHost` 用 `Margin` 承接 `Padding`，在固定高度（如搜索框 `Height=32`）时 WPF 的内部滚动偏移按“无外边距”计算，文字被推到可视区上方裁掉 —— 表现为只有光标、没有字。改为在 `ScrollViewer` 上用 `Padding`，所有单行/多行输入框（搜索、收件人、正文、设置项）均恢复正常，且单行自动垂直居中。
- **深色模式下文字发黑/看不见**：
  1. 代码里用 `Ui.Res("xxxBrush")` 取画刷是**快照**（`SolidColorBrush` 已冻结），切主题后不会更新。现在统一改成 `Ui.Foreground/Background/BorderBrush` → 内部走 `SetResourceReference`，跟随主题实时刷新（涉及托盘菜单、对话框、消息时间、字数计数、置顶/静音图标、Toast 等 24 处）。
  2. `ComboBox` 的 `DisplayMemberPath` 绑到**公有字段**时 WPF 绑定失败，下拉项空白（`LangItem.Label`）。改为属性后语言下拉正常显示「简体中文 / English / Русский」。
  3. 系统主题变化（`SystemEvents.UserPreferenceChanged`）现在除重算调色板外，还会通知 Shell 刷新文案与状态。

## 更新记录 2.0.2

### 深色模式文字发黑（修复）
入站消息气泡的正文原来只靠继承取前景色，深色主题下就变成黑字压深灰底。现在 `BubbleTemplate` 里的正文显式绑定
`Foreground="{DynamicResource TextPrimaryBrush}"`，与主题实时联动；设备页信息标签也一并接入了多语言键，
不再依赖 XAML 里写死的中文。

### 托盘菜单跟随鼠标（修复）
原来的定位用了两个错误的值：`SizeToContent` 布局完成前 `Width/Height` 还是 `NaN`，而 `Cursor.Position`
是物理像素、`Window.Left/Top` 是 DIP。现在改为：

1. 在 `Loaded` 里先 `UpdateLayout()`，取 `ActualWidth/ActualHeight`；
2. 用 `VisualTreeHelper.GetDpi(w)` 把鼠标坐标从物理像素换算成 DIP；
3. 优先出现在光标左上方，左边放不下就翻到右侧，最后按 `SystemParameters.WorkArea` 夹住不越界。

多显示器、125% / 150% 缩放下都贴着鼠标弹出。

### 开机自启动（新增）
设置 → 托盘与启动 → **开机自启动** 开即可，实际写的是

```
HKCU\Software\Microsoft\Windows\CurrentVersion\Run
  MbnSmsNext = "…\MbnSmsNext.exe" --tray
```

- `--tray` 表示启动后不弹主窗口，直接驻留右下角托盘（配合「最小化到托盘 / 关闭时最小化到托盘」可完全后台运行）。
- 启动时以注册表真实状态回填开关，不会静默删掉别的工具/安装脚本建的同名项。
- 也可以用命令行开关，不需要进界面：

```
MbnSmsNext.exe --autostart on      # 写入自启项并打印 command=…
MbnSmsNext.exe --autostart off     # 删除自启项
```

自启项写的是**当前 exe 的绝对路径**，所以把程序挪到别处后需要重新打开一次开关。


## 来消息时的提醒（2.0.4）

### 统一的应用图标

程序图标、窗口左上角标志、托盘常驻图标、托盘闪动图标全部由**同一份画法**生成（`src/AppIcon.cs`），所以四者永远一致：蓝色圆角方块 + 白色气泡，未读时右下角加红点。

| 普通 | 有未读（闪动用） |
| --- | --- |
| ![](docs/screenshots/18-tray-normal.png) | ![](docs/screenshots/17-tray-alert.png) |

![](docs/screenshots/21-titlebar-icon.png)

- `Resources/app.ico`（16/20/24/32/40/48/64/128/256 多尺寸）由 `MbnSmsNext.exe --write-icon Resources\app.ico` 现场生成，改配色不用手工做图。
- 深色主题下窗口内图标自动换成更亮的 `#4CC2FF` 一版，托盘/任务栏用 `#0067C0`。

### 系统级通知：按会话合并 + 堆叠

新短信会弹出**整块屏幕右下角**的通知卡片（贴着任务栏，始终置顶）：

![](docs/screenshots/19-notify-merged.png)

- **同一会话连发多条只占一张卡**，正文显示成「共 N 条新消息 · 最后一条内容」，计数随来信递增，卡片会重新跳到最下方（最新一条的位置）。
- 不同会话最多同时显示 **4 张**，自下而上堆叠；超出的进队列（上限 20 条），前面消失后自动补上，所以一次性来一串既不会互相顶掉，也不会糊满屏幕。
- 每张卡片 6.5 秒后自动消失；**鼠标悬停时暂停倒计时**，方便读完。
- 点击卡片 = 打开主窗口并跳到对应会话；点右上角 ✕ 只关闭这一条。
- 免打扰时段（设置 → 消息 → 免打扰）只闪托盘 + 计数，不弹卡片。
- 窗口就在前台时改用窗口内的小提示条，避免“卡片 + 提示条”重复打扰。

> 坐标踩坑记录：本机是 1920×1200 物理屏 + 125% 缩放，`GetMonitorInfo` 给的是物理像素、`SystemParameters.WorkArea` 给的是 DIP，两者混用会让卡片停在屏幕中间偏下（上一版的 bug）。现在排版**只用 DIP**，并在 `Main` 里显式 `Dpi.Enable()`（`src/Dpi.cs`，PerMonitorV2 → PerMonitor → System 依次降级），`--dpi` 可随时打印当前感知级别与两套坐标系。

### 最小化与关闭行为

- **最小化**（标题栏 −、Win+↓）固定收进**任务栏**，不隐藏窗口、不进托盘，行为不可更改。
- **关闭**（标题栏 ✕）按「设置 → 托盘 → 关闭窗口时行为」执行，二选一、不再询问：

| 选项 | 关闭窗口后 |
| --- | --- |
| 归入通知栏（默认） | 隐藏到托盘，短信照收、托盘照闪、通知照弹 | 
| 退出程序 | 真正退出，托盘图标一并移除 |

- 若从未在设置里选过（`data.json` 里 `closeAction` 为空），第一次点 ✕ 会询问一次，选完即记住：

![](docs/screenshots/23-close-prompt.png)

- 行为记录在 `data.json` 的 `closeAction`（`tray` / `exit`），`closeToTray`/`closeRemember` 为兼容旧配置保留。
### 托盘图标闪烁

托盘图标常驻（不再依赖“最小化到托盘”才出现），收到新短信时在普通图标和带红点图标之间每 520ms 交替一次。

- 用的是 `NotifyIcon.Icon` 轮换，任务栏在**底部还是右侧**都不影响闪烁。
- 停止时机：点开窗口（`Window.Activated`）、“全部标记为已读”、或持续 2 分钟自动停。
- 实现见 `src/NotifyCenter.cs`：`NotifyCenter.Show(...)` 入队 → `Reflow()` 自下而上排版 → 卡片是 `AllowsTransparency` 的置顶无边框窗口，带 160ms 淡入和 190ms 上滑。

> 为什么不用系统 Toast：未打包的桌面程序要在通知中心里显示，必须先有带 AUMID 的开始菜单快捷方式；本机实测只注册 `HKCU\Software\Classes\AppUserModelId` 时 `Windows.UI.Notifications` 不显示任何东西。改用自绘卡片后位置、堆叠、点击行为都可控。

### 调试开关

```
MbnSmsNext.exe --test-notify 6     # 演练：托盘闪烁 + 6 条通知（前 4 张立即出现，其余排队）
MbnSmsNext.exe --tray-icon <目录>   # 导出托盘两帧图标，确认闪烁效果
MbnSmsNext.exe --menu              # 只显示托盘右键菜单（检查菜单位置）
```