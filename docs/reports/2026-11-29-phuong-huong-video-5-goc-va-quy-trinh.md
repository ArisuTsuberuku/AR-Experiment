# Báo cáo: phương hướng app tạm 5 video, hướng dài hạn và quy trình Cowork ↔ Claude Code

Ngày: 29/11/2026 · Người viết: Claude Opus 5.5 (vai Cowork) · Trạng thái: chờ thầy Linh duyệt, chờ thầy hướng dẫn xem phần định hướng

Nối tiếp: `docs/reports/2026-11-27-phan-hoi-thay-goc-nhin-va-5-video.md` và phiếu `docs/handoff/2026-11-27-app-v03-goc-nhin-va-video-tham-chieu.md`.

## 0. Tóm tắt

| Việc | Kết luận | Làm ở đâu |
|---|---|---|
| Yêu cầu mới của thầy hướng dẫn: app tạm có **5 ô điền link YouTube**, điền xong thì đi quanh / xoay là đổi video | Làm được ngay, không cần chờ quay thật. Thay mục B6 của phiếu v0.3 (link viết cứng trong mã) bằng màn nhập link | Phiếu `2026-11-29-app-v03b-5-o-link-youtube.md` |
| Lỗi chạm vào mô hình là bị reset hướng | Đúng lỗi đã tìm ra hôm 27/11: `ManHinhAR.Dat()` gọi lại `LookRotation` mỗi lần chạm | Phiếu v0.3, phần A |
| Hướng dài hạn: đo → dựng 3D + hoạt ảnh, video các góc chạy song song | Đồng ý, khớp đường chính của dự án. Đề xuất thêm: **ghép 5 video thành 1 video lưới** để đồng bộ tuyệt đối | Mục 3.2 |
| Đứng đúng chỗ máy quay thì chồng video lên vật AR | Làm được, cần 3 thứ: video dạng tệp MP4 (không dùng YouTube), vị trí + thông số ống kính của từng máy quay, mặt chiếu đặt trong không gian. Chỉ cần **trùng vị trí**, xoay máy tại chỗ vẫn khớp | Mục 3.3 |
| Chuẩn quay: mốc vỗ tay / LED, cùng fps, 120 fps | Đồng ý. Bổ sung: **LED là mốc chính**, vỗ tay là mốc phụ; ép video về tốc độ khung cố định; tắt chống rung; tránh đèn điện lưới khi quay 120 fps | Mục 3.4 |
| Quy trình làm việc | Cowork lên ý tưởng, viết báo cáo + phiếu; Claude Code nhận phiếu, viết mã, kiểm, đóng phiên. Bộ prompt mẫu ở mục 5 | Mục 4, 5 |

## 1. Hiện trạng trên máy HOANGLINH-PC (kiểm sáng 29/11)

- Repo `D:\Dev\AR-Experiment`: commit cuối `656d587` (16/11, app v0.2). Chưa có thay đổi nào sau đó.
- Báo cáo và phiếu v0.3 (soạn 27/11 trên máy MSI) **chưa có trong repo**; phiên này chép vào `docs/reports/` và `docs/handoff/`.
- Gói thử `phat5goc.html` + 5 video `AR-Lab_test-dong-bo_*.mp4` **không tìm thấy** trên máy (đã dò `D:\OneDrive`, `D:\Dev`, Downloads, Documents, Videos). Cần tải lại từ cuộc trò chuyện ngày 27/11 vào `D:\Dev\AR-Experiment\tools\video-5-goc\`. Nếu không lấy lại được, Claude Code viết lại trang theo đặc tả ở báo cáo 27/11 mục 2.1 (prompt P2 có sẵn nhánh này).
- 5 link YouTube: chưa có.
- Nơi đặt trang phát (https): chưa quyết ⏸.

## 2. App tạm v0.3 (làm trong tuần)

### 2.1 Hiểu yêu cầu

Thầy hướng dẫn viết "hiển thị video khi xoay điện thoại". Hiểu theo tin nhắn trước của thầy: **đưa điện thoại tới vị trí nào quanh vật thì chiếu video góc đó** — tức là theo **vị trí** điện thoại so với mô hình, không phải theo việc lật máy trong tay (đứng yên mà lật máy thì không đổi góc nhìn vật). Thêm hai cách phụ để thử tiện:

| Màn | Góc được chọn bằng | Ghi chú |
|---|---|---|
| AR (camera bật) | Vị trí điện thoại so với mô hình đã neo | Cách chính, đúng ý thầy |
| Xem 3D (camera tắt) | Vị trí camera ảo khi kéo xoay mô hình | Cùng công thức, ngồi tại bàn cũng thử được |
| Cả hai | 5 nút chọn tay trong khung video | Để thầy kiểm từng video, tắt chế độ tự động |

### 2.2 Luồng màn hình

```mermaid
flowchart LR
  A[Thư viện] --> B[Chi tiết thí nghiệm]
  B -->|nút Video 5 góc| C[Nhập 5 link<br/>Trước · Trái · Phải · Sau · Trên]
  C -->|Lưu| B
  B -->|Đặt vào không gian| D[Màn AR<br/>chip Đang nhìn: Sau · 182°]
  D --> E[Khung video nhỏ góc trên phải<br/>chạm để phóng to]
  D -.->|giữ nút Video| C
