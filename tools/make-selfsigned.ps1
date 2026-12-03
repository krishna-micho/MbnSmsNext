param(
    [string]$Subject = "CN=MbnSms Next (self-signed)",
    [int]$Days = 3650,
    [string]$OutDir = "cert",
    [string]$Password = "mbnsms",
    [switch]$Sign
)

# 零成本本地方案：生成一张自签代码签名证书、导出 pfx/cer，并可立即给发布物签名。
# 注意：自签证书不在微软信任链里，别人下载后仍然是"未知发布者"，
#       除非对方把导出的 .cer 装进"受信任的根证书颁发机构"。适合内测/自用分发。
$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent (Split-Path -Parent $MyInvocation.MyCommand.Definition)
$out = Join-Path $root $OutDir
New-Item -ItemType Directory -Path $out -Force | Out-Null

Write-Host ("creating self-signed code signing cert: " + $Subject)
$cert = New-SelfSignedCertificate `
    -Type CodeSigningCert `
    -Subject $Subject `
    -CertStoreLocation Cert:\CurrentUser\My `
    -KeyUsage DigitalSignature `
    -KeyExportPolicy Exportable `
    -KeyLength 3072 `
    -HashAlgorithm SHA256 `
    -NotAfter (Get-Date).AddDays($Days)

$pfx = Join-Path $out 'MbnSmsNext-selfsigned.pfx'
$cer = Join-Path $out 'MbnSmsNext-selfsigned.cer'
$sec = ConvertTo-SecureString -String $Password -Force -AsPlainText
Export-PfxCertificate -Cert $cert -FilePath $pfx -Password $sec | Out-Null
Export-Certificate -Cert $cert -FilePath $cer | Out-Null

Write-Host ("thumbprint : " + $cert.Thumbprint)
Write-Host ("pfx        : " + $pfx)
Write-Host ("cer        : " + $cer)
Write-Host ("valid until: " + $cert.NotAfter.ToString('yyyy-MM-dd'))

if ($Sign) {
    & powershell -NoProfile -ExecutionPolicy Bypass -File (Join-Path $root 'sign.ps1') `
        -Pfx $pfx -Password $Password -AllowUntrusted
}
