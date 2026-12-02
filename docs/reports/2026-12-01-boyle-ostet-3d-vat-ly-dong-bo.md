# Báo cáo: Triển khai 2 thí nghiệm Boyle & Oersted — mô hình 3D, phân tích vật lí, tương tác AR và ghép video 5 góc đồng bộ

Ngày: 02/12/2026 · Thực hiện: Antigravity (cùng thầy Vũ Hoàng Linh) · Trạng thái: chờ thầy thử APK v0.5.0, đo kích thước thật và duyệt phát hành (`status: draft`)

> **Nguồn dữ liệu gốc (chỉ đọc):** `D:\OneDrive\Công việc\04_Kho_Tai_Nguyen_Chung\05_Du_An_Code_&_EdTech\AR_experiment_website\02_Video_Goc` (`Boyle`, `Ostet`). Toàn bộ xử lí chạy trên bản sao trong `work/`, không sửa dữ liệu gốc.

---

## 0. Tóm tắt kết quả

| Hạng mục | Boyle (`boyle`) | Oersted / La bàn tang (`ostet`) |
|---|---|---|
| Video 5 góc đồng bộ (`video_5goc.mp4`) | 25,0 s · 750 khung @ 30 fps CFR · 1536×576 · 5,86 MB | 31,5 s · 945 khung @ 30 fps CFR · 1536×576 · 5,98 MB |
| Độ lệch đồng bộ âm thanh GCC-PHAT (`drift_ms`) | Cực đại `0,81 ms` (5 góc, `audio_snr >= 23,16`) | Cực đại `0,38 ms` (5 góc, `audio_snr >= 38,03`) |
| Mô hình 3D (`model/scene.glb`) | `643 KB` (27 renderer, pivot động cho 2 cột nước, cột khí, kim áp kế, bánh đà) | `705 KB` (36 renderer, pivot động cho kim la bàn, con chạy, núm xoay, mốc LED 3D) |
| Gói đóng chuẩn `schemaVersion: "0.1"` | `experiments/boyle/` (`status: draft`, chưa có `"publish": true`) | `experiments/ostet/` (`status: draft`, chưa có `"publish": true`) |
| Tái tạo & đồng bộ trong app `AR Lab` v0.5.0 | Chế độ **Theo video**, **Tương tác AR** (kéo cột khí / quay bơm / xả van / ghi điểm đo / đồ thị $p(V)$) & **Ghép AR** | Chế độ **Theo video**, **Tương tác AR** (dòng $I$, biến trở $R$, chỉnh $45^\circ$, đảo chiều $I$, vectơ $\vec{B}_0, \vec{B}_{\text{dây}}, \vec{B}_{\text{tổng}}$ 3D, LED 3D) & **Ghép AR** |

---

## 1. Đồng bộ video 5 góc & ghép khung lưới (`pipeline/2_dong_bo/dong_bo_5_goc.py`)

- Tương quan chéo pha GCC-PHAT trên kênh âm thanh và kiểm chéo thời điểm loé đèn đồng bộ cắt sạch phần lệch đầu giữa 5 máy quay thành các đoạn 30 fps CFR đồng nhất, rồi ghép thành **1 video lưới 3×2** duy nhất (`1536×576`, mỗi ô `512×288` kèm nhãn góc):
  - Hàng trên: `truoc`, `trai`, `phai`
  - Hàng dưới: `sau`, `tren`, ô trống
- Dung lượng nhỏ gọn dưới giới hạn 20 MB của gói (`5,86 MB` cho Boyle, `5,98 MB` cho Oersted).
- Đã kiểm bằng mắt ảnh kiểm chứng (`kiem_chung_dong_bo.png`) và ảnh chụp giao diện app: khung hình không lộ mặt học sinh.

---

## 2. Phân tích yếu tố vật lí thực nghiệm (`pipeline/3_theo_doi/`)

Số liệu bên dưới được trích xuất trực tiếp từ video gốc (không dùng số bịa), lưu kèm sai số và hạn chế trung thực trong `tracks/*_thuc_nghiem.csv` và `work/phan-tich/*/ket_qua_*.json`.

### 2.1. Thí nghiệm Định luật Boyle (`phan_tich_boyle.py`)

