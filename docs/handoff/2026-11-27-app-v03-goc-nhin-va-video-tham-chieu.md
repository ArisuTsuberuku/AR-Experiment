# Phiếu: App v0.3 — sửa góc nhìn khi đi quanh vật, thêm lớp video tham chiếu 5 góc

- Ngày: 2026-11-27
- Từ: Claude Opus 5.5 (Cowork) → Tới: Claude Code (HOANGLINH-PC)
- Trạng thái: moi
- Báo cáo nền: `docs/reports/2026-11-27-phan-hoi-thay-goc-nhin-va-5-video.md`
- Cập nhật 29/11: mục B6 được thay bằng phiếu `docs/handoff/2026-11-29-app-v03b-5-o-link-youtube.md` (5 ô nhập link trong app). Làm phần A trước (prompt P1), phần B cùng phiếu v0.3b (prompt P2) — xem `docs/reports/2026-11-29-phuong-huong-video-5-goc-va-quy-trinh.md` mục 2.4 và 5.

## 1. Việc cần làm

(A) Sửa 4 nguyên nhân khiến người xem thấy góc nhìn không đổi khi đi ra sau mô hình trong màn AR, thêm chỉ báo "đang nhìn từ phía nào". (B) Thêm lớp video tham chiếu: 5 video YouTube đồng bộ, app chọn video theo vị trí điện thoại so với mô hình, đổi góc không phát lại từ đầu.

## 2. Đầu vào

- Mã hiện tại: `unity/ARLab/Assets/UI/ManHinhAR.cs`, `Scripts/PhienAR.cs`, `Editor/ARLabSetup.cs`, `UI/ARLab.uxml`, `UI/AppARLab.cs`.
- Trang phát đã kiểm: `tools/video-5-goc/phat5goc.html` (chép từ gói thử kèm phiếu). API cho app: `window.chonGoc(key)` với key ∈ `truoc | trai | phai | sau | tren`; `window.batDau()`, `window.tamDung()`, `window.baoCao()` (JSON: góc đang xem, thời điểm 5 video, lệch lớn nhất 10 s). Tham số `?nhung=1` ẩn mọi nút, chỉ còn video; `?v=id1,id2,id3,id4,id5` nạp 5 video YouTube; `&tuchay=1` tự phát.
- 5 video thử: `AR-Lab_test-dong-bo_{1-truoc,2-trai,3-phai,4-sau,5-tren}.mp4` (30 s, 854 × 480). Link YouTube: chờ thầy tải lên, ghi vào mục 6.
- Nơi đặt trang (https): chờ thầy quyết Firebase Hosting hay GitHub Pages. **Không nhúng trang vào APK** — YouTube trong WebView mở từ tệp nội bộ báo lỗi 153.

## 3. Đầu ra mong muốn

### A. Góc nhìn (`ManHinhAR.cs`)