```

- Mỗi ô nhận được cả link đầy đủ (`youtube.com/watch?v=…`, `youtu.be/…`, `/shorts/…`, `/embed/…`, `/live/…`) lẫn mã 11 kí tự. Ô hiện dấu ✓ khi tách được mã.
- Link lưu trong máy theo từng thí nghiệm; mở lại app vẫn còn.
- Nút **Chép cấu hình / Dán cấu hình**: cả 5 link gói thành một dòng để gửi qua Zalo, máy khác dán một lần là xong.
- Góc nào chưa có link: chiếu video góc gần nhất có link, chip ghi rõ "Sau — chưa có video, đang chiếu Trái".

### 2.3 Kĩ thuật (giữ như phiếu v0.3)

- YouTube phát trong **WebView chồng lên màn AR**, trang `phat5goc.html` đặt trên địa chỉ https; app gọi `chonGoc('sau')`. Unity không phát link YouTube trực tiếp được.
- Trang mở từ tệp trong APK dễ gặp lỗi 153 của YouTube. Claude Code thử thêm cách nạp trang bằng `LoadHTML` với `baseUrl` https; nếu vẫn lỗi thì bắt buộc phải có nơi đặt trang ⏸.
- 5 trình phát YouTube chạy cùng lúc trên Sony SOG06: chưa đo. Nếu máy không chịu nổi thì báo lại, chưa tự chuyển phương án.

### 2.4 Chia việc cho Claude Code

Phiếu v0.3 khá lớn. Chia 2 phiên để mỗi phiên có một bản APK thử được:

| Phiên | Nội dung | Phiếu | Prompt |
|---|---|---|---|
| A | Sửa góc nhìn: chạm không reset, nút Dời chỗ, xoay tay tắt mặc định, vòng phương hướng, chip "Đang nhìn", báo mất định vị | v0.3 phần A | P1 |
| B | Màn nhập 5 link + WebView + chọn video theo góc | v0.3 phần B + phiếu v0.3b | P2 |

## 3. Hướng dài hạn — nhận xét về đề xuất

### 3.1 Lỗi chạm vào mô hình bị reset tọa độ

Đúng như mô tả. Nguyên nhân trong mã: mỗi cú chạm ngắn lên mặt phẳng gọi lại `ManHinhAR.Dat()`, hàm này luôn quay mặt trước mô hình về phía camera. Ra phía sau chạm một cái là mô hình quay lại, nên trông như "không đổi góc". Cách sửa (phiếu v0.3 A1–A2): chỉ lần đặt đầu mới quay về người xem; dời chỗ phải bấm nút riêng và giữ nguyên hướng; xoay bằng ngón tay tắt mặc định.

### 3.2 Dựng lại thông số → khung 3D + hoạt ảnh, video các góc chạy song song

Đồng ý; đây chính là đường chính "đo – dựng lại" của dự án (Lớp 1: mô hình 3D chạy theo quỹ đạo đo; Lớp 2: video tham chiếu). Hai điểm cần làm rõ:

**a) "Chạy song song nên không lệch" chỉ đúng khi cả 5 video dùng chung một bộ giải mã.** 5 trình phát YouTube (hoặc 5 `VideoPlayer`) là 5 đồng hồ riêng; mạng chậm, máy bận là trôi, nên trang thử phải có vòng tự chỉnh mỗi 0,25 s. Trên Android, phát nhiều video cùng lúc còn là điểm yếu đã biết: Unity ghi nhận lỗi treo khi chuẩn bị nhiều video và cho biết nguyên nhân nằm ở thư viện giải mã của Android. Một số máy chỉ giải mã phần cứng được một luồng.

**Đề xuất: ghép 5 video thành 1 video lưới** (3 cột × 2 hàng, ô thứ 6 để đồng hồ / đồ thị hoặc để trống):

```
┌────────┬────────┬────────┐
│ Trước  │  Trái  │  Phải  │   mỗi ô 640×360 → khung 1920×720
├────────┼────────┼────────┤   (hoặc 960×540 → 2880×1080 nếu máy chịu được)
│  Sau   │  Trên  │ đồng hồ│
└────────┴────────┴────────┘
```

- Một tệp, một bộ giải mã, một đồng hồ → 5 góc **đồng bộ tuyệt đối theo cấu tạo**, đổi góc tức thì (chỉ đổi vùng cắt trên texture), không cần vòng tự chỉnh.
- Ghép bằng ffmpeg (bộ lọc `xstack`), keyframe dày (`-g 15`) để tua nhanh.
- Đổi lại: độ phân giải mỗi góc giảm. Với khung nhỏ góc màn hình và video tham chiếu thì đủ.
- Cần phát bằng `VideoPlayer` của Unity từ tệp MP4 (Firebase), **không dùng được YouTube**.

**b) Video 120 fps** phát chậm 4 lần (120 khung hiện trong 4 s thực). Với thí nghiệm nhanh thì đây là điều có lợi cho dạy học. Gói ghi `slowFactor = 4`; đồng hồ app tính thời gian vật lí `t = t_video / 4`.

### 3.3 Đứng đúng chỗ máy quay thì chồng video lên vật AR

Làm được, và đây là cách kiểm chứng mạnh nhất: người học thấy mô hình 3D trùng khít ảnh thật. Cần:

| Cần gì | Vì sao | Lấy từ đâu |
|---|---|---|
| Video dạng texture trong Unity | WebView chồng lên màn hình chỉ là một tấm phẳng 2D, không đặt vào không gian được | MP4 + `VideoPlayer` → `RenderTexture`. Phương án khác: plugin WebView vẽ ra texture (3D WebView của Vuplex, trả phí ⏸) |
| Vị trí, hướng của từng máy quay trong hệ toạ độ thí nghiệm | Để biết đứng đâu thì trùng | Hiệu chuẩn bằng bảng ChArUco đặt giữa bàn lúc đầu mỗi lần quay |
| Góc nhìn (FOV) và méo ống kính của từng máy | Để mặt chiếu đúng kích thước | Hiệu chuẩn thông số trong (một lần cho mỗi máy, mỗi chế độ quay) |
| Mô hình 3D đúng tỉ lệ 1:1 | Để mô hình trùng ảnh | Đã có quy trình Blender, đặt tỉ lệ theo số đo thật |

**Cách vẽ đơn giản (đề xuất làm trước): "màn chiếu ảo".** Với máy quay k ở vị trí C, đặt một tấm phẳng vuông góc trục ống kính, cách C một đoạn d (bằng khoảng cách tới vật), cao `H = 2·d·tan(FOV_dọc/2)`, dán video lên. Đứng đúng tại C thì tấm phẳng phủ khít đúng khung hình máy quay đã thấy, dù điện thoại có FOV khác.

Điểm quang học đáng chú ý: **chỉ cần trùng vị trí, không cần trùng hướng.** Xoay điện thoại quanh chính điểm C không sinh thị sai, nên ảnh vẫn khớp; chỉ khi dời khỏi C mới lệch. Sai lệch góc ước lượng:

```
δ ≈ Δ · |1/z − 1/d|     (Δ: khoảng dời khỏi C; z: độ sâu của điểm trên vật)
Ví dụ Δ = 5 cm, vật sâu 0,4–0,6 m, d = 0,5 m → δ ≲ 0,025 rad ≈ 1,4°
```

Vì thế cho video hiện dần theo khoảng cách tới C: rõ hẳn khi lệch dưới khoảng 5 cm, mờ dần tới 0 ở khoảng 15 cm. Trong AR vẽ 5 **chân máy ảo** (biểu tượng máy quay + chóp nhìn) để người xem biết đi tới đâu, kèm mũi tên dẫn đường và thanh trượt độ trong suốt.

**Cách nâng cao (sau này): chiếu video lên bề mặt mô hình** như một máy chiếu đặt tại C. Mặt vật nhìn đúng từ nhiều góc hơn, nhưng phần nền (bàn, tường) mất và phải xử lí vùng bị che. Để sau khi cách đơn giản đã chạy.

### 3.4 Chuẩn quay video nhiều máy

| Mục | Quy định | Lí do |
|---|---|---|
| Mốc đồng bộ | **LED chớp** là mốc chính, **vỗ tay** là mốc phụ; làm cả ở đầu và cuối | Âm thanh và hình trong điện thoại có độ trễ khác nhau tuỳ máy, nên mốc nhìn thấy đáng tin hơn. Mốc cuối dùng để kiểm các máy có trôi tốc độ không |
| LED | Đặt chỗ **cả 5 máy đều thấy** (kể cả máy trên cao); chớp theo mẫu cố định, ví dụ 3 chớp cách 0,2 – 0,4 s (Arduino) | Phần mềm tự tìm mẫu, không nhầm với phản xạ |
| Tốc độ khung | Cùng một giá trị cho mọi máy; 120 fps cho thí nghiệm nhanh, 30–60 fps cho thí nghiệm chậm | Ở 120 fps, sai số đồng bộ ±1 khung ≈ ±8 ms |
| Tốc độ khung cố định | Kiểm bằng `ffprobe`; nếu biến thiên thì ép về cố định bằng ffmpeg trước khi xử lí | Nhiều điện thoại quay ở tốc độ khung **biến thiên**, gây lệch khi ghép |
| Chống rung | **Tắt** | Chống rung điện tử cắt và bẻ khung hình, làm sai hiệu chuẩn |
| Lấy nét, phơi sáng | Khoá (AE/AF lock), zoom 1×, cùng độ phân giải | Ảnh không đổi giữa chừng, thông số ống kính giữ nguyên |
| Ánh sáng | Ánh sáng ban ngày hoặc đèn LED nguồn một chiều; tránh đèn ống / LED rẻ chạy thẳng điện lưới | Điện lưới 50 Hz làm đèn nhấp nháy 100 Hz; quay 120 fps sẽ thấy sọc và nhấp nháy khoảng 20 Hz |
| Thời gian phơi | ≤ 1/500 s với vật nhanh (cần đủ sáng) | Giảm nhoè chuyển động |
| Hiệu chuẩn | 3 s đầu: bảng ChArUco nằm giữa bàn, mọi máy đều thấy, rồi cất đi; đo và ghi vị trí máy bằng thước vào `ghi-chu.md` | Ra vị trí máy quay trong cùng hệ toạ độ |
| Độ dài | ≤ 30 s mỗi đoạn | Nhẹ, dễ đồng bộ |
| Người trong khung | Không có mặt học sinh | Repo công khai |

### 3.5 Lộ trình nhánh video

| GĐ | Việc | Sản phẩm | Phụ thuộc |
|---|---|---|---|
| V0 (tuần này) | App tạm: sửa góc nhìn (phiên A) + 5 ô link YouTube (phiên B) | APK v0.3 | Nơi đặt trang ⏸, 5 link |
| V1 | Quay thật 1 thí nghiệm (con lắc đơn hoặc bi rơi) bằng 5 máy theo chuẩn 3.4 | Phiên quay trong `02_Video_Goc` + `ghi-chu.md` | Thiết bị: 5 điện thoại, giá, LED |
| V2 | Công cụ đồng bộ `pipeline/0_dong_bo/`: kiểm tốc độ khung, tìm mốc LED + vỗ tay, tính độ lệch, cắt, xuất 5 MP4 + video lưới + ảnh kiểm | Báo cáo đồng bộ, sai số từng máy | ffmpeg, V1 |
| V3 | App v0.4: phát video lưới từ Firebase bằng `VideoPlayer`; YouTube giữ làm dự phòng | APK v0.4 | Dự án Firebase ⏸, trường `referenceVideos` trong gói ⏸ |
| V4 | Hiệu chuẩn ChArUco → vị trí 5 máy; chân máy ảo + màn chiếu ảo trong AR | APK v0.5 | V2, V3 |
| V5 | Lớp 1: quỹ đạo đo → hoạt ảnh 3D; đồng hồ app làm chuẩn, video bám theo | APK v0.6 | GĐ 2 của lộ trình chính |

## 4. Quy trình làm việc

```mermaid
flowchart LR
  T[Thầy hướng dẫn<br/>yêu cầu, duyệt] --> L[Thầy Linh<br/>quyết ⏸, quay, thử APK]
  L --> C[Cowork<br/>nghiên cứu, báo cáo, phiếu, bản thử nhanh]
  C -->|phiếu docs/handoff| K[Claude Code trên HOANGLINH-PC<br/>mã, kiểm, build, commit]
  K -->|mục 6 phiếu + TIEN_TRINH| C
  K -->|APK| L
  L -->|phản hồi, log| C
  C -->|tin nhắn báo cáo| T
