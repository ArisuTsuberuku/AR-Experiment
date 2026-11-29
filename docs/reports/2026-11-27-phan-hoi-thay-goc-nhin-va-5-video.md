# Báo cáo: phản hồi của thầy về góc nhìn và 5 video đồng bộ

Ngày: 27/11/2026 · Người viết: Claude Opus 5.5 (vai Cowork) · Trạng thái: chờ thầy duyệt phương án và chờ thử trên điện thoại

> Cập nhật 29/11: phương hướng app tạm (5 ô link YouTube), hướng dài hạn và quy trình Cowork ↔ Claude Code ở `docs/reports/2026-11-29-phuong-huong-video-5-goc-va-quy-trinh.md`.

## 0. Tóm tắt

| Nhận xét của thầy | Kết quả kiểm tra | Việc tiếp |
|---|---|---|
| 1. Đưa điện thoại ra phía sau vật mà cảnh không chuyển sang nhìn từ phía sau | Ở **màn AR** mô hình đã neo vào mặt bàn, về nguyên tắc đi ra sau là thấy mặt sau. Tìm được **4 nguyên nhân** làm người xem thấy như "không đổi góc" (mục 1). Ở **màn Xem 3D** camera tắt, góc nhìn chỉ đổi bằng ngón tay, đi lại không có tác dụng — đúng như thiết kế v0.2 nhưng dễ gây hiểu nhầm. | Claude Code sửa theo phiếu `docs/handoff/2026-11-27-app-v03-goc-nhin-va-video-tham-chieu.md` |
| 2. Chiếu 5 video đồng bộ (trước, trái, phải, sau, trên), điện thoại tới góc nào hiện video góc đó, đổi góc không phát lại từ đầu | Làm được. Đã có **5 video thử 30 s** cùng một diễn biến và **trang phát đồng bộ** đã kiểm: đổi góc lệch ≤ 74 ms (khoảng 2 khung hình) kể cả khi giả lập máy chậm gấp 4. Chưa thử với YouTube trên điện thoại (chưa có link). | Thầy tải 5 video lên YouTube; thử trang trên điện thoại; Claude Code ghép vào app |

Phương án tổng thể **không đổi hướng**: đường chính vẫn là *đo – dựng lại* (video → thông số vật lí → mô hình 3D chuyển động, xem liền mạch mọi góc). Yêu cầu 5 video của thầy được ghép vào làm **lớp video tham chiếu** chạy cùng một trục thời gian (mục 3).

Lưu ý: bản mã được kiểm tra là bản trên GitHub (commit cuối 16/11/2026). Máy HOANGLINH-PC hôm nay không truy cập được (phiên chạy qua máy MSI, máy này không có repo và Unity). Nếu sau 16/11 có sửa mã mà chưa đẩy lên GitHub thì cần đối chiếu lại mục 1.

## 1. Nhận xét 1 — góc nhìn không đổi khi đi ra sau vật

### 1.1 Cách app v0.2 đang hoạt động

| Màn | Camera điện thoại | Góc nhìn đổi bằng | Đi quanh vật |
|---|---|---|---|
| Xem 3D (mở thí nghiệm là vào đây) | Tắt (tiết kiệm pin) | Kéo 1 ngón, chụm 2 ngón | **Không có tác dụng** |
| AR (bấm "Đặt vào không gian") | Bật, ARCore định vị | Đi lại quanh bàn | Có: mô hình neo vào mặt bàn (`ARAnchor`), camera AR theo vị trí máy (`TrackedPoseDriver`) |

Khung AR (`KhungAR.prefab`) có đủ AR Session, XR Origin, camera có `TrackedPoseDriver` gắn `devicePosition` / `deviceRotation`; mô hình đặt dưới một `ARAnchor`. Cấu trúc này đúng: điện thoại ra sau thì vẽ cảnh từ phía sau.

### 1.2 Bốn nguyên nhân làm người xem thấy "không đổi góc"

