# Phiếu: App v0.3b — màn nhập 5 link YouTube, chọn video theo góc nhìn

- Ngày: 2026-11-29
- Từ: Claude Opus 5.5 (Cowork) → Tới: Claude Code (HOANGLINH-PC)
- Trạng thái: moi
- Báo cáo nền: `docs/reports/2026-11-29-phuong-huong-video-5-goc-va-quy-trinh.md` (mục 2), `docs/reports/2026-11-27-phan-hoi-thay-goc-nhin-va-5-video.md`
- Quan hệ: **bổ sung phiếu** `docs/handoff/2026-11-27-app-v03-goc-nhin-va-video-tham-chieu.md`. Phiếu này **thay mục B6** của v0.3 (link viết cứng trong `BangVideoThamChieu.cs`); các mục B1–B5, B7 của v0.3 vẫn áp dụng. Làm sau phần A của v0.3.

## 1. Việc cần làm

Yêu cầu của thầy hướng dẫn (29/11): "Cứ tạm làm app ứng với cái video trước, tạo 5 ô điền link YouTube; điền xong thì chương trình hiển thị video khi xoay điện thoại."

Làm màn nhập 5 link YouTube (Trước, Trái, Phải, Sau, Trên) cho từng thí nghiệm, lưu trong máy; ở màn AR và màn Xem 3D, video đổi theo góc nhìn tính bởi `GocNhin` (phần A của v0.3), đổi góc không phát lại từ đầu.

## 2. Đầu vào

- `GocNhin.cs` (từ phiên A): trả `key ∈ truoc | trai | phai | sau | tren` + góc độ.
- Mã UI: `unity/ARLab/Assets/UI/ARLab.uxml`, `AppARLab.cs`, `ManHinhAR.cs`, màn chi tiết thí nghiệm.
- Trang phát `tools/video-5-goc/phat5goc.html` (API ở phiếu v0.3 mục 2). Nếu chưa có trong repo: viết lại theo báo cáo 27/11 mục 2.1.
- 5 link YouTube thử: thầy Linh điền khi thử (ghi vào mục 6).
- URL nơi đặt trang: chưa có (⏸).

## 3. Đầu ra mong muốn

### 3.1 Màn "Video 5 góc"