```

| Ai | Làm | Không làm |
|---|---|---|
| Cowork (Claude trong Project "Tạo thí nghiệm AR") | Nghiên cứu, so phương án, viết báo cáo `docs/reports/`, phiếu `docs/handoff/`, bản thử nhanh (trang HTML, video thử, lệnh ffmpeg), soát mục 6 phiếu, soạn tin nhắn báo thầy hướng dẫn | Sửa mã trong `unity/`, `pipeline/` |
| Claude Code (HOANGLINH-PC) | Đọc phiếu, lập kế hoạch, viết mã, chạy kiểm (XR Simulation, test, build), ghi mục 6, cập nhật `TIEN_TRINH.md`, đồng bộ vault, commit + push | Đổi định dạng gói, tạo Firebase, cài phần mềm lớn (dừng ở ⏸) |
| Thầy Linh | Quyết ⏸, quay video, tải YouTube, mở phiên Claude Code bằng prompt mẫu, cài và thử APK | — |

Vòng một việc:

1. Thầy hướng dẫn gửi nhận xét → dán vào Cowork (kèm ảnh chụp tin nhắn).
2. Cowork kiểm mã / tài liệu, viết báo cáo + phiếu, đặt vào repo, nêu điểm ⏸ cần quyết.
3. Thầy Linh quyết ⏸, mở Claude Code, dán prompt (mục 5).
4. Claude Code lập kế hoạch → thầy Linh đồng ý → làm → kiểm → ghi mục 6 → đóng phiên.
5. Thầy Linh cài APK, thử theo tiêu chí; lỗi thì gửi mô tả + log cho Claude Code (P3).
6. Cowork soát kết quả (P5), cập nhật báo cáo, soạn tin nhắn cho thầy hướng dẫn, mở phiếu tiếp.

Mẹo:

- Một phiếu ≈ một phiên Claude Code, ra một thứ thử được (APK, ảnh chụp, báo cáo số).
- Tiêu chí đạt phải kiểm được bằng máy (log, test, ảnh chụp giao diện) trước khi đưa lên điện thoại.
- Bật **chế độ lập kế hoạch** (Shift+Tab hai lần trong Claude Code) cho phiên đầu của mỗi phiếu: Claude Code chỉ đọc và đề xuất, chưa sửa tệp.
- Lỗi trên điện thoại: luôn kèm `adb logcat` lưu vào `work/logs/`.

## 5. Prompt mẫu cho Claude Code

Dán vào Claude Code mở ở thư mục `D:\Dev\AR-Experiment`. Phần trong `<…>` thay theo việc.

### P0 — Khung chung mở phiên

```text
Đọc theo thứ tự: AGENTS.md → TIEN_TRINH.md (mục "Đang làm", "Tiếp") → phiếu docs/handoff/<tên-phiếu>.md → báo cáo nền ghi trong phiếu.
Ghi "Claude Code" vào bảng "Đang làm" (thư mục: <unity/ | pipeline/ | tools/>).