1. **Chạm màn hình là dời mô hình và xoay mặt trước về phía người xem.** `ManHinhAR.Dat()` mỗi lần đặt đều tính hướng `LookRotation` về phía camera. Một cú chạm ngắn lên mặt phẳng (rất dễ xảy ra khi cầm máy đi vòng) gọi lại `Dat()` → đi ra sau, chạm một cái, mô hình quay mặt trước lại phía mình. Đây là lỗi thật, phải sửa.
2. **Kéo 1 ngón là xoay mô hình.** Cầm máy đi vòng mà ngón tay chạm và trượt trên màn hình thì mô hình xoay theo, bù mất phần đi vòng.
3. **Hai mô hình hiện có gần như đối xứng tròn xoay.** Đèn sợi đốt có đế 8 mặt, 3 trụ; thấu kính hai mặt lồi giống nhau trước – sau. Nhìn từ phía sau gần như y hệt phía trước, nên kể cả khi app đúng, mắt khó thấy khác biệt. App chưa có dấu hiệu nào cho biết "đang nhìn từ phía nào".
4. **Không báo khi ARCore mất định vị.** Đi vòng qua chỗ bàn trơn, thiếu ánh sáng, ARCore có thể mất định vị; mô hình bị kéo theo máy. Sau khi đặt, chip trên cùng chỉ hiện tỉ lệ, không hiện trạng thái định vị.

Ngoài ra, nhật ký ngày 16/11 ghi rõ bản v0.2 bước 3 **chưa được thử trên điện thoại**, và tiêu chí nghiệm thu GĐ 1 "đi một vòng 360° mô hình đứng yên" vẫn đang chờ.

### 1.3 Sửa thế nào (giao Claude Code)

- Đặt lần đầu: mặt trước quay về người xem. Dời chỗ: **giữ nguyên hướng** trong không gian.
- Chạm ngắn **không** dời mô hình nữa; dời chỗ phải bấm nút "Dời chỗ". Xoay bằng ngón tay tắt mặc định (nút "Xoay tay" để bật).
- Thêm **vòng phương hướng** trên mặt bàn quanh mô hình (4 vạch màu, chữ Trước / Trái / Phải / Sau) và chip **"Đang nhìn: Sau · 182°"** tính từ vị trí điện thoại so với mô hình. Đây cũng là bộ chọn góc cho lớp video (mục 3).
- Chip báo **mất định vị** ("Đi chậm lại, hướng máy vào chỗ có hoa văn").
- Màn Xem 3D ghi rõ "Camera tắt — kéo để xoay; muốn đi quanh vật hãy bấm Đặt vào không gian".

Kiểm tra tự động trong XR Simulation: đặt mô hình, dời camera mô phỏng ra phía sau → chip phải báo "Sau", hướng mô hình trong không gian không đổi; chạm ngắn không làm mô hình xoay. Kiểm tra trên máy thật: đi một vòng 360°, chip đổi lần lượt Trước → Trái → Sau → Phải.

## 2. Nhận xét 2 — 5 video đồng bộ theo vị trí điện thoại

### 2.1 Đã làm và đã kiểm

**5 video thử** (dựng bằng máy tính vì chưa quay thật): con lắc cầu dây 45 cm trên giá, tấm lót có viền 4 màu ghi Trước / Trái / Phải / Sau. Mỗi video 30 s, 854 × 480, 30 khung/s, khoảng 0,9 MB. Trên hình có đồng hồ `t = 12,50 s`, số khung, thanh tiến trình, và **chớp đồng bộ** (đèn LED đỏ trên đỉnh cột + viền đỏ) ở giây 0, 10, 20 để mắt thấy ngay 5 video có khớp nhau không.

| Tệp | Góc | Máy quay đặt ở |
|---|---|---|
| `AR-Lab_test-dong-bo_1-truoc.mp4` | Trước | Trước vật 1,65 m, cao 0,72 m |
| `AR-Lab_test-dong-bo_2-trai.mp4` | Trái | Bên tay trái người đứng trước |
| `AR-Lab_test-dong-bo_3-phai.mp4` | Phải | Bên tay phải |
| `AR-Lab_test-dong-bo_4-sau.mp4` | Sau | Sau vật |
| `AR-Lab_test-dong-bo_5-tren.mp4` | Trên | Trên đỉnh, cao 2,15 m, chiếu thẳng xuống |