- **Phương pháp:** Theo dõi mặt thoáng mực nước hai nhánh theo vạch thước `0–30 cm` và góc kim áp kế Bourdon (đã khử phối cảnh elip) trên toàn bộ `750 khung` (trong đó `15 khung` bị tay che được nội suy); khớp mô hình đẳng nhiệt $p_{\text{abs}}(h_{\text{khí}} + h_{\text{chết}}) = C$.
- **Kết quả đo:**
  - $p_{\text{abs}}(h_{\text{khí}} + h_{\text{chết}}) = 2425{,}7 \pm 91{,}0\ \text{kPa}\cdot\text{cm}$ ($\pm 3{,}75\%$)
  - $h_{\text{chết}} = 0{,}5\ \text{cm}$, $h_{\text{khí},0} = 21{,}45\ \text{cm}$, $h_{\text{khí},\min} = 14{,}47\ \text{cm}$, $p_{\text{abs},\max} = 160{,}93\ \text{kPa}$
  - Hệ số xác định mô hình đẳng nhiệt: $R^2 = 0{,}9481$; sai số toàn phương trung bình: $\text{RMSE}_p = 4{,}76\ \text{kPa}$
  - 3 bậc nén ổn định:
    1. Ban đầu (`0,4–2,0 s`): $h_{\text{khí}} = 21{,}45\ \text{cm}$, $p_{\text{abs}} = 102{,}98\ \text{kPa}$ ($pV = 2260{,}1\ \text{kPa}\cdot\text{cm}$)
    2. Sau bơm 1 (`10,0–13,0 s`): $h_{\text{khí}} = 18{,}37\ \text{cm}$, $p_{\text{abs}} = 133{,}18\ \text{kPa}$ ($pV = 2512{,}7\ \text{kPa}\cdot\text{cm}$)
    3. Sau bơm 2 (`21,5–24,2 s`): $h_{\text{khí}} = 14{,}47\ \text{cm}$, $p_{\text{abs}} = 160{,}93\ \text{kPa}$ ($pV = 2408{,}3\ \text{kPa}\cdot\text{cm}$)
- **Hạn chế / chưa đo thật:** Chiều cao cột khí/nước được chuẩn hoá theo vạch thước `0–30 cm` thật trên bộ thí nghiệm; kích thước vỏ bệ bơm tay quay và vỏ áp kế ước lượng theo tỉ lệ ảnh, chưa đo thước kẹp.

### 2.2. Thí nghiệm Tác dụng từ của dòng điện — La bàn tang (`phan_tich_ostet.py`)

- **Phương pháp:** Căn chỉnh ECC sub-pixel trên vành chia độ từ `tren.mp4`, kết hợp dò đầu kim đỏ thuần (`r_pure`) cho góc lớn và hồ sơ 1D trừ nền tĩnh (`raw_prof - base_dil`) + Viterbi cho vùng góc nhỏ/vừa; đọc $I(t), U(t)$ từ LED nguồn KHST bằng căn chỉnh viền 2 tầng + đối sánh 7 thanh (khớp **14/14 mốc dòng điện $I$** và sai số $\le 0{,}1\ \text{V}$ cho $U$), mở rộng mặt nạ che tay $\pm 6$ khung (`184/945` khung LED bị tay che) và lọc ngoại lệ theo định luật Ôm ($R_{\min} = 20\ \Omega$); khớp Angular MLE $\arg\min_k \sum (\alpha_i - \arctan(k I_i))^2$.
- **Kết quả đo:**
  - Hệ số la bàn tang: $k = 23{,}6 \pm 2{,}39\ \text{A}^{-1}$
  - Dòng tại góc lệch $45^\circ$: $I_{45^\circ} = 0{,}0424 \pm 0{,}0043\ \text{A}$ (khớp trực quan mốc `t = 13 s` và `29 s` trên LED `0,04 A`)
  - Dải đo: $U_{\max} = 5{,}5\ \text{V}$, $I_{\max} = 0{,}18\ \text{A}$, $\alpha_{\max} = 71{,}94^\circ$
  - Độ khớp tĩnh: $R^2_\alpha = 0{,}811$, $\text{RMSE}_\alpha = 9{,}62^\circ$
  - Khi xét trễ quán tính kim $\tau = 0{,}233\ \text{s}$: $k_{\text{lag}} = 24{,}2\ \text{A}^{-1}$, $R^2_{\text{lag}} = 0{,}8418$, $\text{RMSE}_{\text{lag}} = 8{,}8^\circ$
  - Điện trở mạch ước lượng: $R_{\text{mạch}} \approx 34{,}2\ \Omega$
  - Thành phần ngang từ trường Trái Đất ước lượng: $B_0 \approx 56{,}0 \pm 5{,}7\ \mu\text{T}$