Trước khi sửa tệp nào:
1. Tóm tắt phiếu trong 5–8 gạch đầu dòng.
2. Kế hoạch theo từng tệp (sửa gì, vì sao), thứ tự làm, cách kiểm từng tiêu chí ở mục 4 của phiếu.
3. Liệt kê điểm chưa rõ và điểm ⏸.
Chờ tôi trả lời "ok" rồi mới làm.

Khi làm: chỉ ghi trong thư mục phiếu cho phép; không đổi schema gói; không đưa khoá/token vào repo.
Khi xong: chạy đủ tiêu chí đạt, ghi mục 6 của phiếu (đã làm, tệp sinh ra, kiểm tra + kết quả, chưa làm được), rồi đóng phiên 5 bước theo AGENTS.md (kiểm tra → TIEN_TRINH.md → xoá tên khỏi "Đang làm" → python tools/sync_vault.py → commit + push).
Trả lời tôi bằng tiếng Việt, ngắn gọn.
```

### P1 — Phiên A: sửa góc nhìn (phiếu v0.3, chỉ phần A)

```text
Dùng khung P0 với phiếu docs/handoff/2026-11-27-app-v03-goc-nhin-va-video-tham-chieu.md.
Phiên này CHỈ làm phần A (mục 3.A1–A6). Chưa làm phần B (video).

