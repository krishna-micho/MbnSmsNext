# MbnSms Next

[![ci](https://github.com/krishna-micho/MbnSmsNext/actions/workflows/ci.yml/badge.svg)](https://github.com/krishna-micho/MbnSmsNext/actions/workflows/ci.yml)
[![release](https://img.shields.io/github/v/release/krishna-micho/MbnSmsNext?include_prereleases&sort=semver)](https://github.com/krishna-micho/MbnSmsNext/releases)
[![license](https://img.shields.io/badge/license-MIT-blue.svg)](LICENSE)
[![platform](https://img.shields.io/badge/platform-Windows%2010%20%2F%2011-lightgrey.svg)](#requirements)

**English** · [简体中文](README.zh-CN.md) · [Русский](README.ru-RU.md)

**Download:** [installer](https://github.com/krishna-micho/MbnSmsNext/releases/latest) · portable ZIP is attached to the same release · verify with `SHA256SUMS.txt`

A desktop SMS client for **Windows 10 / 11** that talks to the mobile-broadband modem already built into the machine. The interface is written from scratch in the Fluent / WinUI style, with eleven UI languages (Simplified and Traditional Chinese, English, Russian, French, German, Spanish, Italian, Japanese, Korean and Arabic with full right-to-left layout), light and dark themes, a resident tray icon and optional autostart.

- **Open source** — MIT License, sources and release builds at <https://github.com/krishna-micho>.
- **Single file** — `MbnSmsNext.exe`, ~1 MB, needs only the .NET Framework 4.8 that ships with Windows. No runtime install, no installer required.
- **Zero third-party dependencies** — no NuGet, no MSBuild; the sources are compiled straight by `csc`, XAML is embedded and loaded at runtime.
- **Credit** — the feature set follows black-it's *Mobile Broadband SMS Toolkit* (<https://awx.black-it.eu/en/software/mobile%20broadband%20sms%20toolkit/index.htm>). This is an independent implementation; no code, resources or binaries from that project are used.

---

## Features

| Area | What it does |
| --- | --- |
| Conversations | Conversation list + bubble thread, grouped by day, unread badges, pin / mute / delete / mark all read, filter box, live character and SMS-part counter (70 chars per part), per-message state (sending / sent / failed). Cards show a star at the left edge and a delete button at the right edge on hover, and the header has a `Select` mode for batch actions (read / star / mute / delete) |
| New message | Separate dialog, recipient field with contact suggestions, multi-line body, insert a template with one click |
| Contacts | Create, edit, delete, search by name / number / group / note, CSV import and export (both the 7-column MbnSms layout and the common 4-column layout), start a conversation straight from a contact |
| Templates | Card-based library of frequent replies, inserted into the composer |
| Device | Modem and SIM overview, operator, own number, registration state, network type, signal strength, IMEI / IMSI, USSD command execution |
| Settings | Theme (system / light / dark), 7 accent colours, UI language, confirm before sending, Enter to send, new-message alerts, message sound (built-in / custom .wav / mute), quiet hours, diagnostic logging, autostart, data export, restore defaults |
| Notifications | Screen-corner cards merged per conversation, up to 4 visible with the rest queued, tray icon that flashes between normal and unread states |
| Other | Single instance (a second launch raises the existing window), window size remembered, live theme following the system setting, crash guard with logging |

## Requirements

| Item | Requirement |
| --- | --- |
| OS | Windows 10 version 1809 (build 17763) or newer, or Windows 11 |
| Runtime | .NET Framework 4.8 — included in Windows 10 1903+ and Windows 11 |
| Hardware | A WWAN / mobile-broadband modem with SMS support, or a SIM the OS can address through `Windows.Devices.Sms` |
| Disk | ~1.5 MB for the program, a few hundred KB of data under `%APPDATA%` |

If no modem is detected the program still starts in **demo mode**: device data is sample data and messages run through the whole UI flow (including state transitions) without touching the network.

## Install and run

**Portable** — unzip and run `MbnSmsNext.exe`. Nothing is written next to the executable; all state lives in `%APPDATA%\MbnSmsNext`.

**Installer** — `MbnSmsNext-2.0.8-Setup.exe` (64-bit) or `MbnSmsNext-2.0.8-x86-Setup.exe` (32-bit) installs for the current user (no admin prompt), with setup screens in nine languages, an optional desktop shortcut and an optional "start with Windows" task. Both packages ship the same AnyCPU program; they differ only in the architecture check and the install folder, and the wizard verifies .NET Framework 4.8.

Behaviour worth knowing:

- **Minimise** (title-bar − or Win+↓) always goes to the taskbar; the tray icon stays resident regardless.
- **Close** (title-bar ✕) follows *Settings → Tray → When closing the window*: **move to notification area** (default) or **exit**. The first close asks once, then remembers.

## Keyboard shortcuts

| Keys | Action |
| --- | --- |
| `Ctrl + N` | New message |
| `Ctrl + F` | Focus the conversation search box |
| `Ctrl + 1..5` | Messages / Contacts / Templates / Device / Settings |
| `Enter` | Send (can be switched to "insert line break") |
| `Shift + Enter` | Insert line break |
| `Esc` | Close the current dialog |

---

## Real SMS transport

The UI is fully decoupled from the transport; `src/Transport.cs` exposes the device entry point:

```csharp
public interface ITransportProvider
{
    bool TryGetDevice(out DeviceInfo info);
    bool TrySend(string number, string body, SmsMessage message);
    bool TryMarkRead(Thread t);
}
```

Assign an implementation to `Transport.Current.Provider` and it takes over. Three ways to plug in a modem:

1. **WinRT (used by this project).** `Windows.Devices.Sms.SmsDevice.GetDeviceSelector()` → `SmsDevice.FromIdAsync()` for receiving (`SmsMessageReceived`), `SmsDevice2.SendMessageAndGetResultAsync()` for sending; operator, own number, IMEI and signal come from `netsh mbn show interfaces`.
2. **Classic MBN COM** (`IMbnSms` via `wwanapi.dll`). Verified on this hardware: sending works, but none of the MBN objects implement `IConnectionPointContainer` here, so `IMbnSmsEvents` (and therefore SMS reading) is unavailable — which is why WinRT was chosen.
3. **AT commands** over a serial port (`AT+CMGS`, `AT+CMGL`, `AT+CUSD`) when the modem exposes one.

If the system is missing `Windows.Devices.Sms.winmd` (common on LTSC images), the four official `Microsoft.Windows.SDK.Contracts` 19041 winmd files in `lib\winmd\` are referenced at compile time, so no system files are modified.

### Sending from the command line

```bat
MbnSmsNext.exe --send +8613800000000 "hello from the CLI"
MbnSmsNext.exe --autostart on
MbnSmsNext.exe --autostart off
MbnSmsNext.exe --tray
```

`--send` prints `device: <number> <operator>`, `queued=True` and `status=sent|failed` and also appends to the log.

## Send state machine and long messages

Sending is not fire-and-forget:

| State | Meaning | In the UI |
| --- | --- | --- |
| `sending` | Submitted to the modem, waiting | Spinner in the bubble meta row |
| `sent` | Modem reported success | Single check mark |
| `failed` | Modem error or 45 s timeout | Red outline, failure glyph, **Resend** in the context menu |

The result is collected on a worker thread and written back on the UI thread. The failure reason (`SmsModemErrorCode`, timeout, exception text) is stored on the message and visible in *View full text*; every resend increments `Retries` and clears the previous error first.

**Long messages** are measured by `src/SmsPacker.cs`: GSM-7 is 160 characters single / 153 per part, UCS-2 (CJK) is 70 / 67. The counter under the composer shows the real number of billed parts and turns red past 8. On send, Windows/modems normally concatenate with UDH; if the whole-message send fails and the body spans more than one part, the app falls back to sending part by part.

Incoming multipart messages are reassembled: parts are buffered by `PartReferenceId` until `PartCount` is reached, so a long SMS never shows up as fragments.

## Demo data

Example content (6 contacts, 5 conversations, 3 templates) is only written on first run when **no real SMS transport is detected**, and every record carries a `demo` flag. With a modem present nothing is seeded and `demoMode` stays false.

Upgrading from 2.0.9 or earlier: those records have no flag, so the app identifies them at startup by flag **or** content fingerprint and removes them (`清除演示数据: 会话 X / 联系人 Y / 模板 Z` in the log). A conversation survives as soon as it contains any real message, so genuine 10086 history is never touched.

You can also clean up manually under **Settings → Data → Demo data → Clear demo data** (greyed out when there is nothing to clear).
## Stored message import

On startup the app reads the messages already stored on the modem (on by default; switch it off under **Settings → Data → Import stored messages**) and merges them into the matching conversations after decoding the GSM 03.38 PDU.

Some firmware is not spec-compliant: DCS claims a UDH that is not there, UCS2 bodies are flagged as GSM7, and a few records carry extra leading bytes. The decoder therefore ignores DCS and tries every combination of "0–8 byte header offset × GSM7 / 8-bit / UCS2", keeping the reading that scores best as text — which also restores concatenated (UDH) messages.

Numbers are normalised on import (spaces, dashes and brackets removed), all-zero or too-short placeholders are dropped, fragments are stitched by their reference number, and duplicates are judged by "number + body + time ±120 s", so restarts never create copies.
## Notifications

On an incoming message, in this order (each can be turned off):

1. A screen-corner card stack — merged per conversation: consecutive messages from the same number take **one** card reading "N new messages · last line", and the card jumps back to the bottom.
2. At most **4 cards** are visible, bottom-up; the rest wait in a queue of 20 and slide in as cards expire. Each card lives 6.5 s and pauses while hovered.
3. The tray icon alternates between the normal and unread icons every 520 ms until you open the window, mark all read, or 2 minutes pass.
4. Sidebar badge and tray tooltip counts stay in sync.

Quiet hours (*Settings → Messaging → Quiet hours*, default 23:00–07:00, overnight allowed) keep the count but suppress the alerts.

The message sound uses the Windows %WINDIR%\\Media clips by default; switch it under *Settings → Messaging → Message sound*, point it at any local .wav, or turn the switch off to mute — the tray menu also has a one-click **Mute sound**. Quiet hours and muted conversations stay silent.

Program icon, title-bar mark, tray icon and flashing icon are all rendered by one routine (`src/AppIcon.cs`), so they can never drift apart. `Resources/app.ico` (16–256 px) is generated by `MbnSmsNext.exe --write-icon Resources\app.ico`.

> Why not the system toast API: an unpackaged desktop app only shows toasts once it has a Start-menu shortcut carrying an AUMID; registering `HKCU\Software\Classes\AppUserModelId` alone produced nothing on the test machine. The custom card stack keeps position, stacking and click behaviour under control.

## Search and message actions

- **Blacklist** — *Settings → Data → Blacklist* blocks a number silently: no toast, no sound, no tray flash and no unread badge, while the message itself is still stored in its conversation. A red lock marks the conversation, and the conversation header has a one-click *Block this number* / *Unblock* toggle. Numbers are normalised, so the same number written with or without its country code matches.- **Global search** — typing searches the bodies of every conversation (case-insensitive, up to 300 hits) and shows a result list with peer, snippet, time and direction; clicking a hit opens that conversation and scrolls to the message.
- **Context menu** — copy, view full text, forward (opens a new message pre-filled), resend for failed messages.
- **Double click** — view the full text.

## Multiple modems / SIMs

The *Device* page lists every SMS endpoint the system exposes (`SMS_DEVICE` and `SMS_OPERATOR` both exist on a typical laptop) in a **SMS device** drop-down. Switching rebinds the receive listeners immediately and is stored in `settings.smsDevice`. The card hides itself when only one device is present.

## Data, privacy and logs

| Item | Location / behaviour |
| --- | --- |
| Conversations, contacts, templates, settings | `%APPDATA%\MbnSmsNext\data.json` — local only, nothing is uploaded |
| Log | `%APPDATA%\MbnSmsNext\logs\app.log`, rotated at 2 MB with one `.1` backup |
| Log content | **Redacted by default**: numbers appear as `+86********953`, bodies as `<12 chars>`. Full content is logged only while *diagnostic logging* is enabled in Settings |
| Schema upgrades | The file carries a `version` field; upgrading backs the old file up to `data.json.v<old>.bak` before migrating |
| Uninstall | The installer asks whether to delete `%APPDATA%\MbnSmsNext`; message history is user data and is kept by default |

## Known limitations

| Limitation | Why | Current state |
| --- | --- | --- |
| No MMS | `Windows.Devices.Sms` is SMS-only; MMS needs MM1 over HTTP with an MMSC account | Not implemented, no UI entry |
| USSD is a demo echo | Windows exposes no public USSD API and MBN COM has none either; a real modem needs `AT+CUSD` over a serial port | Sample replies in demo mode |
| No delivery reports | WinRT returns success/failure only, `SMS-STATUS-REPORT` is not exposed | State stops at "sent" |
| Modem history bodies are empty | On some drivers `SmsDeviceMessageStore.GetMessagesAsync` returns empty `SmsTextMessage` fields | Counts are imported, bodies are not |
| Single instance | A second launch only raises the existing window | By design |
| Architecture | AnyCPU, verified on x64; ARM64 untested | — |

Small notes: if the tray icon lingers after a forced kill, hover over it and Windows refreshes it; autostart stores the **absolute path** of the current EXE, so after moving or renaming the program toggle it off and on again in Settings.

---

## Build

Only the .NET Framework 4.8 that ships with Windows is needed — no SDK:

```powershell
cd MbnSmsNext
powershell -ExecutionPolicy Bypass -File .\build.ps1
```

Output: `build\MbnSmsNext.exe`.

| Flag | Effect |
| --- | --- |
| `-Run` | Start the app after building |
| `-Clean` | Wipe `build` first |
| `-SkipIcon` | Do not regenerate the icon |

`build.ps1` locates `csc.exe` and the WPF assemblies in the GAC, embeds `src/ui/*.xaml`, `lang/*.json` and `Resources/app.ico`, and compiles a single file. Sources are handed to csc as UTF-8 (`/codepage:65001`), so Chinese string literals in code are safe.

UI XAML is loaded through `XamlReader` at runtime, therefore layout files must not declare event handlers — events are wired in the matching `*Page.cs`. All UI text goes through `Loc.T(key)`; adding a page means adding the keys to the three JSON files.

## Publish and pack

```powershell
# 1) clean rebuild
powershell -ExecutionPolicy Bypass -File .\build.ps1 -Clean

# 2) dist\ + portable zip (exe / LICENSE / THIRD-PARTY / READMEs, optional Lang\)
powershell -ExecutionPolicy Bypass -File .\pack.ps1 -WithLang

# 3) code signing (needs a .pfx; signtool ships in tools\)
powershell -ExecutionPolicy Bypass -File .\sign.ps1 -Pfx .\cert\codesign.pfx -Password "***"

# 4) installer (Inno Setup; ISCC ships in tools\)
powershell -ExecutionPolicy Bypass -File .\installer\build-installer.ps1 -SkipPack
```

- `sign.ps1` signs `build\MbnSmsNext.exe`, `dist\MbnSmsNext.exe` and `dist\*Setup.exe` with SHA256 and an RFC3161 timestamp, then runs `signtool verify /pa`.
- `signtool` and Inno Setup are vendored under `tools\` (portable, no admin needed): `tools\signtool\signtool.exe`, `tools\InnoSetup\ISCC.exe`.
- Every signing option — free SignPath for open source, Certum, Azure Trusted Signing, OV/EV, self-signed — is documented with commands and prices in **[docs/SIGNING.md](docs/SIGNING.md)**.
- Unsigned builds still ship `dist\SHA256SUMS.txt`, so users can check `Get-FileHash .\MbnSmsNext.exe -Algorithm SHA256`.
- CI: `.github/workflows/ci.yml` builds and packages on every push; `.github/workflows/release.yml` runs the same pipeline with an optional `publish` input to create a draft release (and optionally submit to SignPath / Azure Trusted Signing).
- Never ship `src\`, `lib\winmd\`, `build.ps1` or `docs\`: the winmd files are compile-time only.
- The version number lives in four places — `src/AssemblyInfo.cs`, `src/AppEnv.cs`, `app.manifest`, `installer/MbnSmsNext.iss` — change them together.

## Project layout

```
MbnSmsNext/
├─ build.ps1                 # zero-dependency build (csc)
├─ pack.ps1                  # dist\ + portable zip + SHA256SUMS
├─ sign.ps1                  # Authenticode signing wrapper
├─ app.manifest              # PerMonitorV2 DPI, Windows 10 compatibility
├─ installer/                # Inno Setup script, languages, build-installer.ps1
├─ lang/                     # UI strings (embedded resources)
├─ lib/winmd/                # Windows SDK contract winmd files (compile-time)
├─ Resources/app.ico         # application icon (generated by tools/MakeIcon)
├─ tools/                    # MakeIcon, vendored signtool / Inno Setup / gh / git
└─ src/
   ├─ App.cs                 # entry point, single instance, crash guard, CLI
   ├─ AppEnv.cs              # paths, logging (with redaction)
   ├─ Loc.cs                 # localisation
   ├─ Theme.cs               # palette and settings model
   ├─ Store.cs               # persistence, schema upgrades, CSV
   ├─ Models.cs              # thread / message / contact / device models
   ├─ Json.cs                # minimal JSON parser and writer
   ├─ Transport.cs           # ITransportProvider, real and demo providers
   ├─ WinSms.cs              # Windows.Devices.Sms: send, receive, parts, devices
   ├─ SmsPacker.cs           # GSM-7 / UCS-2 length and splitting
   ├─ NotifyCenter.cs        # merged, stacked notification cards
   ├─ AppIcon.cs             # single source of truth for every icon
   ├─ Dpi.cs                 # DPI awareness bootstrap and diagnostics
   ├─ Shell.cs               # window, navigation, tray, toasts
   ├─ MessagesPage.cs        # messages
   ├─ ContactsPage.cs        # contacts
   ├─ TemplatesPage.cs       # templates
   ├─ DevicePage.cs          # device and USSD
   ├─ SettingsPage.cs        # settings
   ├─ Dialogs.cs             # modal dialogs
   ├─ Tray.cs                # tray icon and menu
   ├─ Ui.cs                  # XAML loading and brush helpers
   └─ ui/*.xaml              # styles and page layouts (loaded at runtime)
```

## License and credits

[MIT](LICENSE) — Copyright (c) 2026 Krishna Micho.

- Feature and interaction reference: *Mobile Broadband SMS Toolkit* by awx.black-it.eu (features only; no code, assets or binaries reused).
- Runtime dependencies: the .NET Framework 4.8 and the Windows WinRT SMS components. Only the `Microsoft.Windows.SDK.Contracts` reference assemblies are used, at build time.
- Full third-party notices: [THIRD-PARTY.md](THIRD-PARTY.md). Release history: [CHANGELOG.md](CHANGELOG.md).
