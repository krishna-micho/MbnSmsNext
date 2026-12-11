# MbnSms Next

[![ci](https://github.com/krishna-micho/MbnSmsNext/actions/workflows/ci.yml/badge.svg)](https://github.com/krishna-micho/MbnSmsNext/actions/workflows/ci.yml)
[![release](https://img.shields.io/github/v/release/krishna-micho/MbnSmsNext?include_prereleases&sort=semver)](https://github.com/krishna-micho/MbnSmsNext/releases)
[![license](https://img.shields.io/badge/license-MIT-blue.svg)](LICENSE)
[![platform](https://img.shields.io/badge/platform-Windows%2010%20%2F%2011-lightgrey.svg)](#要求)

[English](README.md) · **简体中文** · [Русский](README.ru-RU.md)

**下载**：[安装版](https://github.com/krishna-micho/MbnSmsNext/releases/latest) · 便携版见同一 Release 附件 · 校验值 `SHA256SUMS.txt`

面向 **Windows 10 / 11** 的桌面短信工具，直接驱动笔记本里那块移动宽带模组。界面按 Fluent / WinUI 风格重写，内置 11 套界面（简体中文、繁體中文、English、Русский、Français、Deutsch、Español、Italiano、日本語、한국어、العربية，阿拉伯语为完整 RTL 布局），支持深浅色主题、托盘常驻与开机自启。

- **开源**：MIT License，源码与发布包见 <https://github.com/krishna-micho>。
- **单文件程序**：`MbnSmsNext.exe`，约 1 MB，只依赖系统自带的 .NET Framework 4.8，无需安装运行时，也无需安装程序。
- **零第三方依赖**：不使用 NuGet、不使用 MSBuild，源码用 `csc` 直接编译成 EXE，XAML 作为资源在运行时加载。
- **致敬**：功能范围参考 black-it 的 *Mobile Broadband SMS Toolkit*（<https://awx.black-it.eu/en/software/mobile%20broadband%20sms%20toolkit/index.htm>）。本工程是独立实现，未使用其任何代码、资源或二进制。

---

## 功能

| 模块 | 说明 |
| --- | --- |
| 会话 | 会话列表 + 气泡对话，按日期分组，未读徽标，置顶 / 免打扰 / 删除 / 全部已读，搜索过滤，实时字数与条数计数（70 字/条），发送状态（发送中 / 已发送 / 失败）。卡片左侧悬停出星标、右侧悬停出删除；标题栏「选择」进入批量模式（已读 / 星标 / 静音 / 删除） |
| 新建消息 | 独立弹窗，收件人带联系人联想，正文多行输入，可从模板一键插入 |
| 联系人 | 增删改查，按姓名 / 号码 / 分组 / 备注搜索，CSV 导入导出（兼容 MbnSms 的 7 字段与常见 4 字段），从联系人直接发起会话 |
| 模板 | 卡片式常用回复库，一键插入到输入框 |
| 设备 | 模组与 SIM 概览、运营商、本机号码、网络注册状态、网络类型、信号强度、IMEI / IMSI、USSD 指令执行 |
| 设置 | 演示数据清理、主题（跟随系统 / 浅色 / 深色）、7 种强调色、界面语言、发送前确认、Enter 发送、新消息提醒、新消息提示音（可选音效 / 自定义 .wav / 静音）、免打扰时段、诊断日志、开机自启、数据导出、恢复默认 |
| 通知 | 屏幕角落按会话合并的通知卡片，最多同屏 4 张、其余排队，托盘图标在普通与未读图标间闪烁 |
| 其它 | 单实例运行（再次启动会把已有窗口唤到前台）、窗口尺寸记忆、深浅色跟随系统实时切换、全局异常兜底与日志 |

## 要求

| 项目 | 要求 |
| --- | --- |
| 系统 | Windows 10 1809（build 17763）及以上，或 Windows 11 |
| 运行时 | .NET Framework 4.8（Win10 1903+ 与 Win11 自带） |
| 硬件 | 支持短信的 WWAN 移动宽带模组，或系统能通过 `Windows.Devices.Sms` 访问的 SIM |
| 磁盘 | 程序约 1.5 MB，数据文件在 `%APPDATA%` 下占几百 KB |

未检测到模组时程序进入**演示模式**：设备信息为示例数据，短信走完整界面流程（含状态推进），但不会真正发到网络上。

## 安装与运行

**便携版**：解压后直接运行 `MbnSmsNext.exe`，不会在程序目录写任何东西，全部状态放在 `%APPDATA%\MbnSmsNext`。

**安装版**：`MbnSmsNext-2.0.8-Setup.exe`（64 位）或 `MbnSmsNext-2.0.8-x86-Setup.exe`（32 位）按当前用户安装（不弹管理员），安装界面有九种语言，可选桌面图标与「开机自启动」。两个安装包装的是同一个 AnyCPU 程序，差别只在架构检查与安装目录；安装时会检查 .NET Framework 4.8。

需要知道的行为：

- **最小化**（标题栏 − 或 Win+↓）固定收进**任务栏**；托盘图标始终常驻，与是否最小化无关。
- **关闭**（标题栏 ✕）按「设置 → 托盘 → 关闭窗口时行为」执行：**归入通知栏**（默认）或 **退出程序**。第一次关闭会询问一次，选完即记住。

## 快捷键

| 快捷键 | 功能 |
| --- | --- |
| `Ctrl + N` | 新建消息 |
| `Ctrl + F` | 聚焦会话搜索 |
| `Ctrl + 1..5` | 切换 消息 / 联系人 / 模板 / 设备 / 设置 |
| `Enter` | 发送（可在设置里改为插入换行） |
| `Shift + Enter` | 插入换行 |
| `Esc` | 关闭当前对话框 |

---

## 真实短信通道

界面与业务层已和传输层解耦，`src/Transport.cs` 里的 `ITransportProvider` 就是设备入口：

```csharp
public interface ITransportProvider
{
    bool TryGetDevice(out DeviceInfo info);
    bool TrySend(string number, string body, SmsMessage message);
    bool TryMarkRead(Thread t);
}
```

把实现挂到 `Transport.Current.Provider` 上即可接管真实收发。三种可选接入方式：

1. **WinRT（本项目采用）**：`SmsDevice.GetDeviceSelector()` → `SmsDevice.FromIdAsync()` 收信（`SmsMessageReceived`），`SmsDevice2.SendMessageAndGetResultAsync()` 发送；运营商、本机号码、IMEI、信号来自 `netsh mbn show interfaces`。
2. **经典 MBN COM**（`IMbnSms`，实现在 `wwanapi.dll`）：本机实测发送可用，但所有 MBN 对象都不实现 `IConnectionPointContainer`，取不到 `IMbnSmsEvents`，也就无法收信 —— 因此最终选用 WinRT。
3. **AT 指令**：模组暴露串口时用 `AT+CMGS` / `AT+CMGL` / `AT+CUSD`。

系统若缺少 `Windows.Devices.Sms.winmd`（LTSC 精简版常见），本工程在编译期引用 `lib\winmd\` 下 4 个官方 `Microsoft.Windows.SDK.Contracts` 19041 的 winmd，不需要改系统文件。

### 命令行发送

```bat
MbnSmsNext.exe --send +8613800000000 "命令行发送的测试内容"
MbnSmsNext.exe --autostart on
MbnSmsNext.exe --autostart off
MbnSmsNext.exe --tray
```

`--send` 会打印 `device: <号码> <运营商>`、`queued=True`、`status=sent|failed`，同时写入日志。

## 发送状态机与长短信

发送不是「点一下就当成功」：

| 状态 | 含义 | 界面表现 |
| --- | --- | --- |
| `sending` | 已提交给模组，等待结果 | 气泡状态位转圈 |
| `sent` | 模组回报成功 | 单勾 |
| `failed` | 模组报错或 45 秒超时 | 红色边框 + 失败图标，右键菜单出现「重新发送」 |

结果在后台线程取回、再切回 UI 线程写入；失败原因（`SmsModemErrorCode`、超时、异常文本）存在消息上，「查看全文」里能看到；每次重发 `Retries` 加一并先清空上次错误。

**长短信**由 `src/SmsPacker.cs` 统一计算：GSM-7 单条 160 / 分段 153，UCS-2（中文）单条 70 / 分段 67。输入框右下角的计数就是真实计费条数，超过 8 条变红。发送时正常情况下由 Windows / 网络做 UDH 拼接；若整条发送失败且正文超过 1 条，自动改为逐段发送，避免一个字符超限导致整条丢失。

接收方向同样处理：按 `PartReferenceId` 缓存各段，凑够 `PartCount` 再拼成一条入库，长短信不会在会话里变成一串碎片。

## 演示数据

首次启动只有在**没有检测到真实短信通道**时才会写入示例数据（6 个联系人、5 个会话、3 个模板），并且每条都带 `demo` 标记；一旦识别到真实模组，示例数据不会写入，`demoMode` 也会置为 false。

从 2.0.9 及更早版本升级的用户，示例数据没有标记，程序会在启动时用「标记 + 内容指纹」识别后自动清除，日志里能看到 `清除演示数据: 会话 X / 联系人 Y / 模板 Z`。指纹判定要求会话号码属于示例号码、且该会话每条消息都命中示例正文——只要有一句真话，会话就保留。

随时可在 **设置 → 数据 → 演示数据 → 清除演示数据** 手动清理（无可清理内容时按钮置灰）。
## 历史短信导入

程序启动时会读取模组里已保存的短信（默认开启，可在 **设置 → 数据 → 导入历史短信** 关闭），解析 GSM 03.38 PDU 后并入对应会话。

部分模组固件不守规范：DCS 声称有 UDH 实际没有、UCS2 正文标成 GSM7、用户数据前还多几字节。解码器因此不依赖 DCS，而是对「0–8 字节头偏移 × GSM7 / 8-bit / UCS2」逐个尝试，再按可读性评分取最优，短消息和长短信（UDH 分片）都能还原。

导入时号码会归一化（去掉空格、短横线、括号），全零或过短的占位号码直接丢弃；长短信按分片参考号拼成一条；重复判定用「号码 + 正文 + 时间 ±120 秒」，因此反复启动不会产生副本。
## 通知

收到短信时依次触发（都可在设置里关掉）：

1. 屏幕右下角的卡片堆叠，**按会话合并**：同一号码连发多条只占一张，显示「共 N 条新消息 · 最后一条内容」，并回到最下方最新位置。
2. 同屏最多 **4 张**，自下而上堆叠；其余进队列（上限 20 条）依次补上。每张 6.5 秒后消失，鼠标悬停暂停倒计时。
3. 托盘图标在普通与未读图标之间每 520 ms 交替，直到你打开窗口、点「全部标记为已读」，或 2 分钟后自动停。
4. 侧边栏徽标与托盘 tooltip 的未读数同步。

免打扰时段（设置 → 消息 → 免打扰，默认 23:00–07:00，支持跨午夜）只计数不打扰。

提示音默认使用 %WINDIR%\\Media 下的系统音效，可在「设置 → 消息 → 新消息提示音」切换或换成本地 .wav，关掉开关即静音；托盘右键菜单也有「静音提示音」一键切换。免打扰与被静音的会话不会响。

程序图标、窗口左上角标志、托盘图标、闪动图标都由同一份画法 `src/AppIcon.cs` 生成，不会出现四套不一致的图标。`Resources/app.ico`（16–256 px）由 `MbnSmsNext.exe --write-icon Resources\app.ico` 现场生成。

> 为什么不用系统 Toast：未打包的桌面程序想出现在通知中心，必须先有带 AUMID 的开始菜单快捷方式；本机实测只注册 `HKCU\Software\Classes\AppUserModelId` 时 `Windows.UI.Notifications` 不显示任何东西。自绘卡片后位置、堆叠、点击行为都可控。

## 搜索与消息操作

- **全局搜索**：输入即跨全部会话搜正文（不区分大小写，最多 300 条），右侧列出「会话名 + 命中片段 + 时间 + 收发图标」，点一条直接跳到该会话并定位到那条消息。
- **右键菜单**：复制 / 查看全文 / 转发（带正文打开新建消息）/ 重新发送（失败消息）。
- **双击气泡**：查看全文。

## 多模组 / 多 SIM

「设备」页的 **短信设备** 下拉会列出系统暴露的全部短信端点（常见笔记本同时有 `SMS_DEVICE` 与 `SMS_OPERATOR`）。切换后立即解绑旧监听、挂到新设备，选择记在 `settings.smsDevice` 里下次启动保持。只有一个设备时该卡片自动隐藏。

## 数据、隐私与日志

| 项目 | 位置 / 行为 |
| --- | --- |
| 会话、联系人、模板、设置 | `%APPDATA%\MbnSmsNext\data.json`，只在本机，不上传任何服务器 |
| 日志 | `%APPDATA%\MbnSmsNext\logs\app.log`，2 MB 轮转一次并保留一个 `.1` 备份 |
| 日志内容 | **默认脱敏**：号码写成 `+86********953`，正文只记长度（`<12 字>`）；仅在设置里打开「诊断日志」后才记完整内容 |
| 升级兼容 | 文件带 `version` 字段，升版时先把旧文件备份成 `data.json.v<旧版本>.bak` 再迁移 |
| 卸载 | 安装包卸载时询问是否同时删除 `%APPDATA%\MbnSmsNext`（短信属用户数据，默认保留） |

## 已知限制

| 限制 | 原因 | 现状 |
| --- | --- | --- |
| 不支持彩信（MMS） | `Windows.Devices.Sms` 只有 SMS 命名空间，没有 MMS API；彩信需自行实现 MM1 over HTTP + MMSC 账户 | 未实现，界面不提供入口 |
| USSD 为演示回显 | Windows 无公开 USSD API，MBN COM 亦无对应接口；真机需模组 AT 口执行 `AT+CUSD` | 演示模式返回样例文本 |
| 无送达回执 | WinRT 只返回发送是否成功，不暴露 `SMS-STATUS-REPORT` | 状态停在「已发送」 |
| 模组历史短信读不到正文 | 部分驱动 `SmsDeviceMessageStore.GetMessagesAsync` 返回的 `SmsTextMessage` 字段为空 | 只导入条数，不导入正文 |
| 单实例 | 第二次启动只唤醒已有窗口 | 设计如此 |
| 架构 | AnyCPU，x64 实机验证通过；ARM64 未验证 | — |

小提示：托盘图标若在进程被强杀后残留，鼠标悬停即可让系统刷新掉；开机自启写的是当前 EXE 的**绝对路径**，移动或改名程序后需要到设置里关掉再打开一次。

---

## 构建

需要 Windows 自带的 .NET Framework 4.8，无需安装 SDK：

```powershell
cd MbnSmsNext
powershell -ExecutionPolicy Bypass -File .\build.ps1
```

产物：`build\MbnSmsNext.exe`。

| 参数 | 说明 |
| --- | --- |
| `-Run` | 编译后直接启动 |
| `-Clean` | 先清空 `build` |
| `-SkipIcon` | 不重新生成图标 |

`build.ps1` 自动定位 `csc.exe` 与 GAC 里的 WPF 程序集，把 `src/ui/*.xaml`、`lang/*.json`、`Resources/app.ico` 作为嵌入资源打包，生成单文件 EXE。源码按 UTF-8 交给 csc（`/codepage:65001`），代码里直接写中文也不会乱码。

界面 XAML 通过 `XamlReader` 运行时加载，因此布局文件里不能写事件处理器，事件统一在对应的 `*Page.cs` 里绑定；所有界面文案走 `Loc.T(key)`，新增页面时同步补齐三个 JSON。

## 发布与打包

```powershell
# 1) 干净重建
powershell -ExecutionPolicy Bypass -File .\build.ps1 -Clean

# 2) 生成 dist\ 与便携 zip（exe / LICENSE / THIRD-PARTY / 三语 README，可选 Lang\）
powershell -ExecutionPolicy Bypass -File .\pack.ps1 -WithLang

# 3) 代码签名（需要 .pfx；signtool 已随仓库放在 tools\）
powershell -ExecutionPolicy Bypass -File .\sign.ps1 -Pfx .\cert\codesign.pfx -Password "***"

# 4) 安装包（Inno Setup；ISCC 已随仓库放在 tools\）
powershell -ExecutionPolicy Bypass -File .\installer\build-installer.ps1 -SkipPack
```

- `sign.ps1` 对 `build\MbnSmsNext.exe`、`dist\MbnSmsNext.exe`、`dist\*Setup.exe` 依次签名，SHA256 + RFC3161 时间戳，签完立即 `signtool verify /pa`。
- `signtool` 与 Inno Setup 已放在 `tools\` 下（免安装、免管理员）：`tools\signtool\signtool.exe`、`tools\InnoSetup\ISCC.exe`。
- 各条证书路线（SignPath 免费开源、Certum、Azure Trusted Signing、OV/EV、自签）的费用与完整命令见 **[docs/SIGNING.md](docs/SIGNING.md)**。
- 未签名发布时 `pack.ps1` 会生成 `dist\SHA256SUMS.txt`，用户可用 `Get-FileHash .\MbnSmsNext.exe -Algorithm SHA256` 自校验。
- CI：`.github/workflows/ci.yml` 每次 push 构建与打包；`.github/workflows/release.yml` 同一套流程，另有 `publish` 开关用于建 Draft Release（可再接 SignPath / Azure Trusted Signing）。
- 发布包里不要带 `src\`、`lib\winmd\`、`build.ps1`、`docs\`：winmd 只用于编译期，源码在仓库里。
- 版本号集中在 `src/AssemblyInfo.cs`、`src/AppEnv.cs`、`app.manifest`、`installer/MbnSmsNext.iss` 四处，发布前一起改。

## 目录结构

```
MbnSmsNext/
├─ build.ps1                 # 零依赖构建脚本（csc）
├─ pack.ps1                  # dist\ + 便携 zip + SHA256SUMS
├─ sign.ps1                  # Authenticode 签名封装
├─ app.manifest              # PerMonitorV2 DPI、Win10 兼容声明
├─ installer/                # Inno Setup 脚本、语言包、build-installer.ps1
├─ lang/                     # 界面语言（内嵌资源）
├─ lib/winmd/                # Windows SDK 契约 winmd（仅编译期）
├─ Resources/app.ico         # 应用图标（tools/MakeIcon 生成）
├─ tools/                    # MakeIcon、随仓库的 signtool / Inno Setup / gh / git
└─ src/
   ├─ App.cs                 # 入口、单实例、全局异常、命令行
   ├─ AppEnv.cs              # 路径与日志（含脱敏）
   ├─ Loc.cs                 # 多语言
   ├─ Theme.cs               # 配色与设置模型
   ├─ Store.cs               # 持久化、结构升级、CSV
   ├─ Models.cs              # 会话 / 消息 / 联系人 / 设备模型
   ├─ Json.cs                # 极简 JSON 解析与序列化
   ├─ Transport.cs           # ITransportProvider、真实与演示 Provider
   ├─ WinSms.cs              # Windows.Devices.Sms：收发、分段、多模组
   ├─ SmsPacker.cs           # GSM-7 / UCS-2 计费长度与分段
   ├─ NotifyCenter.cs        # 合并、堆叠的通知卡片
   ├─ AppIcon.cs             # 所有图标的唯一画法
   ├─ Dpi.cs                 # DPI 感知初始化与诊断
   ├─ Shell.cs               # 主窗口、导航、托盘、Toast
   ├─ MessagesPage.cs        # 消息
   ├─ ContactsPage.cs        # 联系人
   ├─ TemplatesPage.cs       # 模板
   ├─ DevicePage.cs          # 设备与 USSD
   ├─ SettingsPage.cs        # 设置
   ├─ Dialogs.cs             # 模态对话框
   ├─ Tray.cs                # 托盘图标与菜单
   ├─ Ui.cs                  # XAML 加载与画刷工具
   └─ ui/*.xaml              # 样式表与各页面布局（运行时加载）
```

## 许可证与致谢

[MIT](LICENSE) — Copyright (c) 2026 Krishna Micho。

- 功能与交互参考：*Mobile Broadband SMS Toolkit* by awx.black-it.eu（仅参考功能，未复用代码、资源或二进制）。
- 运行时依赖：.NET Framework 4.8 与 Windows 自带的 WinRT 短信组件；构建期仅使用 `Microsoft.Windows.SDK.Contracts` 的引用程序集。
- 第三方声明全文见 [THIRD-PARTY.md](THIRD-PARTY.md)，版本历史见 [CHANGELOG.md](CHANGELOG.md)。
