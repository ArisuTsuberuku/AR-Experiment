# Phát hành một bản app AR Lab: build ký khoá phát hành → kiểm → GitHub Release → sửa tools/app.json.
# Dùng: tăng bundleVersion / bundleVersionCode trong unity/ARLab/Assets/Editor/ARLabSetup.cs, rồi
#   powershell -ExecutionPolicy Bypass -File tools\phat_hanh_app.ps1 -GhiChu "điều mới trong bản này"
# Sau đó commit + push: workflow "Phát hành gói" đưa app.json lên máy chủ, app đang cài sẽ hiện dải "Có bản mới".
# -KhongPhatHanh: chỉ build và kiểm (không tạo Release, không sửa app.json).
param([Parameter(Mandatory = $true)][string]$GhiChu, [int]$ToiThieu = 0, [switch]$KhongPhatHanh)
$ErrorActionPreference = 'Stop'
$goc = Split-Path $PSScriptRoot
$sdk = 'D:\Unity\6000.6.9f1\Editor\Data\PlaybackEngines\AndroidPlayer'
$env:JAVA_HOME = "$sdk\OpenJDK"
$bt = Get-ChildItem "$sdk\SDK\build-tools" | Sort-Object Name | Select-Object -Last 1 -ExpandProperty FullName
$apk = "$goc\work\build\ARLab.apk"
$nhatKy = "$goc\work\logs\build.log"

$cs = Get-Content "$goc\unity\ARLab\Assets\Editor\ARLabSetup.cs" -Raw -Encoding UTF8
$ban = [regex]::Match($cs, 'bundleVersion = "([\d.]+)"').Groups[1].Value
$ma = [int][regex]::Match($cs, 'bundleVersionCode = (\d+)').Groups[1].Value
Write-Host "Build AR Lab $ban (ma $ma)..."
& 'D:\Unity\6000.6.9f1\Editor\Unity.exe' -batchmode -projectPath "$goc\unity\ARLab" -buildTarget Android `
    -executeMethod ARLabSetup.SetupAndBuild -logFile $nhatKy | Out-Null
if ($LASTEXITCODE -ne 0) { throw "Build loi, xem $nhatKy" }
if (-not (Select-String -Path $nhatKy -SimpleMatch 'ky khoa phat hanh' -Quiet)) { throw 'APK ky bang khoa DEBUG: dat config.local.json "keystore" va chay tools\dat_mat_khau_ky.ps1' }

$ky = & "$bt\apksigner.bat" verify --print-certs $apk 2>$null
if ($LASTEXITCODE -ne 0 -or ($ky -match 'CN=Android Debug')) { throw "apksigner: chu ky khong hop le`n$ky" }
$badging = & "$bt\aapt.exe" dump badging $apk
if (-not ($badging -match "versionCode='$ma' versionName='$ban'")) { throw "APK khong dung phien ban $ban ($ma)" }
$sha = ($ky | Select-String 'certificate SHA-256 digest: (\w+)').Matches[0].Groups[1].Value
Write-Host "Dat: $ban ($ma), chung chi SHA-256 $sha, $([math]::Round((Get-Item $apk).Length / 1MB, 1)) MB"
if ($KhongPhatHanh) { exit 0 }

gh release create "app-v$ban" "$apk" --repo ArisuTsuberuku/AR-Experiment --title "AR Lab $ban" --notes $GhiChu
if ($LASTEXITCODE -ne 0) { throw 'gh release create loi' }

$app = Get-Content "$goc\tools\app.json" -Raw -Encoding UTF8 | ConvertFrom-Json
$app.phienBan = $ban
$app.maPhienBan = $ma
$app.ghiChu = $GhiChu
if ($ToiThieu -gt 0) { $app.toiThieu = $ToiThieu }
[IO.File]::WriteAllText("$goc\tools\app.json", ($app | ConvertTo-Json) + "`n", (New-Object Text.UTF8Encoding $false))
Write-Host "Da tao Release app-v$ban va sua tools\app.json. Con: git commit + push de dua app.json len may chu."