**Trang phát đồng bộ `phat5goc.html`**: nạp 5 video (link YouTube hoặc tệp), phát cả 5 cùng lúc, chỉ hiện 1. Cách giữ đồng bộ:

- Video đang hiện là **đồng hồ chuẩn**; 4 video ẩn vẫn chạy và cứ 0,25 s được so với đồng hồ chuẩn, lệch quá 0,3 s thì tua lại, tua **đón đầu** theo độ trễ tua mà trang tự học.
- Khi đổi góc: nếu video mới lệch quá 0,12 s thì tua nó trước; video cũ **vẫn chạy** cho tới khi video mới khớp rồi mới chuyển (chờ tối đa 3 s). Người xem không bao giờ thấy hình nhảy về đầu.
- Hết 30 s: cả 5 cùng về giây 0.
- Chọn góc theo vị trí: 0° = trước, 90° = đi vòng sang tay trái, 180° = sau, 270° = phải; nhìn xuống dốc hơn 55° là "Trên"; ranh giới có vùng đệm 10° để đứng ở mép không bị nhấp nháy. App dùng đúng công thức này.

Kết quả tự kiểm (trình duyệt Chromium, 5 tệp video phát cùng lúc):

| Phép thử | Kết quả |
|---|---|
| 37 lần đổi góc ngẫu nhiên trong 45 s, qua cả lúc quay vòng về giây 0 | Lệch lúc đổi lớn nhất 11 ms, trung bình 3 ms, không phải chờ |
| Giả lập máy chậm gấp 4, 20 lần đổi góc liên tiếp | Lệch lúc đổi lớn nhất 74 ms (≈ 2 khung hình), không lần nào phải đổi khi còn lệch |
| Cố ý làm 1 video lệch 3 s rồi đổi sang nó ngay | Trang tua lại, chờ 0,8 s, chuyển khi chỉ còn lệch 23 ms |
| Cố ý kéo lùi 1 video ẩn 2 s | Sau 1,5 s chỉ còn lệch 132 ms (dưới ngưỡng tua 300 ms) |

Phát hiện khi thử: máy chủ phát tệp video phải hỗ trợ tải từng đoạn (HTTP Range), nếu không thì tua bị nhảy về giây 0. YouTube và Firebase Hosting đều hỗ trợ; `python -m http.server` thì không.

### 2.2 Ràng buộc kĩ thuật của YouTube

- Unity **không phát được link YouTube trực tiếp** (VideoPlayer cần link tệp; tải file từ YouTube trái điều khoản). Cách đúng là nhúng trình phát YouTube (IFrame API) trong một **WebView** đặt chồng lên màn AR; app gọi `chonGoc('sau')` vào trang. Đây cũng là cách Google khuyên cho app Android.
- Trình phát YouTube trong WebView Android gần đây hay báo **lỗi 153** khi trang mở từ tệp nội bộ (không gửi nguồn trang). Vì vậy trang `phat5goc.html` phải đặt trên một **địa chỉ https** (Firebase Hosting hoặc GitHub Pages), không nhúng trong APK.
- 5 trình phát YouTube chạy cùng lúc tốn 5 luồng giải mã và 5 luồng tải. Với video 30 s chất lượng 480p thì nhẹ, nhưng **chưa biết** Sony SOG06 chịu được không. Trang thử đo được việc này ngay trên điện thoại (bảng "Lệch (ms)", "Lần chỉnh").
- Phương án dự phòng nếu máy yếu: chỉ chạy 2 trình phát (góc đang xem + góc kề gần nhất theo hướng đang đi), hoặc chuyển 5 video sang Firebase (5 × 1 MB) và phát bằng VideoPlayer của Unity — đồng bộ chắc hơn và chiếu được video lên một tấm phẳng đặt đúng vị trí máy quay trong AR.