1. `Dat()`: chỉ lần đặt đầu tiên mới quay mặt trước về người xem; dời chỗ thì giữ nguyên hướng hiện tại của neo trong không gian.
2. Bỏ "chạm ngắn để dời chỗ"; thêm nút **Dời chỗ** trên thanh công cụ (bấm → vòng ngắm hiện lại → "Đặt ở đây"). Xoay 1 ngón **tắt mặc định**, nút **Xoay tay** để bật. Kéo dọc que thấu kính giữ nguyên.
3. **Vòng phương hướng** trên mặt bàn quanh mô hình: bán kính = 0,6 × bề ngang hộp bao (tối thiểu 8 cm), 4 cung màu trùng màu tấm lót trong video thử (Trước đỏ #d64541, Trái xanh dương #2f6fd6, Sau vàng #e0a400, Phải xanh lá #2e9e5b), nhãn chữ nằm phẳng. Ẩn được bằng nút Chú thích.
4. Chip **"Đang nhìn: Sau · 182°"**. Công thức (giống `gocTuViTri` trong `phat5goc.html`):
   ```csharp
   Vector3 v = neo.transform.InverseTransformPoint(Camera.main.transform.position);   // neo không co giãn
   float az = Mathf.Atan2(v.x, v.z) * Mathf.Rad2Deg;           // 0 = trước, +90 = trái (x > 0 là tay trái người xem — PHẢI KIỂM)
   float el = Mathf.Atan2(v.y - caoTam, new Vector2(v.x, v.z).magnitude) * Mathf.Rad2Deg;
   // el > 55° (đang ở Trên thì > 45°) → "tren"; ngược lại chọn cung gần nhất 0/90/180/270,
   // giữ cung cũ khi còn trong ±55° của nó (vùng đệm 10°).
   ```
   `caoTam` = nửa chiều cao mô hình × tỉ lệ.
5. Sau khi đặt, theo dõi `ARSession.notTrackingReason` / trạng thái định vị của camera: mất định vị → chip đỏ "Mất định vị — đi chậm lại, hướng máy vào chỗ có hoa văn".
6. Màn Xem 3D: dòng phụ dưới chip "Xem 3D · camera tắt": "Kéo để xoay. Muốn đi quanh vật: bấm Đặt vào không gian".

### B. Lớp video tham chiếu

1. WebView chồng lên màn AR. Đề xuất plugin mã nguồn mở `gree/unity-webview` (Android, nền trong suốt, gọi JS được); nếu chọn plugin khác thì ghi lý do. Thêm plugin là thêm phụ thuộc: ghi giấy phép vào `unity/README.md`.
2. Bật `mediaPlaybackRequiresUserGesture = false`, JavaScript, và cho phép tự phát khi tắt tiếng (video không có tiếng).
3. Hai cỡ: **khung nhỏ** góc trên phải (≈ 40 % bề ngang, tỉ lệ 16:9) và **toàn màn hình** (chạm khung nhỏ để phóng; nút × để thu lại). Nút **Video** trên thanh công cụ bật/tắt lớp này. Mặc định tắt cho gói không có video.
4. Mỗi khi góc ở mục A4 đổi → gọi `chonGoc('<key>')`. Không gọi lặp lại khi góc không đổi.
5. Khi app vào nền / rời màn AR / tự tắt sau 2 phút → `tamDung()` và ẩn WebView. Bật lại → phát tiếp (trang tự khớp lại 5 video).
6. ~~Danh sách 5 link: tạm đặt trong `BangVideoThamChieu.cs`~~ → **thay bằng phiếu v0.3b** (màn nhập 5 link, lưu trong máy). Khi thầy duyệt trường `referenceVideos` (báo cáo mục 3.4) thì đọc thêm từ `experiment.json`. **Không tự sửa schema.**
7. Chưa có Lớp 1 (mô hình chuyển động) nên video đang xem là đồng hồ chuẩn. Để chỗ sẵn hàm `GuiDongHo(float t)` cho GĐ 4 (app làm chuẩn, trang bám theo) — không cần làm bây giờ.

## 4. Tiêu chí đạt

- [x] XR Simulation: đặt mô hình, đưa camera mô phỏng lần lượt ra trước / trái / sau / phải / trên → chip báo đúng 5 góc; hướng thế giới của neo không đổi; một cú chạm ngắn không làm mô hình xoay hay dời. Ghi log `ARLAB_GOCNHIN OK`.
- [x] Kiểm dấu trái/phải: trong XR Simulation đứng trước mô hình, dịch camera sang **tay trái của camera** → chip phải báo "Trái". Nếu sai dấu, sửa công thức và ghi vào mục 6.
- [x] Build sạch, `aapt` xác nhận vẫn: ARCore `required`, không có `com.google.ar.core.depth`, minSdk 26; ghi dung lượng APK.
- [ ] Trên Sony SOG06 (thầy thử): đi một vòng 360° quanh đèn sợi đốt, chip đổi Trước → Trái → Sau → Phải; mô hình đứng yên.
- [ ] Trên Sony SOG06: 5 video phát; đi vòng thì video đổi theo góc; đồng hồ trên hình (`t = …`) không nhảy về 0 khi đổi; `baoCao().lechLonNhat10s` dưới 150 ms. Ghi số đo vào mục 6.
- [ ] Nếu máy không chạy nổi 5 trình phát YouTube: ghi hiện tượng, đề xuất dự phòng (2 trình phát, hoặc 5 MP4 trên Firebase + VideoPlayer) và hỏi thầy, không tự chuyển.

## 5. Ràng buộc

- Ghi trong `unity/`, `tools/video-5-goc/`; thêm mục vào `TIEN_TRINH.md`. Không sửa `docs/05-DINH-DANG-GOI-THI-NGHIEM.md` và `experiments/*/experiment.json` (đổi schema là điểm ⏸).
- Không tạo dự án Firebase, không bật GitHub Pages khi thầy chưa quyết.
- Không đưa token YouTube hay khoá API nào vào repo (IFrame API không cần khoá).
- Video thử chỉ có dụng cụ, không có người; giữ nguyên quy tắc repo công khai khi thay bằng video thật.

## 6. Kết quả (agent nhận ghi)

- 5 link YouTube (thầy điền): Trước … · Trái … · Phải … · Sau … · Trên …
- Phần B (video): làm cùng phiếu v0.3b ngày 29/11, kết quả ghi ở mục 6 phiếu `2026-11-29-app-v03b-5-o-link-youtube.md`.
- Đã làm (phần A, Claude Code 29/11):
  - A1: `Dat()` chỉ quay mặt trước về người xem ở lần đặt đầu; dời chỗ dùng lại hướng neo cũ.
  - A2: bỏ chạm-ngắn-để-dời (chạm ngắn không làm gì). Nút **Dời chỗ** hiện lại vòng ngắm, bấm "Đặt ở đây" để đặt. Nút **Xoay tay** mặc định tắt. Kéo dọc que thấu kính giữ nguyên. Thanh công cụ thành 2 hàng (7 nút).
  - A3: vòng phương hướng gồm 4 cung 72° (Trước đỏ, Trái xanh dương, Sau vàng, Phải xanh lá) và chữ nằm phẳng, đầu chữ hướng vào tâm. Bán kính = max(0,6 × bề ngang × tỉ lệ, 8 cm); bề ngang đo không tính tấm nhận bóng. Vòng xoay theo mô hình khi Xoay tay nhưng không co giãn. Nút **Chú thích** bật/tắt cả nhãn và vòng; đặt xong thì bật sẵn (thầy duyệt 29/11).
  - A4: lớp thuần `GocNhin.cs`, công thức như mục A4 nhưng tính trong hệ của mô hình (`XoayTiLe`, bỏ co giãn) thay vì hệ neo; khi Xoay tay tắt thì hai hệ trùng nhau (thầy duyệt 29/11). Chip thứ hai "Đang nhìn: Sau · 180°" nằm dưới chip tỉ lệ; ở góc Trên vẫn ghi độ phương ngang.
  - **Kết luận dấu trái/phải: công thức đúng, không phải sửa.** Đứng trước mô hình, dịch camera sang tay trái của camera thì chip báo "Trái · 61°" (x > 0 là tay trái người xem).
  - A5: sau khi đặt, nếu `ARSession.state` khác `SessionTracking` hoặc `notTrackingReason` khác `None` thì chip trên cùng chuyển đỏ: "Mất định vị — đi chậm lại, hướng máy vào chỗ có hoa văn".
  - A6: màn Xem 3D có dòng phụ "Kéo để xoay. Muốn đi quanh vật: bấm Đặt vào không gian".
- File sinh ra: `unity/ARLab/Assets/Scripts/GocNhin.cs`, `Assets/Editor/Tests/GocNhinTests.cs`, `Assets/Shaders/ChuPhang.shader` (màu phẳng có che khuất cho vòng và chữ, vì "GUI/Text Shader" của TextMesh luôn vẽ đè lên mô hình). Sửa `ManHinhAR.cs`, `ARLab.uxml`, `ARLab.uss`, `ARLabSetup.cs` (thêm `KiemTraGocNhin`). APK `work/build/ARLab.apk`.
- Kiểm tra đã chạy và kết quả:
  - `unity test --mode EditMode --filter GocNhinTests`: 8/8 đạt (5 góc chuẩn, tay trái = Trái, ranh giới ±45°, vùng đệm 10° kể cả qua mốc 0/360°, vào Trên ở 55° và ra ở 45°). Kết quả ở `work/logs/19-test-gocnhin.xml`.
  - `ARLabSetup.KiemTraGocNhin` (XR Simulation, đèn sợi đốt): **`ARLAB_GOCNHIN OK`** (`work/logs/19-gocnhin.log`).
    - Camera ra Trước/Trái/Sau/Phải/Trên thì chip báo đúng 0°/90°/180°/270°/Trên; hướng và vị trí neo không đổi.
    - Từ phía sau, chạm ngắn rồi kéo 1 ngón 150 điểm: mô hình đứng yên. Bật Xoay tay rồi kéo cùng mức: mô hình xoay 60° (chứng tỏ sự kiện chạm có tới vùng chạm).
    - Dời chỗ khi đứng ở phía Trái: hướng neo mới lệch 0,00°.
    - Ảnh: `work/logs/19-gocnhin-{truoc,trai,sau,phai,tren,doi-cho}.png`.
  - `ChupGiaoDien` đạt (khúc xạ vẫn đúng chiều ảnh; có ảnh màn Xem 3D với dòng phụ và ảnh AR thấu kính có vòng). `KiemTraAR` đạt.
  - Build: `ARLAB_BUILD Succeeded`, 0 lỗi, 1 phút 39 giây, **APK 35,6 MB**. `aapt`: minSdk 26, targetSdk 36, ARCore `required`, không có `com.google.ar.core.depth`, không có tệp XR Simulation. versionName vẫn 0.2.0.
- Chưa làm được / cần hỏi:
  - XR Simulation không có sẵn mặt phẳng nên phép thử chạm ngắn không chứng minh được lỗi cũ (bản cũ cũng chỉ dời khi chạm trúng mặt phẳng). Chỗ bảo đảm là nhánh chạm-để-dời đã bị xoá khỏi mã.
  - Báo mất định vị không giả lập được trong Simulation: cần thầy thử trên Sony SOG06.
  - Khi dời chỗ, Editor ghi một `AssertionException` từ AR Foundation 6.6.2: `ARTrackableManager.CreateTrackableFromExisting` đăng ký neo trước khi gán mã định danh, nên neo thứ hai báo trùng. Lỗi nằm trong gói, có từ v0.2 (chạm-để-dời cũ đi cùng đường); bản phát hành bỏ assert; neo mới vẫn đặt đúng. Nếu trên máy thật thấy mô hình biến mất sau khi dời thì chuyển sang `ARAnchorManager.TryAddAnchorAsync`.
  - Thầy thử trên SOG06 theo tiêu chí mục 4 (đi một vòng 360°: chip Trước → Trái → Sau → Phải, mô hình đứng yên).