Lỗi chính cần sửa: chạm ngắn lên màn hình gọi lại ManHinhAR.Dat() và quay mặt trước mô hình về camera, nên đi ra sau chạm một cái là mô hình bị "reset" hướng.
Yêu cầu:
- Đặt lần đầu mới quay về người xem; nút "Dời chỗ" giữ nguyên hướng neo trong không gian.
- Bỏ chạm-ngắn-để-dời; xoay 1 ngón tắt mặc định (nút "Xoay tay").
- Vòng phương hướng 4 màu + chip "Đang nhìn: <góc> · <độ>°" theo công thức ở A4; tách phần tính góc thành lớp riêng GocNhin.cs (hàm thuần, nhận vị trí camera trong hệ neo, trả key + độ, có vùng đệm) để phiên B dùng lại và để viết test.
- Chip báo mất định vị (A5); dòng phụ ở màn Xem 3D (A6).

Kiểm:
- Test EditMode cho GocNhin.cs: 5 góc chuẩn, các ranh giới ±45°, vùng đệm, góc Trên.
- XR Simulation theo mục 4 của phiếu, in log ARLAB_GOCNHIN OK; kiểm dấu trái/phải và ghi kết luận vào mục 6.
- Chụp giao diện bằng ARLabSetup.ChupGiaoDien để thấy vòng phương hướng và chip.
- Build APK, kiểm aapt như phiếu; ghi dung lượng.
```

### P2 — Phiên B: 5 ô link YouTube + lớp video

```text
Dùng khung P0 với phiếu docs/handoff/2026-11-29-app-v03b-5-o-link-youtube.md (phiếu này thay mục B6 của phiếu v0.3; các mục B khác của v0.3 vẫn giữ).
Điều kiện: phiên A đã xong (có GocNhin.cs). Nếu chưa, dừng và báo.