## 3. Phương án tổng thể: một trục thời gian, hai lớp hiển thị

Như thầy nhắc: nội suy giữa các góc quay không cho góc nhìn đúng (đã kết luận ở khảo sát 10/11, mục 3.5), nên video không thể là lớp chính. Video dùng để **đo** và để **đối chiếu**; lớp chính là mô hình 3D chuyển động theo số liệu đo.

```mermaid
flowchart TB
  Q["Quay 5 máy cùng lúc<br/>vỗ tay + đèn LED ở đầu và cuối"] --> D["Đồng bộ: tìm mốc vỗ tay / LED<br/>→ độ lệch offset của từng video"]
  D --> P["Pipeline đo (GĐ 2)<br/>hiệu chuẩn → theo dõi vật → toạ độ 3D → thông số + sai số"]
  D --> Y["5 video bản nhẹ 30 s<br/>YouTube hoặc Firebase"]
  P --> G["Gói thí nghiệm<br/>mô hình GLB + quỹ đạo + vị trí 5 máy quay + offset"]
  Y --> G
  G --> A["App AR: đồng hồ chung t"]
  A --> L1["Lớp 1 (chính): mô hình 3D chạy theo quỹ đạo đo<br/>xem liền mạch mọi góc"]
  A --> L2["Lớp 2 (tham chiếu): video của máy quay gần điện thoại nhất<br/>khung nhỏ ở góc, chạm để phóng to"]
```

### 3.1 Lớp 1 — mô hình 3D (đường chính, GĐ 2 + GĐ 4)

Video → hiệu chuẩn máy quay → tìm vật trong từng khung → giao tia ngắm của các máy để ra (x, y, z) theo t → khớp mô hình vật lí (ví dụ `y = y₀ + v₀t − ½gt²`) → thông số kèm sai số → gói thí nghiệm. App phát mô hình theo quỹ đạo này; mỗi điện thoại tự vẽ từ vị trí của mình nên **mọi góc đều đúng**, kể cả những góc không có máy quay.

### 3.2 Lớp 2 — video tham chiếu (yêu cầu của thầy, làm được ngay)

- Mỗi video có vị trí máy quay trong hệ toạ độ của thí nghiệm. App lấy hướng từ vật tới điện thoại, so với hướng từ vật tới 5 máy quay, chọn **máy gần nhất** (có vùng đệm chống nhấp nháy). 5 vị trí chuẩn trước / trái / phải / sau / trên là trường hợp riêng.
- Mặc định video hiện ở **khung nhỏ góc màn hình** để người học so cảnh thật với mô hình; chạm vào thì phóng to toàn màn hình (đúng cách thầy mô tả: điện thoại tới góc nào thì màn hình chiếu video góc đó).
- Khi chưa có Lớp 1 (như bây giờ), video đang xem là đồng hồ chuẩn. Khi có Lớp 1, đồng hồ của app là chuẩn: app gửi `t` cho trang video mỗi 0,25 s, video lệch quá 0,3 s thì tua theo. Dừng, quay chậm, tua của mô hình kéo theo video.

### 3.3 Đồng bộ thời gian giữa các máy quay

- Đầu và cuối mỗi lần quay: **vỗ tay** (nghe được) và **chớp đèn LED** (nhìn được, chính xác hơn — 1 khung hình 240 fps ≈ 4 ms, 30 fps ≈ 33 ms).
- Pipeline tìm mốc trong từng video (đỉnh âm thanh hoặc khung đèn sáng), ghi `offset_s` cho từng video. Mốc ở cuối dùng để kiểm tra tốc độ khung của các máy có trôi không.
- Không cần cắt video cho khớp: gói ghi `offset_s`, app tua tới `t + offset_s`. Nếu đưa lên YouTube thì cắt sẵn cho tiện, khi đó `offset_s = 0`.

### 3.4 Bổ sung vào định dạng gói (đổi schema → chờ thầy quyết ⏸)