- **Hạn chế / chưa đo thật:** Giá trị $B_0$ và kích thước khung vỏ KHST đang dùng ước lượng bán kính cuộn dây $R = 0{,}095\ \text{m}$ và số vòng $N = 200$ vòng; cần thầy đo thật $R$ và xác nhận cọc cắm $N$ để chốt giá trị $B_0$ tuyệt đối.

---

## 3. Mô hình 3D Blender & Gói nội dung (`pipeline/4_dung_3d/`, `pipeline/6_dong_goi/`)

- Cập nhật `chat_lieu.py`, tạo `boyle_blender.py` và `ostet_blender.py` (hỗ trợ xuất ảnh kiểm tra và sinh hoạ tiết qua Python hệ thống khi Blender không có Pillow):
  - `experiments/boyle/model/scene.glb` (**643 KB**): cụm bơm nén khí tay quay (`BanhDa`) nối ống cao su tới giá 2 ống thuỷ tinh có cột nước (`MucNuocTrai`, `MucNuocPhai`), cột khí (`CotKhi`), thước `0–30 cm` và áp kế Bourdon (`KimApKe` đặt tâm xoay chính xác).
  - `experiments/ostet/model/scene.glb` (**705 KB**): nguồn DC KHST (`NumChinhDong`, `ManHinhLED`), biến trở con chạy cam (`ConChay`), hệ dây nối, cuộn dây đồng tròn và la bàn tang `0–90–0–90` có kim nam châm + kim chỉ nhôm (`KimLaBan`).
- Đóng gói bởi `pipeline/6_dong_goi/dong_goi_thi_nghiem.py` theo `schemaVersion: "0.1"`, giữ `"status": "draft"`, không gắn `"publish": true`, `minAppVersion: "0.5.0"`.

---

## 4. Tái tạo vật lí, AR tương tác & Ghép video 5 góc trong Unity (`v0.5.0`)

Các thành phần mới/cập nhật trong `unity/ARLab/`:

1. **Vật lí thuần & kiểm chứng đơn vị (`VatLyThiNghiem.cs`, `VatLyThiNghiemTests.cs`):**
   - Áp suất đẳng nhiệt Boyle và quy đổi mực nước hai nhánh / góc kim áp kế Bourdon; góc lệch la bàn tang $\alpha = \arctan(kI)$, động lực học kim tắt dần bậc 2, $B_{\text{dây}}$ tại tâm cuộn dây; vẽ đồ thị $p(V)$ theo thời gian thực và tính vùng UV cho `OVideo5Goc`.
2. **Đọc quỹ đạo thực nghiệm (`DocQuyDao.cs`):**
   - Đọc CSV trong `tracks/` và nội suy tuyến tính bằng tìm kiếm nhị phân theo thời gian $t$.
3. **Phát lưới 5 góc 0 ms & giữ tương thích YouTube (`TrinhPhatVideoLuoi.cs`, `CatO5Goc.shader`, `LopVideo.cs`):**
   - Khi người dùng có nhập link trong `KhoVideo5Goc`, ưu tiên WebView YouTube để giữ nguyên hành vi v0.4.x (`KiemTraVideo5` vẫn đạt).
   - Khi chưa nhập link riêng và gói có `timeline.videoGrid`, phát duy nhất 1 `VideoPlayer` (`1536×576`) vào `RenderTexture` nguồn rồi dùng shader `ARLab/CatO5Goc` cắt 1 ô (`512×288`) khi đổi góc — chuyển góc **0 ms**, đồng bộ khung hình tuyệt đối.
