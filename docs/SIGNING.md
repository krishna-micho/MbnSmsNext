# 签名与打包：三样东西怎么弄

发布链路一共依赖三个外部件，本文按「怎么拿到 → 怎么验证 → 怎么用」写清楚。

| 依赖 | 用途 | 当前状态 |
| --- | --- | --- |
| `signtool.exe` | 给 exe / 安装包打数字签名 | **已就绪**：`tools\signtool\signtool.exe`（10.0.22621.0，来自 `Microsoft.Windows.SDK.BuildTools` NuGet，免安装、免管理员） |
| Inno Setup 的 `ISCC.exe` | 把 `dist\` 打成单文件安装包 | **已就绪**：`tools\InnoSetup\ISCC.exe`（6.7.4，按当前用户静默安装） |
| 代码签名证书 | 让 Windows 认识签名者，避免 SmartScreen 拦截 | **待办**：需要你申请，见第 3 节 |

---

## 1. signtool（已完成）

已经放进仓库工具目录，`sign.ps1` 会优先找它：

```
MbnSmsNext\tools\signtool\signtool.exe
```

校验方式：

```powershell
.\tools\signtool\signtool.exe verify /? | Select-Object -First 3
```

如果想改用官方 SDK 版本（功能完全一样，只是多几百 MB）：

1. 打开 <https://developer.microsoft.com/windows/downloads/windows-sdk/>
2. 下载 SDK 安装器 → 只勾选 **Windows SDK Signing Tools for Desktop Apps**
3. 装完路径在 `C:\Program Files (x86)\Windows Kits\10\bin\<版本>\x64\signtool.exe`，`sign.ps1` 会自动找到，也可以用 `-SignToolPath` 指定

> 不需要管理员权限的那条路（推荐、也是现在采用的方式）：从 NuGet 取 `Microsoft.Windows.SDK.BuildTools` 包，解压后 `bin\10.0.22621.0\x64\signtool.exe` 即可直接运行。

---

## 2. Inno Setup（已完成）

已经按当前用户装进 `MbnSmsNext\tools\InnoSetup\`，`installer\build-installer.ps1` 会自动定位。

如果你想自己装一份（比如换机器）：

```powershell
# 官方安装器（无 winget 的机器直接下载）
# https://jrsoftware.org/isdl.php  → innosetup-6.7.4.exe
.\innosetup-6.7.4.exe /VERYSILENT /SUPPRESSMSGBOXES /CURRENTUSER /NOICONS /DIR="D:\tools\InnoSetup"
```

简体中文界面需要额外语言包（官方 6.7.4 不再自带），已放到 `tools\InnoSetup\Languages\ChineseSimplified.isl`；换机器时一并复制，或从
<https://raw.githubusercontent.com/jrsoftware/issrc/main/Files/Languages/ChineseSimplified.isl> 重新下载。

编译安装包：

```powershell
powershell -ExecutionPolicy Bypass -File .\installer\build-installer.ps1
# 产物：dist\MbnSmsNext-2.0.6-Setup.exe（约 2.5 MB，内置中文/英文/俄文安装界面）
```

---

## 3. 代码签名证书（需要你申请）

证书决定 SmartScreen 会不会弹「Windows 已保护你的电脑」。四条现实路线，按性价比排序：

### 路线 A：SignPath.io —— 开源项目免费（最推荐给本项目）

- 地址：<https://signpath.io/> → 申请 **SignPath Foundation**（专为开源项目提供免费签名）
- 条件：公开仓库、OSI 认可的开源许可证（本项目是 MIT，符合）
- 流程：注册 → 提交项目（仓库地址 + 许可证）→ 审核通过后给你一个 **SignPath 组织 + 项目 + 签名策略**
- 之后签名在 CI 里做，本地 `sign.ps1` 用不上；`.github/workflows/release.yml` 已留好接入位置
- 优点：**零成本**、私钥不落地、证书链受信任；缺点：需要审核、签名只能在 CI 触发

### 路线 B：Certum Open Source Code Signing —— 约 €50/年

- 地址：<https://certum.eu/en/offer/code-signing/open-source-code-signing>
- 对象：开源项目维护者（需提供仓库链接）
- 流程：下单 → 上传身份证/护照 + 人脸核验 → 1–3 个工作日签发
- 交付形式：**SimplySign 云端证书**（无 .pfx），装 SimplySign Desktop 后本机出现虚拟证书
- 签名命令（用证书主题而不是文件）：

```powershell
powershell -ExecutionPolicy Bypass -File .\sign.ps1 -Subject "Open Source Developer, Your Name"
```

### 路线 C：Azure Trusted Signing —— 约 US$9.99/月

- 地址：<https://azure.microsoft.com/products/trusted-signing>
- 条件：个人需身份验证 + 一定年限的可核查记录；企业需 3 年营业记录
- 好处：微软自有 CA、签名走云端、SmartScreen 信誉建立快
- 命令形态：需要在 `sign.ps1` 里加 `/dlib` 参数（脚本已留 `-Subject` 分支），或直接用 Azure 的 `TrustedSigning` CLI

### 路线 D：传统 OV / EV 证书 —— US$200–500/年

- 渠道：Sectigo、DigiCert、SSL.com、GlobalSign 等
- 现在 CA/B 论坛强制 **硬件令牌（USB/HSM）**，私钥不能导出成 .pfx（老的 .pfx 证书逐步淘汰）
- 拿到的通常是「令牌 + 中间证书」，用主题或指纹签名：

```powershell
# 令牌插上后，先在证书管理器里确认已出现在「个人」
powershell -ExecutionPolicy Bypass -File .\sign.ps1 -Thumbprint <40位指纹>
```

- EV 证书能**立刻**获得 SmartScreen 信誉；OV 需要下载量积累

### 路线 F：零成本速查表

| 方案 | 花钱 | 别人下载后 | 便捷度 |
| --- | --- | --- | --- |
| **SignPath.io Foundation**（开源免费） | 0 | 直接是「已验证的发布者」，无警告 | 申请一次，之后 CI 自动签 |
| **自签证书**（`tools\make-selfsigned.ps1`） | 0 | 仍提示「未知发布者」，除非对方导入你的 `.cer` | 本地一条命令，但分发麻烦 |
| 不签名 + `SHA256SUMS.txt` | 0 | 提示「未知发布者」，可核对哈希 | 最简单 |
| Certum 开源证书 | €50/年 | 正常显示发布者 | 需实名核验 |
| Azure Trusted Signing | $9.99/月 | 正常显示发布者 | 需 Azure 订阅 + 身份验证 |

### 自签证书（已内置脚本）

```powershell
# 生成证书（pfx + cer，默认 10 年、口令 mbnsms），并立即签名
powershell -ExecutionPolicy Bypass -File .\tools\make-selfsigned.ps1 -Sign