Bước 0 — trang phát:
- Kiểm tools/video-5-goc/phat5goc.html. Nếu có: đọc, giữ nguyên API chonGoc/batDau/tamDung/baoCao.
- Nếu KHÔNG có: viết lại theo đặc tả ở docs/reports/2026-11-27-phan-hoi-thay-goc-nhin-va-5-video.md mục 2.1 (5 trình phát YouTube IFrame, hiện 1, đồng hồ chuẩn là video đang hiện, so 0,25 s, tua khi lệch > 0,3 s, đổi góc chờ video mới khớp ≤ 0,12 s), thêm cho phép ô trống trong ?v=. Kèm trang kiểm thử với 5 tệp MP4 nội bộ nếu có.

Sau đó làm theo phiếu v0.3b: màn nhập 5 link, tách mã YouTube (có test), lưu theo id gói, chép/dán cấu hình, WebView chồng màn AR, chọn video theo GocNhin (AR và Xem 3D) + 5 nút chọn tay.
Nơi đặt trang: đọc URL từ cấu hình; chưa có URL thì thử LoadHTML với baseUrl https và ghi kết quả (có lỗi 153 không). Không tự tạo Firebase hay bật GitHub Pages.
Kiểm theo mục 4 của phiếu v0.3b; mọi số đo trên điện thoại để trống chờ thầy thử.
```

### P3 — Sửa lỗi sau khi thử trên điện thoại

```text
Thầy thử APK <phiên bản, giờ build> trên Sony SOG06 (Android 14).
Hiện tượng: <mô tả, bước làm, ảnh chụp nếu có>.
Mong đợi: <…>.
Log: chạy adb logcat trong lúc tái hiện, lưu vào work/logs/<số>-<tên>.log.

