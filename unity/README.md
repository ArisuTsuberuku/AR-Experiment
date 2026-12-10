# Unity — app AR Lab

Dự án: `unity/ARLab`. Chỉ mở từ `D:\Dev\AR-Experiment\unity\ARLab` (đường dẫn không dấu, ngoài OneDrive).

| Hạng mục | Giá trị |
|---|---|
| Unity | 6000.6.9f1 (Unity 6.6), cài ở `D:\Unity`; nâng lên 6.7 LTS khi phát hành |
| Render pipeline | URP (mẫu `urp-blank`); renderer `Assets/Settings/Mobile_Renderer.asset` và `PC_Renderer.asset` đã có `ARBackgroundRendererFeature`. `ARLabSetup` bật Opaque Texture (kính khúc xạ), khoảng cách bóng 3 m, bóng mềm, nhận bóng cho vật trong suốt |
| Gói | AR Foundation 6.6.2, Google ARCore XR Plugin 6.6.2, glTFast 6.21.0, Input System 1.20.1, unity-webview (gree, bản `package-nofragment`, ghim commit `950cfba`) |
| Android | `vn.arexperiment.arlab`, API tối thiểu 26, IL2CPP ARM64, OpenGL ES 3, màn hình dọc |
| Cảnh | `Assets/Scenes/ARLab.unity` (do `ARLabSetup` dựng lại): đèn, Camera Xem3D, MoHinh, Giao dien (UIDocument). Mở app **không** nạp XR |

## Mã nguồn

| File | Việc |
|---|---|
| `Assets/Scripts/GoiThiNghiem.cs` | Lớp nạp gói `KhoGoi`: danh mục lấy từ Firebase (`https://arlab-thi-nghiem.web.app`) → bản lưu lần trước → bản đóng sẵn trong APK. Tệp của gói lấy từ bộ nhớ đệm (`persistentDataPath/goi/<mã>/<phiên bản>/`) → APK nếu cùng phiên bản → tải từ máy chủ rồi lưu. Nhãn Mới / Bản cập nhật / Cần cập nhật app |
| `Assets/Scripts/XemMoHinh3D.cs` | Xem 3D bằng camera thường: kéo để xoay, chụm hoặc lăn chuột để phóng to; có giới hạn góc và khoảng cách |
| `Assets/Scripts/BangTenBoPhan.cs` | Tên hiển thị của bộ phận theo tên nút GLB (tạm đặt trong app, định dạng gói chưa có trường này) |
| `Assets/UI/` | Giao diện UI Toolkit: `ARLab.uxml`, `ARLab.uss`, theme `ARLab.tss`, `AppARLab.cs`; phông Be Vietnam Pro (OFL) trong `Fonts/` |
| `Assets/Scripts/PhienAR.cs` | Nạp XR khi vào màn AR, gỡ hẳn khi rời |
| `Assets/UI/ManHinhAR.cs` | Màn AR: vòng ngắm, đặt / dời / xoay / chụm, thanh công cụ (Tỉ lệ 1:1 · Chú thích · Tách rời · Chụp · Thông tin), kéo dọc trên thấu kính để nâng que 0–6 cm, ước lượng ánh sáng ARCore, tự tắt sau 2 phút |
| `Assets/Scripts/ThauKinhKhucXa.cs` + `Assets/Shaders/KinhKhucXa.shader` | Kính thấu kính mỏng: nhìn qua kính thấy nền phóng / lật theo f (đọc từ `extras` của nút `ThauKinh` trong GLB) |
| `Assets/Shaders/BongDo.shader` | Mặt phẳng trong suốt dưới mô hình chỉ hiện bóng đổ |
| `Assets/Scripts/ChupAnh.cs` | Lưu ảnh chụp vào Thư viện ảnh (Android 10+: MediaStore; 8–9: xin quyền ghi bộ nhớ) |
| `Assets/Scripts/GocNhin.cs` | Hàm thuần: vị trí camera so với mô hình → góc nhìn `truoc / trai / phai / sau / tren` + độ (vùng đệm 10°) |
| `Assets/Shaders/ChuPhang.shader` | Màu phẳng có che khuất cho vòng phương hướng và chữ nằm trên mặt bàn |
| `Assets/Scripts/LinkYouTube.cs`, `KhoVideo5Goc.cs` | Tách mã YouTube từ link; lưu 5 mã theo thí nghiệm (PlayerPrefs), chuỗi cấu hình `ARLAB-V5`, chọn góc thay thế |
| `Assets/Scripts/NhatKy.cs` | Log ra `persistentDataPath/logs/arlab.log` (xoay vòng 1 MB); "Gửi nhật ký": tệp `.txt` vào Tải xuống/AR Lab rồi mở bảng chia sẻ Android |
| `Assets/Scripts/BanApp.cs` | Kênh cập nhật app: đọc `app.json` trên máy chủ, báo "Có bản …" |
| `Assets/Scripts/CapNhatApp.cs` | Nút "Cập nhật": tải APK ngay trong app (DownloadManager) rồi mở trình cài Android; lỗi thì mở trình duyệt. Quyền `REQUEST_INSTALL_PACKAGES` do `Assets/Editor/QuyenCaiApp.cs` thêm khi build |
| `Assets/Scripts/CheDoVideoGhep.cs` | Ghép AR: màn chiếu video trước mô hình 3D / sau mô hình 3D / ẩn mô hình 3D (nút trong bảng Ghép AR và nút nhanh "Video: trước/sau 3D"); mặc định đổi từ xa bằng `videoGhepAR` trong `tools/app.json` |
| `Assets/Scripts/LopVideo.cs` | Lớp video 5 góc: WebView chạy `phat5goc.html`, gọi `chonGoc` khi góc nhìn đổi |
| `Assets/UI/ManHinhVideo5Goc.cs` | Màn nhập 5 link YouTube |
| `Assets/Editor/ARLabSetup.cs` | Thiết lập Player, gán ARCore, gắn nền camera AR vào URP, chép gói thí nghiệm, giữ biến thể shader glTFast, dựng cảnh, build APK, tự kiểm tra. Có menu **AR Lab** khi mở Editor |

