# Tạo khoá ký phát hành AR Lab (một lần duy nhất). Mật khẩu lấy từ biến ARLAB_KS_PASS đã đặt bằng tools/dat_mat_khau_ky.ps1,
# không gõ, không in ra. Khoá dạng PKCS12 nên mật khẩu kho và mật khẩu khoá là một.
param([string]$Tep = 'D:\Khoa-ky\AR-Lab\arlab-release.jks')
$keytool = 'D:\Unity\6000.6.9f1\Editor\Data\PlaybackEngines\AndroidPlayer\OpenJDK\bin\keytool.exe'
if (Test-Path $Tep) { Write-Host "Da co $Tep - khong tao de len (mat khoa cu = khong cap nhat duoc app da cai)."; exit 1 }
$env:ARLAB_KS_PASS = [Environment]::GetEnvironmentVariable('ARLAB_KS_PASS', 'User')
if (-not $env:ARLAB_KS_PASS) { Write-Host 'Chua dat mat khau: chay tools\dat_mat_khau_ky.ps1 truoc.'; exit 1 }
New-Item -ItemType Directory -Path (Split-Path $Tep) -ErrorAction SilentlyContinue | Out-Null
& $keytool -genkeypair -v -keystore $Tep -storetype PKCS12 -alias arlab -keyalg RSA -keysize 4096 -validity 10000 `
    -dname 'CN=AR Lab, OU=Vat li, O=AR Experiment, C=VN' -storepass:env ARLAB_KS_PASS -keypass:env ARLAB_KS_PASS
exit $LASTEXITCODE