Yêu cầu: tìm nguyên nhân trước khi sửa — đọc log, đọc mã liên quan, tái hiện trong XR Simulation hoặc test nếu được.
Báo cho tôi: nguyên nhân + bằng chứng (dòng log, dòng mã), cách sửa nhỏ nhất. Chờ "ok" rồi sửa.
Không sửa gì ngoài phạm vi lỗi. Sửa xong: kiểm lại tiêu chí của phiếu liên quan, build, ghi nhật kí vào TIEN_TRINH.md (mục "Bài học" nếu có), đóng phiên.
```

### P4 — Công cụ đồng bộ video (GĐ V2, khi đã có phiên quay thật)

```text
Dùng khung P0 với phiếu docs/handoff/<ngày>-pipeline-dong-bo-5-video.md (Cowork sẽ soạn).
Đầu vào: phiên quay <02_Video_Goc/…/<ngày>_1/> gồm 5 video + ghi-chu.md. Chép vào work/, không sửa gốc.
Viết pipeline/0_dong_bo/ (Python + ffmpeg/ffprobe):
1. ffprobe từng video: fps, CFR hay VFR, độ phân giải, thời lượng → bảng.
2. Ép về CFR nếu cần.
3. Tìm mốc LED (độ sáng vùng chọn theo từng khung, mẫu 3 chớp) và mốc vỗ tay (đỉnh âm thanh) ở đầu và cuối.
4. Tính offset_s từng video theo LED; so với vỗ tay; so mốc cuối để ước lượng trôi tốc độ.
5. Cắt 5 video cùng mốc, ≤ 30 s; xuất 5 MP4 nhẹ + 1 video lưới 3×2 (xstack, -g 15).
6. Ảnh kiểm: cùng một khung LED sáng của cả 5 video đặt cạnh nhau.
7. Báo cáo JSON + MD: offset, sai số (khung và ms), trôi.
Kiểm bằng 5 video thử AR-Lab_test-dong-bo_* (đã biết lệch 0) và một bản cố ý lệch 0,5 s.
```

### P5 — Cho Cowork: soát kết quả và mở việc tiếp

```text
Đây là mục 6 của phiếu <tên> do Claude Code ghi và phản hồi sau khi thử trên điện thoại: <dán>.
Kèm tin nhắn mới của thầy hướng dẫn: <ảnh/chữ>.
Việc: (1) soát kết quả với tiêu chí đạt, chỉ ra chỗ chưa đạt; (2) cập nhật báo cáo; (3) soạn phiếu tiếp nếu cần; (4) soạn tin nhắn ngắn báo thầy hướng dẫn.
```

## 6. Điểm cần quyết

- ⏸ Nơi đặt trang phát video (https): **Firebase Hosting** (dù sao GĐ V3 cũng cần, phải tạo dự án Firebase) hay **GitHub Pages** (nhanh, chỗ tạm). Chưa có thì app tạm chỉ chạy được nếu cách `LoadHTML` + `baseUrl` qua được lỗi 153.
- ⏸ Thêm trường `referenceVideos` vào định dạng gói (cần ở GĐ V3; app tạm lưu link trong máy nên chưa cần).
- Lấy lại gói thử `phat5goc.html` + 5 video ngày 27/11, chép vào `tools/video-5-goc/`.
- Thiết bị quay GĐ V1: 5 điện thoại có quay 120 fps ở chế độ thường (không phải chế độ slow-motion tự sửa tốc độ) không; LED + Arduino.
- ⏸ Có mua plugin WebView vẽ ra texture (khoảng 180 USD) không. Đề xuất **không**: chuyển sang MP4 + `VideoPlayer` ở GĐ V3 thì không cần.

## Nguồn

- Unity Issue Tracker, Android `VideoPlayer.Prepare` nhiều video bị treo (do MediaCodec của Android): https://issuetracker.unity3d.com/issues/android-videoplayer-dot-prepare-with-multiple-videos-freezes-the-application-ndkmediacodec-sf-error-code-38
- Unity Discussions, giới hạn giải mã nhiều video trên điện thoại: https://discussions.unity.com/t/using-videoplayer-to-play-multiple-videos-on-a-webgl-phone-with-only-one-being-played/1527891
- Variable frame rate (điện thoại thường quay tốc độ khung biến thiên): https://en.wikipedia.org/wiki/Variable_frame_rate
- Ép VFR về CFR bằng ffmpeg: https://forum.videohelp.com/showthread.php?p=2686552
- Vuplex 3D WebView (vẽ trang web ra texture, phát YouTube): https://developer.vuplex.com/webview/overview · giá bản Android: https://assetstore.unity.com/packages/tools/gui/3d-webview-for-android-137030
- Báo cáo 27/11 (lỗi 153, WebView, trang phát đồng bộ): `docs/reports/2026-11-27-phan-hoi-thay-goc-nhin-va-5-video.md`