```json
"referenceVideos": {
  "syncEvent": "vỗ tay + LED đầu và cuối",
  "duration_s": 30.0,
  "views": [
    { "key": "truoc", "youtube": "<mã video>", "offset_s": 0.00,
      "camera": { "position_m": [0, 0.72, 1.65], "lookAt_m": [0, 0.30, 0] } },
    { "key": "tren", "youtube": "<mã video>", "offset_s": 0.00,
      "camera": { "position_m": [0, 2.15, 0], "lookAt_m": [0, 0, 0] } }
  ]
}
```

Quy ước trục: gốc toạ độ ở giữa mặt bàn, trục +Z hướng về phía "Trước" (phía người xem đứng khi đặt mô hình), trục Y hướng lên. Trường này tuỳ chọn: gói cũ không có thì app bỏ qua.

## 4. Kế hoạch trong tuần (27–29/11)

| # | Việc | Ai | Thời lượng | Phụ thuộc |
|---|---|---|---|---|
| 1 | Tải 5 video thử lên YouTube, chế độ **Không công khai**, bật cho phép nhúng; gửi 5 link | Thầy | 15 phút | — |
| 2 | Đặt `phat5goc.html` lên một địa chỉ https; thử trên Sony SOG06: 5 video có cùng chạy không, lệch bao nhiêu | Thầy quyết nơi đặt ⏸, Cowork làm | 30 phút | 1 |
| 3 | Sửa nhận xét 1 (mục 1.3) + lớp video tham chiếu (WebView) theo phiếu bàn giao; build APK | Claude Code trên HOANGLINH-PC | 1–2 phiên | 2 (nơi đặt trang) |
| 4 | Thử APK: đi vòng 360°, chip đổi đúng góc; video đổi theo, không phát lại từ đầu | Thầy | 20 phút | 3 |
| 5 | Nếu kịp: quay thật 1 thí nghiệm bằng 5 điện thoại (1 chiếc treo trên cao), vỗ tay + LED đầu và cuối, mỗi đoạn ≤ 30 s | Thầy + học sinh | 1 buổi | — |
| 6 | Cắt theo mốc đồng bộ, đưa 5 video thật lên YouTube, thay link trong gói | Cowork (cắt), thầy (tải lên) | 30 phút | 5 |

Thí nghiệm gợi ý cho bước 5: **con lắc đơn** hoặc **rơi tự do của viên bi** — vật nhỏ, màu nổi, chuyển động rõ ở cả 5 góc, sau này dùng luôn cho GĐ 2.

Điểm cần thầy quyết:

- ⏸ Nơi đặt trang phát video: **Firebase Hosting** (đằng nào GĐ 5 cũng cần; phải tạo dự án Firebase) hay **GitHub Pages** (bật trong repo công khai, nhanh nhưng là chỗ tạm).
- ⏸ Thêm trường `referenceVideos` vào định dạng gói.
- Kênh YouTube đăng 5 video thử: kênh cá nhân hay kênh trường (video thử nên để kênh cá nhân, Không công khai).

## 5. Việc chưa kiểm được

- YouTube trong WebView Android và 5 trình phát YouTube cùng lúc trên Sony SOG06: chưa có link nên chưa thử.
- Các sửa đổi trong Unity: chưa viết, chưa build (cần máy HOANGLINH-PC).
- Dấu của trục trái/phải trong app (`x > 0` của hệ toạ độ neo là bên tay trái người xem) suy ra từ mã; phiếu bàn giao yêu cầu Claude Code kiểm bằng XR Simulation trước khi dùng.

## Nguồn

- YouTube IFrame Player API, nhật ký thay đổi (Android WebView Media Integrity, 9/7/2025): https://developers.google.com/youtube/iframe_api_revision_history
- Lỗi YouTube 153 trong Android WebView (thiếu referrer): https://iframely.com/help/501993-you-tube-error-153-in-android-web-view
- Thư viện android-youtube-player (khuyến nghị phát YouTube qua WebView): https://github.com/stevezuju/android-youtube-player
- Khảo sát 10/11/2026, mục 3.4–3.6: `docs/archive/2026-11-10-tien-trinh-khao-sat.md`