1. Mở từ: nút **Video 5 góc** ở màn chi tiết thí nghiệm; **giữ** nút Video trên thanh công cụ AR.
2. 5 hàng, mỗi hàng: chấm màu (Trước đỏ #d64541, Trái xanh dương #2f6fd6, Phải xanh lá #2e9e5b, Sau vàng #e0a400, Trên xám #6b7280) · nhãn · ô nhập · nút **Dán** (từ bộ nhớ tạm) · trạng thái (✓ + mã 11 kí tự / ✗ "Link không đúng" / trống).
3. Nút cuối màn: **Lưu**, **Xoá hết**, **Chép cấu hình**, **Dán cấu hình**.
   - Chuỗi cấu hình: `ARLAB-V5|<idGoi>|<truoc>,<trai>,<phai>,<sau>,<tren>` (ô trống để rỗng). Dán chuỗi của gói khác thì hỏi lại trước khi ghi đè.
4. Ô nhập trên điện thoại: bàn phím không che ô đang gõ (cuộn lên).

### 3.2 Tách mã YouTube

Hàm thuần `LinkYouTube.TachMa(string) → string|null` (lớp tĩnh riêng, có test EditMode). Nhận:

| Dạng | Ví dụ |
|---|---|
| Mã trơn | `dQw4w9WgXcQ` |
| watch | `https://www.youtube.com/watch?v=ID&t=12s`, `m.youtube.com/watch?feature=share&v=ID` |
| rút gọn | `https://youtu.be/ID?si=abc` |
| shorts / embed / live | `youtube.com/shorts/ID`, `/embed/ID`, `/live/ID` |
| có khoảng trắng, xuống dòng | `  https://youtu.be/ID \n` |

Mã hợp lệ: đúng 11 kí tự `[A-Za-z0-9_-]`. Từ chối link không phải YouTube, danh sách phát không có `v=`. Tối thiểu 12 ca kiểm.

### 3.3 Lưu trữ

- `PlayerPrefs`, khoá `arlab.video5.<idGoi>`, giá trị JSON `{ "truoc": "...", "trai": "...", "phai": "...", "sau": "...", "tren": "...", "capNhat": "<ISO>" }`.
- Lớp `KhoVideo5Goc` (đọc/ghi/xoá) thay cho `BangVideoThamChieu.cs` của v0.3. Giữ một chỗ để sau này đọc từ `experiment.json` (trường `referenceVideos`, chưa duyệt ⏸): nếu gói có trường này và máy chưa có link riêng thì dùng của gói. **Không sửa schema.**

### 3.4 Lớp video

- Như phiếu v0.3 mục B1–B5: WebView chồng màn hình (`gree/unity-webview`), khung nhỏ góc trên phải ≈ 40 % bề ngang, chạm để phóng to, × để thu; nút **Video** bật/tắt; tạm dừng khi vào nền / rời màn.
- Nạp trang: `<URL_TRANG>?v=<5 mã, ô trống để rỗng>&nhung=1&tuchay=1`.
- `URL_TRANG` đọc từ `Assets/Resources/cau-hinh-video.json` (`{ "urlTrang": "" }`). Khi rỗng: thử nạp nội dung `phat5goc.html` bằng `LoadHTML(html, baseUrl)` với `baseUrl` https (ví dụ `https://arlab.invalid/`); ghi kết quả có/không lỗi 153 vào mục 6. Không tự tạo Firebase, không bật GitHub Pages.
- Trang phải chấp nhận ô trống trong `?v=` (sửa `phat5goc.html` nếu cần, giữ nguyên API cũ).

### 3.5 Chọn video theo góc

1. Màn AR: `GocNhin` từ vị trí camera AR so với neo.
2. Màn Xem 3D: `GocNhin` từ vị trí camera ảo so với mô hình (kéo xoay là đổi video).
3. Trong khung video có hàng 5 nút nhỏ + công tắc **Tự động**. Bấm một nút → tắt Tự động, chiếu góc đó; bật lại Tự động → theo góc nhìn.
4. Chỉ gọi `chonGoc(key)` khi key đổi.
5. Góc không có link: chọn góc có link gần nhất (Trên → Trước; Trái/Phải → Trước rồi Sau; Sau → Trái rồi Phải; Trước → Trái rồi Phải); chip ghi "Sau — chưa có video, đang chiếu Trái".
6. Cả 5 ô trống: nút Video mờ, chạm thì mở màn nhập link.

## 4. Tiêu chí đạt

- [x] Test EditMode `LinkYouTube.TachMa` ≥ 12 ca, tất cả đạt; test chọn góc thay thế (3.5.5) đạt.
- [x] `ARLabSetup.ChupGiaoDien` chụp được màn Video 5 góc (có ô ✓, ô ✗, ô trống) và màn AR có khung video; ảnh lưu `work/logs/`.
- [x] Trong Editor / XR Simulation: lưu 5 mã → thoát Play Mode → vào lại vẫn còn; chép cấu hình rồi dán sang gói khác hoạt động.
- [x] XR Simulation: đưa camera qua 5 góc → log ghi đúng chuỗi lệnh `chonGoc` (mỗi lần đổi một lệnh), in `ARLAB_VIDEO5 OK`.
- [x] Build sạch; `aapt` vẫn: ARCore `required`, không có `com.google.ar.core.depth`, minSdk 26; ghi dung lượng APK; ghi giấy phép `gree/unity-webview` vào `unity/README.md`.
- [ ] Trên Sony SOG06 (thầy thử): dán 5 link → Lưu → Đặt vào không gian → đi vòng → video đổi theo góc, đồng hồ trên hình không nhảy về 0; Xem 3D kéo xoay cũng đổi video. Ghi `baoCao().lechLonNhat10s` và hiện tượng vào mục 6.
- [ ] Nếu không có `URL_TRANG` và cách `LoadHTML` gặp lỗi 153: ghi rõ, app vẫn không sập (hiện thông báo "Cần đặt trang phát trên https") và hỏi thầy.

## 5. Ràng buộc

- Ghi trong `unity/`, `tools/video-5-goc/`; thêm mục vào `TIEN_TRINH.md`. Không sửa `docs/05-DINH-DANG-GOI-THI-NGHIEM.md`, `experiments/*/experiment.json`.
- Không đưa link YouTube cá nhân hay khoá nào vào repo (link chỉ nằm trong máy người dùng; video thử thì được ghi vào mục 6 nếu thầy đồng ý).
- Không tạo dự án Firebase, không bật GitHub Pages, không mua plugin (⏸).
- Giữ chữ giao diện tiếng Việt có dấu, cùng phông và theme hiện có.

## 6. Kết quả (agent nhận ghi)

- 5 link YouTube dùng để thử: chưa có (thầy tải 5 video thử lên YouTube rồi điền).
  - Video thử dựng lại bằng ffmpeg (29/11) vì gói thử ngày 27/11 không có trên máy: `work/video-5-goc-thu/AR-Lab_test-dong-bo_{1-truoc,2-trai,3-phai,4-sau,5-tren}.mp4`, mỗi tệp 30 s, 854 × 480, 30 khung/s, ~0,5 MB.
  - Nội dung: viền màu theo góc, chữ TRƯỚC / TRÁI / PHẢI / SAU / TRÊN, đồng hồ `t = 12.50 s`, số khung, chớp đỏ ở giây 0/10/20. Chỉ là hình máy tính dựng, không có người.
- URL trang / cách nạp đã dùng: `urlTrang` rỗng (`tools/video-5-goc/cau-hinh-video.json`), nên app nạp nội dung trang bằng `LoadHTML(html, "https://arlab.invalid/")`, tham số truyền qua `window.THAM_SO`. **Có lỗi 153 hay không: chưa biết**, chờ thử với link thật trên SOG06.
- Đã làm (Claude Code 29/11, thầy duyệt 4 điểm ⏸: tải plugin, gặp lỗi 153 thì dừng và báo, dựng video thử, nâng phiên bản):
  - `tools/video-5-goc/phat5goc.html` viết lại theo báo cáo 27/11 mục 2.1:
    - API `chonGoc / batDau / tamDung / baoCao` như cũ; nhận ô trống trong `?v=`. Thêm `?tep=` để thử bằng tệp MP4.
    - Báo về app: `san-sang`, `cham`, `loi:<mã>`.
    - Video bị trình duyệt / WebView tự dừng thì tự phát lại. Độ trễ tua chỉ học khi video đang chạy và đã tua xong (giới hạn 0–400 ms).
  - Plugin `gree/unity-webview` (giấy phép zlib), bản `package-nofragment`, ghim commit `950cfba`; ghi giấy phép vào `unity/README.md`.
  - `LinkYouTube.TachMa`, `KhoVideo5Goc` (PlayerPrefs `arlab.video5.<idGoi>`, chuỗi `ARLAB-V5`, chọn góc thay thế; để sẵn chỗ đọc `referenceVideos`, chưa sửa schema).
  - Màn "Video 5 góc": 5 hàng có chấm màu, ô nhập, nút Dán và trạng thái ✓/✗; các nút Lưu, Xoá hết, Chép cấu hình, Dán cấu hình. Dán chuỗi của gói khác thì hỏi trước. Ô đang gõ cuộn lên khi bàn phím hiện (chưa thử trên máy).
  - Lớp video: khung nhỏ góc trên phải (46 % bề ngang, 16:9), chạm thì phóng toàn màn hình, ✕ để thu nhỏ hoặc tắt. Có 5 nút chọn tay và công tắc Tự động.
    - Màn AR có nút **Video** (chạm để bật/tắt, giữ ≥ 0,6 s để nhập link; mờ khi chưa có link). Màn chi tiết có nút **Video 5 góc**.
    - Màn Xem 3D chọn góc từ camera ảo, kéo xoay là đổi video. Tạm dừng khi app vào nền, AR tự tắt hoặc mở màn nhập link.
  - Nâng phiên bản app lên 0.3.0 (mã 3).
- File sinh ra:
  - `tools/video-5-goc/phat5goc.html`, `tools/video-5-goc/cau-hinh-video.json`.
  - `unity/ARLab/Assets/Scripts/{LinkYouTube,KhoVideo5Goc,LopVideo}.cs`, `Assets/UI/ManHinhVideo5Goc.cs`, `Assets/Editor/Tests/Video5GocTests.cs`.
  - Sửa: `AppARLab.cs`, `ManHinhAR.cs`, `ARLab.uxml`, `ARLab.uss`, `ARLabSetup.cs` (thêm `KiemTraVideo5`), `Packages/manifest.json`, `unity/README.md`.
- Kiểm tra đã chạy và kết quả:
  - Test EditMode: **34/34 đạt**, gồm 24 ca `TachMa` (12 link nhận, 12 link từ chối), chép/dán cấu hình, góc thay thế, và 8 test `GocNhin` cũ (`work/logs/20-test.xml`).
  - `KiemTraVideo5` (XR Simulation): **`ARLAB_VIDEO5 OK`** (`work/logs/20-video5.log`).
    - Chạy lần 2 thấy link ghi ở lần 1 "CON DU 5", tức link còn sau khi thoát Play Mode.
    - Xem 3D xoay camera ảo 0/90/180/270° cho 4 góc khác nhau.
    - AR đi qua Trước → Trái → Sau → Phải → Trên: lệnh `[trai, sau, phai, tren]`, đúng như mong đợi, mỗi lần đổi một lệnh, không lặp.
    - Thiếu link Sau thì chiếu Trái, thiếu link Trên thì chiếu Trước, chip ghi "Sau — chưa có video, đang chiếu Trái".
    - Bấm "Phải" thì giữ Phải khi đi vòng; bật lại Tự động thì theo góc nhìn.
    - Chép cấu hình đèn sợi đốt rồi dán sang thấu kính: có hỏi ghi đè, lưu đủ 5 mã.
  - Trang phát, kiểm bằng Edge không giao diện với 5 tệp MP4 thử:
    - 37 lần đổi góc ngẫu nhiên: lệch lúc đổi lớn nhất 21 ms.
    - Đổi sang video đang lệch +3 s / −2,5 s / +5 s: chờ 95–138 ms, lệch khi chuyển 41–67 ms.
    - Kéo lùi một video ẩn 2 s: sau 1,5 s còn 69 ms.
  - `ChupGiaoDien` đạt: `work/logs/20-chup-video5.png` (ô ✓, ô ✗, 3 ô trống), `18-chup-thau-kinh.png` (Xem 3D có khung video), `18-chup-ar-thau-kinh.png` (AR có khung video, nút Video). `KiemTraAR` và `KiemTraGocNhin` vẫn đạt.
  - Build: `ARLAB_BUILD Succeeded`, 0 lỗi, **APK 35,7 MB**, v0.3.0 (mã 3).
    - `aapt`: minSdk 26, ARCore `required`, không có `com.google.ar.core.depth`, không có tệp XR Simulation, `hardwareAccelerated` = true (plugin tự đặt), lớp `CWebViewPlugin` có trong dex.
    - Đã cài lên SOG06 qua USB, app mở bình thường.
- Số đo trên Sony SOG06 (`lechLonNhat10s`, giật, nóng máy): chưa đo, chờ có 5 link YouTube.
- Chưa làm được / cần hỏi:
  - Chưa phát được YouTube thật vì chưa có link. Thầy tải 5 video ở `work/video-5-goc-thu/` lên YouTube (Không công khai, cho phép nhúng), rồi dán link vào màn Video 5 góc.
  - Nếu khung video báo lỗi 153: theo quyết định 29/11, em dừng và báo thầy chọn nơi đặt trang (GitHub Pages hoặc Firebase Hosting ⏸). Khi có URL thì chỉ cần điền `urlTrang` trong `tools/video-5-goc/cau-hinh-video.json` rồi build lại.
  - Trong WebView, chạm vào video là phóng to (trang báo `cham`). Ở chế độ toàn màn hình, nút ✕ nằm dưới khung WebView nên vẫn bấm được.
  - Thời gian tự tắt 2 phút không tính các lần chạm vào khung video (khung nằm ngoài vùng chạm của màn AR).