Thư mục sinh ra, không vào git (xem `unity/ARLab/.gitignore`): `Assets/StreamingAssets/experiments/` (bản chép các gói + `catalog.json`), `Assets/Models/<mã>/scene.glb` và `Assets/Resources/BienTheShader/` (vật liệu mẫu để bản build giữ shader của glTFast), `Assets/Resources/phat5goc.html` và `cau-hinh-video.json` (chép từ `tools/video-5-goc/`; đặt nơi để trang phát bằng `urlTrang` trong tệp gốc).

## Phụ thuộc bên ngoài và giấy phép

| Gói | Nguồn | Giấy phép |
|---|---|---|
| unity-webview | `https://github.com/gree/unity-webview` (UPM, `dist/package-nofragment`) | zlib — dùng, sửa, phát hành tự do; không được ghi sai tác giả, giữ thông báo giấy phép trong mã nguồn |
| Be Vietnam Pro | Google Fonts | SIL Open Font License 1.1 |

## Build APK từ dòng lệnh

`ARLabSetup` tự chép mọi gói trong `experiments/` vào app, không cần chép tay.

```powershell
& 'D:\Unity\6000.6.9f1\Editor\Unity.exe' -batchmode -projectPath D:\Dev\AR-Experiment\unity\ARLab `
  -buildTarget Android -executeMethod ARLabSetup.SetupAndBuild `
  -logFile D:\Dev\AR-Experiment\work\logs\build.log
```

Mã thoát 0: APK ở `work\build\ARLab.apk`. Tìm dòng `ARLAB_BUILD` trong nhật ký để xem kết quả. Lần đầu lâu (Gradle tải thư viện Android); các lần sau nhanh hơn. Không chạy khi Editor đang mở chính dự án này.

