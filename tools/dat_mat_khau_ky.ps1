# Đặt mật khẩu khoá ký AR Lab vào biến môi trường của tài khoản Windows (một lần trên mỗi máy build).
# Mật khẩu chỉ gõ ở đây, không hiện trên màn hình, không ghi vào tệp nào. Khoá dạng PKCS12 nên kho và khoá dùng chung một mật khẩu.
$an = Read-Host "Mat khau kho khoa arlab-release.jks" -AsSecureString
$mk = [Runtime.InteropServices.Marshal]::PtrToStringBSTR([Runtime.InteropServices.Marshal]::SecureStringToBSTR($an))
if ([string]::IsNullOrEmpty($mk)) { Write-Host "Chua nhap mat khau, khong doi gi."; exit 1 }
[Environment]::SetEnvironmentVariable("ARLAB_KS_PASS", $mk, "User")
[Environment]::SetEnvironmentVariable("ARLAB_KEY_PASS", $mk, "User")
Write-Host "Da dat ARLAB_KS_PASS va ARLAB_KEY_PASS cho tai khoan Windows nay."