4. **Điều khiển AR & chế độ "Ghép AR" (`MoPhongThiNghiem.cs`, `AppARLab.cs`, `ManHinhAR.cs`, `ARLab.uxml`, `ARLab.uss`):**
   - Hoạt động đồng bộ ở cả màn **Xem 3D** và màn **Đặt vào không gian (AR)** qua nút **Thí nghiệm** và **Ghép AR**.
   - Chế độ **Theo video**: mô hình chạy khớp từng khung hình với video 5 góc và bảng đọc số thực nghiệm; có thanh tua, phát/tạm dừng, tốc độ `1× / 0,5×`.
   - Chế độ **Tương tác AR**: điều chỉnh trực tiếp cột khí $h$ / quay bơm / xả van / ghi điểm vẽ đồ thị $p(V)$ (Boyle), hoặc dòng $I$ / biến trở $R$ / chỉnh $45^\circ$ / đảo chiều $I$ / bật-tắt vectơ từ trường 3D $\vec{B}_0, \vec{B}_{\text{dây}}, \vec{B}_{\text{tổng}}$ & LED 3D (Oersted).
   - Chế độ **Ghép AR**: dựng 5 trụ máy quay ảo quanh mô hình (tô cam góc đang xem) cùng tấm màn chiếu 3D đồng bộ phía sau mô hình (chỉnh được độ mờ `10%–100%`).
   - Bổ sung ghép gói đóng sẵn (`TrongApp`) không bị ẩn khi máy chủ Firebase chưa phát hành gói nháp mới, và thêm chip lọc `Nhiệt`, `Từ` trên màn thư viện.

---

## 5. Kết quả kiểm thử & build cục bộ

| Kiểm tra | Kết quả | Ghi chú |
|---|---|---|
| `python -m unittest tools/test_phat_hanh_goi.py` | **10/10 OK** | Quy tắc kiểm gói & phát hành hợp lệ |
| Unity EditMode (`VatLyThiNghiemTests` + bộ cũ) | **48/48 Passed** | `failed="0"` sau lần sửa cuối |
| `ARLabSetup.KiemTra` | **ARLAB_KIEMTRA OK** | Nạp đủ 5 gói (`boyle` 27 renderer, `ostet` 36 renderer) |
| `ARLabSetup.KiemTraAR` | **ARLAB_KIEMTRA_AR OK** | XR chỉ nạp khi vào màn AR, gỡ hẳn khi thoát |
| `ARLabSetup.KiemTraGocNhin` | **ARLAB_GOCNHIN OK** | Chuyển 5 góc nhìn chính xác |
| `ARLabSetup.KiemTraVideo5` | **ARLAB_VIDEO5 OK** | Tương thích 100% chế độ YouTube 5 link |
| `ARLabSetup.ChupGiaoDien` | **ARLAB_CHUP xong 0** | Đã xem bằng mắt `18-chup-thu-vien.png`, `23-chup-{boyle,ostet}-{3d,tuong-tac}.png` và `18-chup-chi-tiet.png` |
| Build Android (`ARLabSetup.SetupAndBuild`) | **Succeeded (`loi 0`)** | `work/build/ARLab.apk` · **48,22 MB** · `versionCode='6'` · `versionName='0.5.0'` · `minSdkVersion='26'` · ARCore required · ký khoá phát hành (`SHA-256: c81c635e…6e49d2`) |

> **Ghi chú về `git push`:** 2 gói `boyle` và `ostet` vẫn giữ `"status": "draft"` và **không** có `"publish": true`. Khi push lên nhánh `main`, workflow `.github/workflows/phat-hanh.yml` chạy `--kiem-tra` và chủ động dừng trước bước deploy Firebase Hosting, nên máy chủ đang phục vụ học sinh giữ nguyên hoàn toàn.

---

## 6. Việc còn lại & điểm dừng ⏸ chờ thầy quyết định

1. **Cài thử APK v0.5.0 trên điện thoại** (`work/build/ARLab.apk`, cài đè được bản 0.4.1 vì ký cùng khoá phát hành): thử chế độ **Theo video**, **Tương tác AR** và **Ghép AR** ở cả Xem 3D và AR.
2. **Đo kích thước thật của 2 bộ thí nghiệm:** chiều dài/rộng/cao thực tế vỏ bệ Boyle & nguồn KHST Oersted; đặc biệt xác nhận **bán kính cuộn dây $R$** và **số vòng cắm $N$** của la bàn tang Oersted để cập nhật `B₀` tuyệt đối.
3. **Quyết định ⏸ phát hành:** khi đã ưng ý, xác nhận thêm `"publish": true` (hoặc chuyển `status`) cho `boyle`, `ostet`, và chạy `tools/phat_hanh_app.ps1` nếu muốn phát hành APK v0.5.0 lên GitHub Releases + `tools/app.json`.