Tự kiểm tra lớp nạp gói (không build, khoảng 1 phút): thay `ARLabSetup.SetupAndBuild` bằng `ARLabSetup.KiemTra`, tìm dòng `ARLAB_KIEMTRA OK`.

Tự kiểm tra AR theo yêu cầu (Play Mode + XR Simulation, khoảng 3 phút): dùng `ARLabSetup.KiemTraAR`, tìm dòng `ARLAB_KIEMTRA_AR OK`. Lệnh kiểm tra: mở app chưa nạp XR; vào màn AR thì nạp; rời màn thì gỡ hẳn (2 lượt).

Chụp giao diện để xem tận mắt (Play Mode → PNG, khoảng 3 phút): dùng `ARLabSetup.ChupGiaoDien`. Lệnh lưu `work/logs/18-chup-*.png` (thư viện, chi tiết, thấu kính, AR trong XR Simulation, tách rời + chú thích) và tự kiểm tra chiều ảnh qua kính bằng tấm hình mẫu đặt sau kính (d = 0,1 m cùng chiều; d = 0,6 m ngược chiều); tìm dòng `ARLAB_CHUP xong 0`. **Đổi giao diện hay cách dựng cảnh thì chạy lệnh này và xem ảnh trước khi build.**

XR nạp theo yêu cầu (`Assets/Scripts/PhienAR.cs`): "Initialize XR on Startup" tắt cho cả Android (ARCore) lẫn Standalone (XR Simulation, chỉ để thử trong Editor). Đổi cài đặt ARCore thì xoá `Library/Bee/Android/Prj/IL2CPP/Gradle` rồi build lại.

## Thử trong Editor

Tự kiểm bằng dòng lệnh (`Unity.exe -batchmode -projectPath unity/ARLab -executeMethod ARLabSetup.<tên> -logFile work/logs/...`): `KiemTra` (nạp gói), `KiemTraTaiGoi` (tải gói từ máy chủ, cần `python tools/phat_hanh_goi.py` trước), `KiemTraAR`, `KiemTraGocNhin`, `KiemTraVideo5`, `ChupGiaoDien` (ảnh vào `work/logs/`). Test EditMode: `unity test unity/ARLab --mode EditMode`.

Mở dự án, chạy menu **AR Lab → 1. Thiết lập dự án và dựng cảnh** (để chép gói vào `StreamingAssets`), mở `Assets/Scenes/ARLab.unity`, bấm Play. Đặt cửa sổ Game theo khổ dọc (ví dụ 390 × 844). Kéo chuột để xoay, lăn chuột để phóng to; phím Esc thay nút Back.

## Khoá ký

Android chỉ cho cài đè khi bản mới ký **cùng khoá** với bản đang cài. Build đọc khoá phát hành như sau:

- Khoá: `D:\Khoa-ky\AR-Lab\arlab-release.jks` (PKCS12, alias `arlab`, RSA 4096, hạn 10 000 ngày, tạo 29/11/2026). Không đặt trong repo hay OneDrive. Vân tay SHA-256 chứng chỉ: `c81c635ea1ce761640c91a017b362044698798bd2dcbcf91702db47df76e49d2`.
- `config.local.json` (ở gốc repo, không vào git) có dòng `"keystore": "D:/Khoa-ky/AR-Lab/arlab-release.jks"`.
- Mật khẩu (kho và khoá dùng chung một mật khẩu vì là PKCS12) đặt trong biến môi trường `ARLAB_KS_PASS`, `ARLAB_KEY_PASS` của tài khoản Windows, không ghi vào tệp nào. Đặt một lần trên mỗi máy build (lệnh hỏi mật khẩu, không hiện khi gõ):

```powershell
powershell -ExecutionPolicy Bypass -File tools\dat_mat_khau_ky.ps1
```

