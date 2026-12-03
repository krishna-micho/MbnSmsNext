# SignPath Foundation 接入清单（MbnSms Next）

SignPath Foundation 给开源项目**免费**签发受信任的 Windows 代码签名证书，私钥保存在他们的 HSM 里，签名在 CI 里完成。
本目录存放接入所需的配置文件；`docs\SIGNING.md` 里有证书路线的全量对比。

---

## 0. 前置条件（必须先生效，否则申请会被退回）

| 条件 | 现状 |
| --- | --- |
| 公开的 GitHub 仓库，含完整可构建源码 | ⚠️ `github.com/krishna-micho` 目前 **0 个公开仓库**，需要先 `git init` + push |
| OSI 认可的开源许可证文件 | ✅ `LICENSE`（MIT） |
| 能从仓库一键构建出发布物 | ✅ `build.ps1` → `pack.ps1` → `installer\build-installer.ps1` |
| 产物由 GitHub Actions 构建 | ✅ `.github\workflows\release.yml` |

推仓库（本机已备好便携版 git：`tools\git\cmd\git.exe`）：

```powershell
cd C:\Users\Tsukio\Documents\dsh-programing\MbnSmsNext
..\..\MbnSmsNext\tools\git\cmd\git.exe init -b main        # 或直接用系统 git
.\tools\git\cmd\git.exe add -A
.\tools\git\cmd\git.exe -c user.name="Krishna Micho" -c user.email="you@example.com" commit -m "MbnSms Next 2.0.6: Windows 短信工具首个开源版本"
.\tools\git\cmd\git.exe remote add origin https://github.com/krishna-micho/MbnSmsNext.git
.\tools\git\cmd\git.exe push -u origin main
```

> `.gitignore` 已排除 `build/`、`dist/`、`cert/`、`tools/signtool/`、`tools/InnoSetup/`、`tools/git/`、`*.pfx`。
> 注意 `lib\winmd\*.winmd` 是构建必需的引用文件（约 6 MB），不要排除。

---

## 1. 申请（只能由你本人操作，约 5 分钟）

1. 打开 <https://signpath.org/> → **Apply for free signing**
2. 用 GitHub 账号登录并授权（这一步绑定 `krishna-micho` 身份）
3. 填表，可直接用下面的文案

### 申请表可用文案

**Project name**

```
MbnSms Next
```

**Repository URL**

```
https://github.com/krishna-micho/MbnSmsNext
```

**License**

```
MIT
```

**Project description**

```
MbnSms Next is a native Windows 10/11 desktop application for sending and
receiving SMS through a mobile broadband (WWAN) modem. It talks to the modem
through the Windows.Devices.Sms WinRT API (SmsDevice / SmsDevice2), manages
conversations, contacts, templates, USSD commands and tray notifications, and
ships in Simplified Chinese, English and Russian.

Stack: C# 5, .NET Framework 4.8, WPF, no third-party runtime dependencies.
Build: a small PowerShell script driving csc.exe; the release workflow runs on
GitHub-hosted windows-latest runners.
Artifacts to be signed: MbnSmsNext.exe (application) and
MbnSmsNext-<version>-Setup.exe (Inno Setup 6 installer).
```

**Why do you need code signing?**

```
Users download a Windows executable; without a signature Windows SmartScreen
blocks the download with "Unknown publisher". Signing lets users verify that
the binary they run was built from this public repository.
```

**Anything else we should know?**

```
The application was inspired by the feature set of the closed-source
"Mobile Broadband SMS Toolkit" (awx.black-it.eu), but it is an independent
implementation: no code was reused, and the UI, code base and data format are
original. All builds run on GitHub-hosted runners; no self-hosted runner is used.
```

---

## 2. 审核通过后（一次性配置，约 10 分钟）

1. **安装 SignPath GitHub App**：<https://github.com/apps/signpath> → Install → 选择 `MbnSmsNext` 仓库（用于审计日志评估）
2. SignPath 后台新建 Project（Trusted Build System 选 **GitHub.com**），记下四个值：
   - `organization id`（形如 `1a2b3c4d-…`）
   - `project slug`（形如 `mbnsms-next`）
   - `signing policy slug`（一般 `release-signing`）
   - API token（用户设置里生成，权限选 submitter）
3. 在 GitHub 仓库设置：
   - Settings → Secrets and variables → **Actions → Secrets**：`SIGNPATH_API_TOKEN`
   - **Variables**：`SIGNPATH_ORGANIZATION_ID`、`SIGNPATH_PROJECT_SLUG`、`SIGNPATH_SIGNING_POLICY`（可选，默认 `release-signing`）
4. 上传 Artifact Configuration：SignPath 项目里新建 Artifact Configuration，把 `signpath\artifact-configuration.xml` 的内容粘进去，slug 记作 `mbnsms-next`（workflow 里叫 `artifact-configuration-slug`，可省略用默认）
5. 运行 `Actions → release → Run workflow`，填版本号 `2.0.6`
6. 在 SignPath 网页里批准这次签名请求（首次通常需要人工批准；也可配 policy 自动批）
7. 下载已签名的产物，本地校验：

```powershell
.\tools\signtool\signtool.exe verify /pa /v .\dist\MbnSmsNext.exe
Get-AuthenticodeSignature .\dist\MbnSmsNext.exe | Format-List Status, SignerCertificate
# 期望：Status = Valid，签名者为 SignPath Foundation 的代码签名证书
```

---

## 3. workflow 里的对应关系

| workflow 参数 | 值 |
| --- | --- |
| `uses` | `signpath/github-action-submit-signing-request@v3` |
| `api-token` | `${{ secrets.SIGNPATH_API_TOKEN }}` |
| `organization-id` | `${{ vars.SIGNPATH_ORGANIZATION_ID }}` |
| `project-slug` | `${{ vars.SIGNPATH_PROJECT_SLUG }}` |
| `signing-policy-slug` | `${{ vars.SIGNPATH_SIGNING_POLICY || 'release-signing' }}` |
| `artifact-configuration-slug` | 可选，留空用默认配置 |
| `github-artifact-id` | `${{ steps.upload-artifact.outputs.artifact-id }}` |
| `wait-for-completion` | `true` |
| `output-artifact-directory` | `signed` |

约束（SignPath 会检查）：

- 所有 job 必须跑在 **GitHub 托管 runner** 上（`windows-latest` 符合）
- 待签文件必须先经 `actions/upload-artifact@v4+` 上传成 workflow artifact
- `upload-artifact` 默认打包成 ZIP，所以 `artifact-configuration.xml` 的根元素是 `<zip-file>`
- 若改用 `archive: false` 直传文件，则给 action 加 `skip-decompress: true`，且 Artifact Configuration 根改为 `<directory>` 或直接 `<pe-file>`

---

## 4. 本地也能用同一套产物验证

签名前后都可以用 `dist\SHA256SUMS.txt` 交叉核对，确认 SignPath 没有改包：

```powershell
Get-FileHash .\dist\MbnSmsNext.exe -Algorithm SHA256
```