# 只生成、不签名
powershell -ExecutionPolicy Bypass -File .\tools\make-selfsigned.ps1
```

用户侧的信任步骤（一次性，需管理员或当前用户同意弹窗）：

```cmd
certutil -addstore -f -user Root cert\MbnSmsNext-selfsigned.cer
certutil -addstore -f -user TrustedPublisher cert\MbnSmsNext-selfsigned.cer
```

导入后 `Get-AuthenticodeSignature` 会显示 `Status: Valid`，且 RFC3161 时间戳链正常（已实测：`Signing Certificate Chain … DigiCert Trusted G4 TimeStamping … Verification successful`）。

> 自签证书的 `cert\` 目录（含私钥 `.pfx`）绝不能提交到仓库，`.gitignore` 已排除。
### 路线 E：暂时不签（开源项目常见做法）

- 发布 `dist\SHA256SUMS.txt`（`pack.ps1` 已自动生成），README 写明校验方式：

```powershell
Get-FileHash .\MbnSmsNext.exe -Algorithm SHA256
# 与 SHA256SUMS.txt 里的值比对
```

- 缺点：首次运行会弹 SmartScreen「更多信息 → 仍要运行」；无法证明二进制与你源码一致
- 折中：GitHub Actions 里做可复现构建 + 附上 `SHA256SUMS.txt`，让用户能自行核对

### 自签证书（只用于内部测试）

```powershell
$c = New-SelfSignedCertificate -Type CodeSigningCert -Subject "CN=MbnSms Next Test" `
     -CertStoreLocation Cert:\CurrentUser\My -NotAfter (Get-Date).AddDays(7)
$pw = ConvertTo-SecureString "test1234" -Force -AsPlainText
Export-PfxCertificate -Cert $c -FilePath .\test.pfx -Password $pw

# 签名（自签不会被信任，verify 会失败，用 -AllowUntrusted 跳过校验）
powershell -ExecutionPolicy Bypass -File .\sign.ps1 -Pfx .\test.pfx -Password "test1234" -AllowUntrusted
```

> 这条链路已经在 2026-12-03 实测跑通：`Successfully signed` → `signtool verify` 报 “certificate chain … not trusted”（自签必然如此）→ 带真实证书时该报错消失。测试证书已从证书库里删除。

---

## 4. 完整发布流程

```powershell
cd C:\Users\Tsukio\Documents\dsh-programing\MbnSmsNext

# 1) 版本号四处一起改：src\AssemblyInfo.cs、src\AppEnv.cs、app.manifest、installer\MbnSmsNext.iss
# 2) 干净重建 + 打包（含 SHA256SUMS.txt、便携 zip）
powershell -ExecutionPolicy Bypass -File .\build.ps1 -Clean
powershell -ExecutionPolicy Bypass -File .\pack.ps1 -WithLang

# 3) 安装包
powershell -ExecutionPolicy Bypass -File .\installer\build-installer.ps1 -SkipPack

# 4) 签名（三选一）
powershell -ExecutionPolicy Bypass -File .\sign.ps1 -Pfx .\cert\codesign.pfx -Password "***"
powershell -ExecutionPolicy Bypass -File .\sign.ps1 -Thumbprint 0123456789ABCDEF0123456789ABCDEF01234567
powershell -ExecutionPolicy Bypass -File .\sign.ps1 -Subject "Open Source Developer, Your Name"

# 5) 校验
.\tools\signtool\signtool.exe verify /pa /v .\dist\MbnSmsNext.exe
.\tools\signtool\signtool.exe verify /pa /v .\dist\MbnSmsNext-2.0.6-Setup.exe
Get-AuthenticodeSignature .\dist\MbnSmsNext.exe | Format-List Status, SignerCertificate
```

签名顺序很重要：**先打包/编译安装包，最后签名**，否则签名会被后续写入覆盖。

---

## 5. CI 里的等价流程

`.github/workflows/release.yml` 已写好骨架：

- `windows-latest` 上跑 `build.ps1` → `pack.ps1` → `build-installer.ps1`
- 若配置了 `SIGNPATH_*` secrets，则走 SignPath 官方 action 签名
- 若配置了 `AZURE_*` secrets，则走 Azure Trusted Signing
- 都没配时，仍然产出 `SHA256SUMS.txt` 并上传 Release 资产