Tạo khoá mới (chỉ khi chưa từng có khoá; mất khoá cũ thì các máy đã cài phải gỡ app): `tools	ao_khoa_ky.ps1`.

**Khôi phục khi mất máy PC:** cần (1) bản sao `arlab-release.jks` thầy tự cất ở nơi thứ 2 (USB, trình quản lí mật khẩu); (2) mật khẩu trong trình quản lí mật khẩu; (3) Unity 6000.6.9f1 + Android Build Support; (4) clone repo này, chạy `python tools/kiem_tra_may.py`, thêm `keystore` vào `config.local.json`, chạy `tools\dat_mat_khau_ky.ps1`. Kiểm: `apksigner verify --print-certs` ra đúng vân tay trên.

## Phát hành bản app

Tăng `bundleVersion` / `bundleVersionCode` trong `Assets/Editor/ARLabSetup.cs`, rồi:

```powershell
powershell -ExecutionPolicy Bypass -File tools\phat_hanh_app.ps1 -GhiChu "điều mới trong bản này"
```

Script build, từ chối nếu ký khoá debug hoặc sai phiên bản, tạo GitHub Release `app-v<phiên bản>` có `ARLab.apk`, sửa `tools/app.json`. Commit + push để workflow đưa `app.json` lên máy chủ: app đang cài hiện dải "Có bản mới". Trang cài cho học sinh: `https://arlab-thi-nghiem.web.app/app/` (mã QR tới bản mới nhất). `-KhongPhatHanh` chỉ build và kiểm.

Thiếu một trong hai thì build vẫn chạy nhưng ký bằng **khoá debug của máy đang build**, log in khung `ARLAB_KY ... CANH BAO` và dòng `ARLAB_BUILD` ghi `ky KHOA DEBUG`. APK như vậy chỉ để thử: không cài đè được lên bản ký bằng khoá phát hành. Sau khi build, `ARLabSetup` xoá đường dẫn và mật khẩu khỏi PlayerSettings để không lọt vào `ProjectSettings.asset`.

## Cài lên điện thoại

1. Điện thoại Android có hỗ trợ ARCore; bật *Tuỳ chọn nhà phát triển* → *Gỡ lỗi USB*; cài *Google Play Services for AR*.
2. Cắm cáp, chấp nhận "Cho phép gỡ lỗi USB".
3. `D:\Unity\6000.6.9f1\Editor\Data\PlaybackEngines\AndroidPlayer\SDK\platform-tools\adb.exe install -r work\build\ARLab.apk`

Không có cáp: chép `ARLab.apk` sang điện thoại (Zalo, Drive…) rồi mở để cài, cho phép "cài ứng dụng không rõ nguồn".

## Giới hạn của bản 0.4.0

- Gói mới tải từ Firebase, không cài lại app (GĐ 5). APK vẫn đóng sẵn các gói lúc build để lần đầu mở không cần mạng. Gói tải về dùng vật liệu glTFast có tổ hợp shader khác các gói đóng sẵn thì có thể hiện sai màu (biến thể shader chỉ giữ theo gói lúc build).
- Kính khúc xạ dùng một khoảng cách nền cho cả mặt kính: đo bằng raycast tới mặt phẳng AR phía sau kính, không có thì giả định 1,5 m. Không làm nhoè, không tán sắc, chưa có lớp phủ tia sáng.
- Video 5 góc cần WebView của Android: trong Editor chỉ có khung giữ chỗ và log `ARLAB_VIDEO5 chonGoc(...)`. Chưa có nơi đặt trang https: app nạp trang bằng `LoadHTML` với `baseUrl` `https://arlab.invalid/`, YouTube có thể báo lỗi 153.
- Kích thước mô hình là ước lượng (đường kính đáy đế 12 cm), chưa đo.
- Thư mục sinh ra của Unity (`Library`, `Temp`, `Logs`, `UserSettings`…) và `*.csproj`, `*.slnx` không vào git.
