# AR Experiment — Nhật ký tiến trình

Mọi agent cập nhật file này khi mở và đóng phiên (xem `AGENTS.md`). Chỉ thêm, không xoá mục cũ. Mục mới nhất của nhật ký nằm trên cùng.

## Đang làm

| Agent | Việc | Thư mục đang ghi | Từ |
|---|---|---|---|

## Tiếp

1. **Thầy:** cài lại `work/build/ARLab.apk` (15/11 22:22, 40,6 MB); xem chất liệu đế và cột dẫn dưới ánh sáng thật; báo lại chỗ còn "giả".
2. **Thầy:** đo đèn (đường kính đáy đế, chiều cao tới đỉnh dây đỡ) và thấu kính (đường kính đĩa đen, đường kính phần kính, chiều cao đế).
3. **Thầy:** góp ý mockup app v0.2 trên canvas Design "AR Lab — Mockup giao diện app" (5 màn hình; màn 5 kéo được thanh trượt).
4. **Thầy:** thử APK v0.2 bước 3 trên điện thoại (thanh công cụ AR, tách rời thấu kính, nhìn qua kính, Chụp, bóng đổ); trả lời 2 câu hỏi ở mục 6 phiếu app v0.2. Cowork đóng phiếu sau khi thầy thử.
5. **Thầy quyết định ⏸:** thêm thông số quang học (f, n) và lớp phủ tia sáng vào định dạng gói (đổi schema).
6. **Cowork / Claude Code:** chạy lại 2 script Blender với số đo thật; build lại APK.
7. **Thầy + Cowork:** quay thử rơi tự do bằng 1 điện thoại, chép vào `02_Video_Goc/roi-tu-do/<ngày>_1/` kèm `ghi-chu.md`; Cowork viết `docs/specs/roi-tu-do.md`.
8. **Claude Code:** viết `pipeline/` cho 1 máy quay theo spec (GĐ 2).
9. **Thầy:** cài ffmpeg và `pip install scipy pandas` (GĐ 2).
10. **Thầy quyết định ⏸:** repo công khai hay riêng tư. (Firebase: đã chọn dự án mới `arlab-thi-nghiem`, 29/11.)
11. **Thầy:** tải 5 video thử `work/video-5-goc-thu/AR-Lab_test-dong-bo_*.mp4` (Claude Code dựng lại 29/11; trang `phat5goc.html` đã viết lại trong `tools/video-5-goc/`) lên YouTube (Không công khai, cho nhúng). Trang phát đã đặt trên `https://arlab-thi-nghiem.web.app/phat5goc.html`.
12. **Thầy:** cài `work/build/ARLab.apk` (29/11, bản v0.3 phần A, 35,6 MB). Trên SOG06, đi một vòng 360° quanh đèn sợi đốt: chip "Đang nhìn" phải đổi Trước → Trái → Sau → Phải và mô hình đứng yên. Thử thêm Dời chỗ, Xoay tay, chạm ngắn khi đi vòng; quan sát chip đỏ "Mất định vị" khi đi qua chỗ bàn trơn. Ghi kết quả vào mục 6 phiếu v0.3.
13. **Thầy:** (APK hiện tại là v0.4.0, xem mục 14.) Mở thí nghiệm → **Video 5 góc** → dán 5 link → Lưu. Thử ở Xem 3D (kéo xoay) và AR (đi vòng): video phải đổi theo góc, đồng hồ trên hình không về 0. Báo lại: có lỗi 153 không, máy có giật / nóng không. Ghi vào mục 6 phiếu v0.3b.
14. **Thầy:** cài `work/build/ARLab.apk` v0.4.0 (29/11 11:15; bản trên máy lúc 11:02 chưa có dòng nguồn danh mục ở màn Thông tin) rồi thử GĐ 5 theo báo cáo `2026-11-29-van-hanh-lien-tuc-sau-firebase.md` mục 5a:
    - Bật **4G, tắt wifi**, mở app: thẻ "Gói thử phát hành" có nhãn **Mới**; mở được.
    - Báo Claude Code để nâng gói thử lên 0.0.2. Mở lại app (không cài lại): nhãn **Bản cập nhật**.
    - Bật chế độ máy bay: dòng "Không kết nối được máy chủ — đang dùng bản lưu trong máy", mở được các gói đã tải.
    - Màn AR → **Thông tin**: dòng cuối có phiên bản app, nguồn danh mục, thời điểm cập nhật.
    - Sau khi thử xong: đồng ý gỡ gói thử `thu-phat-hanh` khỏi máy chủ ⏸.
15. **Thầy:** cất bản sao thứ 2 của `D:\Khoa-ky\AR-Lab\arlab-release.jks` (USB / trình quản lí mật khẩu) và lưu mật khẩu. Máy khác đang có bản thử 0.3 / 0.4.0 phải gỡ một lần rồi cài từ `https://arlab-thi-nghiem.web.app/app/`.
16. **Xong:** phiếu vận hành không phụ thuộc PC (A, B, C) ngày 29/11. Còn thầy tự thử: gửi nhật ký qua Zalo thật, Video 5 góc với 5 link thật.
17. **Thầy:** SOG06 đã có APK 15:41 (Claude Code đã thử tự động, xem nhật ký 29/11 15:45). Còn tự thử: gửi nhật ký qua Zalo thật; Video 5 góc với 5 link thật. Gói thử `thu-phat-hanh` đã gỡ khỏi repo và máy chủ (29/11 15:55, thầy đồng ý).
18. **Thầy:** cài thử `work/build/ARLab.apk` v0.5.0 (mã 6, 48,22 MB, ký cùng khoá phát hành) để thử 2 thí nghiệm Boyle & Oersted (Theo video / Tương tác AR / Ghép AR).
19. **Thầy:** đo kích thước thật 2 bộ thí nghiệm và xác nhận bán kính $R$, số vòng $N$ cuộn dây la bàn tang Oersted để chốt giá trị $B_0$ tuyệt đối.
20. **Thầy quyết định ⏸:** duyệt thêm `"publish": true` cho `experiments/boyle` và `experiments/ostet` để đưa lên Firebase Hosting, và quyết định phát hành app v0.5.0 (`tools/phat_hanh_app.ps1`).
21. **Thầy:** pull nhánh `claude/video-de-len-3d-cap-nhat-trong-app` (hoặc `main` sau khi gộp PR), build v0.5.1 (mã 7) trên PC ở nhà, mở Boyle / Oersted → Ghép AR, nhìn từ trên xuống: video phải nằm trên mô hình 3D. Thử 3 nút "Video đè lên 3D / Ẩn mô hình 3D / 3D che video". Chạy EditMode test (thêm 2 test mới). Phát hành bằng `tools/phat_hanh_app.ps1` rồi thử nút **Cập nhật** từ bản 0.5.0 / 0.4.1 cũ: tải trong app → Android hỏi cài → cài đè.

22. **Thầy:** (bổ sung mục 21) đã biên dịch, test và build xong trên HOANGLINH-PC 05/12 (xem nhật ký 15:50). Còn tự thử trên điện thoại: cài `work/build/ARLab.apk` 0.5.1; Ghép AR nhìn từ trên xuống với 3 nút. Nút **Cập nhật** trong app chỉ thử được khi máy đã có 0.5.1 và có bản mới hơn trên máy chủ.

23. **Thầy:** cài `work/build/ARLab.apk` (05/12 17:02, 0.5.1 mã 7, 48,3 MB, khoá phát hành). Thử: (a) mở Boyle → khung video góc tắt sẵn, bấm **Video** mới hiện; (b) Ghép AR, đứng ở trụ cam của từng góc: video che khít dụng cụ; lệch thì kéo **Chỉnh khớp** rồi bấm "Chép thông số" gửi lại; (c) mô hình Boyle mới đặt chéo (bơm +28°, giá −32°) — gói 0.1.1 đã đóng trong APK này.

24. **Thầy:** pull nhánh `claude/video-truoc-sau-mo-hinh-3d` (gồm cả PR #1), biên dịch, chạy EditMode test, build. Mở Boyle / Oersted → **Ghép AR**: thanh công cụ có thêm nút **Video: trước 3D** (chỉ hiện khi Ghép AR bật); chạm để đổi **Video: sau 3D** rồi đứng ở trụ cam của từng góc: mô hình 3D phải nằm trước video, chồng lên dụng cụ thật trong video. Góc Trên: video nằm dưới đáy mô hình. Trong bảng Ghép AR có hàng 3 nút Video trước 3D / Video sau 3D / Ẩn 3D.

## Nhật ký

### 2026-12-10 (11:30) — Ghép AR: nút đổi màn chiếu video ra trước / ra sau mô hình 3D (Claude Code, web)

Thầy Linh: có lúc đặt video **trước** mô hình hợp lí (học sinh xem kĩ chi tiết video), có lúc đặt **sau** hợp lí (lồng mô hình 3D vào thí nghiệm thật) → cần nút chọn.

- Phát hiện: từ 05/12 màn chiếu luôn đặt ngay **trước** mặt gần của vật, nên chế độ cũ "3D che video" (`sau`, chỉ đổi ZTest) thực tế vẫn che mô hình khi đứng ở máy quay.
- `KhopMayQuay.KhoangCachSauVat` (mới): màn chiếu lùi ra ngay sau mặt xa của vật trên cùng trục ngắm (góc Trên: ngay dưới đáy vật), kích thước vẫn theo góc ống kính → đứng ở máy quay thì video phủ đúng khung như cũ, chỉ khác mô hình 3D nằm trước video.
- `CheDoVideoGhep`: giữ 3 mã cũ cho `app.json` (`tren` = video trước 3D, mặc định; `sau` = video sau 3D; `an3D` = ẩn 3D). Thêm `ManChieuSauVat`, `DoiTruocSau`, nhãn mới, một dòng giải thích dưới hàng nút.
- `MoPhongThiNghiem`: chế độ `sau` dùng khoảng cách sau vật; đổi chế độ là dời màn chiếu ngay. Bảng Ghép AR: "Vị trí màn chiếu video" — Video trước 3D | Video sau 3D | Ẩn 3D.
- Nút nhanh **Video: trước 3D / sau 3D** trên thanh công cụ AR (`nutViTriVideo`) và hàng nút Xem 3D (`nutViTriVideo3D`), chỉ hiện khi Ghép AR bật; hàng nút Xem 3D xuống dòng khi chật.
- Test EditMode `CheDoVideoGhepAR`, `KhopMayQuayManChieu` thêm kiểm tra vị trí sau vật và nút đổi.
- App vẫn 0.5.1 (mã 7) vì 0.5.1 chưa phát hành.

Kiểm tra: phiên web, **không có Unity** → chưa biên dịch, chưa chạy test, chưa build. Chưa chạy `sync_vault.py` (vault ở máy nhà).

### 2026-12-05 (17:10, kiểm trên PC) — Vòng 2 PR #1: biên dịch, sửa lỗi giao diện, dựng lại Boyle, build (Claude Code)

HOANGLINH-PC, Unity 6000.6.9f1 batchmode, nhánh `claude/video-de-len-3d-cap-nhat-trong-app` (9361e76 + c6a3498).

- Biên dịch không lỗi. Test EditMode **51/51** đạt (có `KhopMayQuayManChieu`). `KiemTra`, `KiemTraAR`, `KiemTraVideo5`, `ChupGiaoDien` đều OK.
- `KiemTraVideo5` hỏng 3 mục vì giả định khung video tự mở → sửa kiểm tra: phải tắt sẵn, bấm Video (`lop.BatTat()`) rồi mới kiểm. Không bật lại tự mở.
- Sửa **màn chiếu Ghép AR chỉ 2 × 1 cm** (ảnh chụp không thấy màn chiếu): hộp bao vật tính cả mặt nhận bóng `BongDo` nên bán kính vật ≈ khoảng cách máy quay → "cửa sổ" co về 0. Nay bỏ `BongDo`, máy quay ảo cách tâm ≥ 1,8 bán kính vật → màn chiếu 35 × 20 cm (Trước), 47 × 26 cm (Trên).
- Sửa **bảng Thí nghiệm tràn / đè dòng**: theme `ARLab.tss` không kèm kiểu mặc định của ScrollView nên khung không cắt và nội dung không cao theo nội dung. Thêm `overflow: hidden` cho viewport, `flex-shrink: 0` cho content và các khối; hàng nút xuống dòng khi chật.
- Khung video góc: rộng 70 %, chip 28 px, khung nhỏ bỏ dòng trạng thái; khi khung mở thì ẩn hàng nút Video / Thí nghiệm / Ghép AR (khung đè lên hàng này; tắt bằng Đóng).
- `ChupGiaoDien` chụp thêm `23-chup-<gói>-video-goc.png`, `-ghep-truoc.png` (yaw 180 = Trước), `-ghep-tren.png`.
- Boyle: dựng lại `scene.glb` bằng Blender (`--params work/phan-tich/boyle/ket_qua_boyle.json`), 8 472 tam giác. So ảnh `tren.png` với khung TREN video giây 2: cả hai cụm chéo cùng chiều video → giữ **bơm +28°, giá −32°**. `experiment.json` 0.1.0 → **0.1.1** (vẫn draft, không publish).
- Build: Succeeded, ký khoá phát hành, `work/build/ARLab.apk` 48,3 MB; `aapt`: 0.5.1 / 7, có `REQUEST_INSTALL_PACKAGES`.
- Ảnh ở Xem 3D: camera xem không đứng đúng chỗ máy quay ảo nên chưa trùng khít; trên điện thoại phải đứng ở trụ cam (cam đậm) hoặc kéo Chỉnh khớp.
- Chưa phát hành, chưa gộp PR.

### 2026-12-05 (17:10) — Sửa 3 điểm sau khi thầy thử 0.5.1 (Claude Code, web)

Thầy thử 0.5.1 trên điện thoại: (1) khung video nhỏ bật sẵn, nhỏ và xấu; (2) màn chiếu Ghép AR vẫn nằm sau vật — muốn đứng đúng góc thì video chồng khít lên dụng cụ 3D; (3) góc đặt dụng cụ / thao tác chưa khớp 100% với video.

- (1) `LopVideo.cs`: khung video nhỏ mặc định **tắt**, video lưới vẫn nạp sẵn cho Ghép AR (không bị dừng khi tắt khung nhờ `GiuVideoChay`). Nút **Video** mới ở hàng nút màn Xem 3D. Khung làm lại: rộng gần hết màn, video cao 190 px, nút to 32 px; thay kí tự "❚❚ ▶ ✕" (font không có, hiện ô trống) bằng chữ "Dừng / Phát / Đóng".
- (2) `KhopMayQuay.cs` (mới) + `MoPhongThiNghiem.cs`: màn chiếu thành "cửa sổ" của máy quay — đặt ngay trước mặt gần của vật trên trục ngắm, vuông góc trục ngắm, rộng = 2·k·tan(FOV/2), 16:9; đặc 100% theo mặc định. Đứng đúng chỗ máy quay thì vật trong video phủ đúng lên mô hình.
- (3) Bảng Ghép AR có **Chỉnh khớp** cho từng góc: Xa/gần, Cao/thấp, Xoay quanh vật, Góc ống kính; lưu trong máy theo gói; nút "Chép thông số" chép JSON để gửi lại. Khớp 100% cần vị trí thật của 5 máy quay lúc quay (chưa có trong gói; thêm vào gói là đổi định dạng ⏸).
- Test EditMode thêm `KhopMayQuayManChieu`.

- Bố trí Boyle chưa khớp video (bánh đà và giá 2 cột nước đặt chéo): đo từ khung "Trên" của `video_5goc.mp4` (giây 2) → cụm bơm xoay +28°, giá ống + áp kế xoay −32° quanh trục đứng (nhìn từ trên, dương = ngược kim đồng hồ). `pipeline/4_dung_3d/boyle_blender.py` thêm `--xoay-bom`, `--xoay-gia` (mặc định 28 / −32); ống nối tính theo bố trí mới nên không đứt. Cần dựng lại `scene.glb` bằng Blender và tăng phiên bản gói lên 0.1.1 — gói tải về, không cần cài lại app.
- Phát hiện: màn chiếu góc "Trên" bị quay 180° (cả bản cũ): mép dưới khung Trên là phía người đứng trước. Đã sửa hướng trong `KhopMayQuay.TuThe`.
Kiểm tra: chưa biên dịch (phiên web) → chuyển cho phiên trên PC nhà build và chụp giao diện.

### 2026-12-05 (15:50) — Kiểm PR #1 trên PC: biên dịch, test, build 0.5.1 (Claude Code)

Nhánh `claude/video-de-len-3d-cap-nhat-trong-app`, Unity 6000.6.9f1 batchmode trên HOANGLINH-PC.

- Biên dịch: không lỗi. Không phải sửa mã.
- Test EditMode: 50/50 đạt, gồm `CheDoVideoGhepAR` và `CapNhatTrongApp`.
- `KiemTra` OK (5 gói), `KiemTraAR` OK (2 lượt nạp / gỡ XR), `ChupGiaoDien` xong 0 (ảnh `work/logs/18-chup-*.png`; lệnh chưa chụp bảng Ghép AR).
- `SetupAndBuild`: Succeeded, 0 lỗi, ký khoá phát hành → `work/build/ARLab.apk` 48,2 MB. `aapt`: `versionName 0.5.1`, `versionCode 7`, có `android.permission.REQUEST_INSTALL_PACKAGES`.
- Thiết lập dựng lại `ARLab.unity`, `KhungAR.prefab`, `ProjectSettings.asset` chỉ đổi ID ngẫu nhiên / xuống dòng → đã hoàn tác, không commit.
- Chưa phát hành, chưa gộp PR.

### 2026-12-05 (11:20) — Video Ghép AR đè lên mô hình 3D; cập nhật app ngay trong app (Claude Code, web)

Góp ý của thầy hướng dẫn (02 và 05/12): ở Ghép AR, mô hình 3D che màn chiếu video, nhìn từ trên xuống rất khó xem video.

- Nguyên nhân: màn chiếu dùng shader `ARLab/CatO5Goc` có ZTest theo chiều sâu; góc "Trên" đặt màn chiếu nằm sát mặt bàn (y = 4 mm) dưới mô hình, các góc khác đặt sau mô hình → mô hình đặc vẽ đè lên.
- `CatO5Goc.shader`: thêm thuộc tính `_ZTest` (mặc định LessEqual, giữ nguyên cho bước cắt ô ra RenderTexture).
- `CheDoVideoGhep.cs` (mới) + `MoPhongThiNghiem.cs`: 3 chế độ `tren` (ZTest Always, hàng đợi 3100 — video luôn vẽ đè lên 3D, mặc định), `an3D` (tạm tắt renderer của mô hình khi Ghép AR, chỉ bật lại đúng những cái đã tắt), `sau` (như cũ). Bảng Ghép AR có hàng 3 nút; lựa chọn lưu trong máy.
- Cài đặt từ xa: `videoGhepAR` trong `tools/app.json` đổi mặc định cho mọi máy, không cần cài lại app (`BanApp.ThongTin`, `AppARLab.KiemBanMoi`). Ghi trong `firebase/README.md`.
- Cập nhật trong app: `CapNhatApp.cs` (mới) — nút dải "Có bản mới" đổi thành **Cập nhật**: tải APK bằng DownloadManager vào thư mục riêng của app, hiện tiến độ MB/%, xong mở trình cài Android; chưa có quyền "cài ứng dụng không rõ nguồn" thì mở trang bật quyền, quay lại bấm **Cài**. Lỗi bất kì → mở trình duyệt như cũ. `Editor/QuyenCaiApp.cs` (mới) thêm `REQUEST_INSTALL_PACKAGES` vào manifest lúc build.
- App 0.5.1, mã 7.
- Test EditMode thêm `CheDoVideoGhepAR`, `CapNhatTrongApp`.

Kiểm tra: phiên chạy trên web, **không có Unity** → chưa biên dịch, chưa chạy test, chưa build APK. Cần thầy build và thử trên PC ở nhà (Tiếp 21). Chưa chạy `sync_vault.py` (vault ở máy nhà).

Ghi chú: Google Play In-App Updates chỉ dùng được khi app phát hành trên CH Play; app đang phát hành qua GitHub Release nên dùng cách tải + mở trình cài. Mã C# vẫn không tải từ xa được: đổi hành vi app vẫn cần APK mới, nhưng giờ cập nhật bằng 1 nút trong app.

### 2026-12-02 (06:58) — Triển khai 2 thí nghiệm Boyle & Oersted: 3D, phân tích vật lí, AR & ghép video 5 góc (Antigravity)

Từ video gốc 5 góc trong kho OneDrive (`02_Video_Goc/{Boyle,Ostet}`, giữ nguyên chỉ đọc):

- **Đồng bộ 5 góc (`pipeline/2_dong_bo/dong_bo_5_goc.py`):** đồng bộ âm thanh GCC-PHAT + kiểm loé đèn, xuất lưới 3×2 `video_5goc.mp4` (1536×576 @ 30 fps CFR): Boyle 25,0 s (5,86 MB, lệch cực đại 0,81 ms), Oersted 31,5 s (5,98 MB, lệch cực đại 0,38 ms).
- **Phân tích vật lí (`pipeline/3_theo_doi/phan_tich_{boyle,ostet}.py`):**
  - Boyle: $p_{\text{abs}}(h_{\text{khí}} + h_{\text{chết}}) = 2425{,}7 \pm 91{,}0\ \text{kPa}\cdot\text{cm}$ ($R^2 = 0{,}9481$, $\text{RMSE}_p = 4{,}76\ \text{kPa}$, 3 bậc $103{,}0 \to 133{,}2 \to 160{,}9\ \text{kPa}$, $h_{\text{chết}} = 0{,}5\ \text{cm}$).
  - Oersted: ECC + dò kim đỏ / hồ sơ 1D + Viterbi + đọc LED 2 tầng NCC (14/14 mốc $I$ khớp đúng), $\alpha = \arctan(kI)$ với $k = 23{,}6 \pm 2{,}39\ \text{A}^{-1}$, $I_{45^\circ} = 0{,}0424 \pm 0{,}0043\ \text{A}$, $R^2_\alpha = 0{,}811$ (bù trễ $\tau = 0{,}233\ \text{s}$ được $R^2 = 0{,}8418$), ước lượng $B_0 \approx 56{,}0 \pm 5{,}7\ \mu\text{T}$ (tạm dùng $R = 0{,}095\ \text{m}$, $N = 200$ vòng, chờ thầy đo thật).
- **Mô hình 3D & Đóng gói (`pipeline/4_dung_3d/`, `pipeline/6_dong_goi/`):** `experiments/boyle/model/scene.glb` (643 KB, 27 renderer) và `experiments/ostet/model/scene.glb` (705 KB, 36 renderer) kèm pivot động; đóng gói bản nháp `status: "draft"` (không gắn `"publish": true`) kèm `tracks/*_thuc_nghiem.csv` và `media/video_5goc.mp4`.
- **Unity `AR Lab` v0.5.0 (mã 6):** bổ sung `VatLyThiNghiem.cs`, `DocQuyDao.cs`, `TrinhPhatVideoLuoi.cs` + `CatO5Goc.shader` (phát lưới 5 góc 0 ms, giữ 100% tương thích YouTube 5 link), `MoPhongThiNghiem.cs` (chế độ Theo video / Tương tác AR / Ghép AR 5 trụ camera + màn chiếu 3D).
- **Kiểm chứng & Build:** `unittest` 10/10; EditMode 48/48; `KiemTra`, `KiemTraAR`, `KiemTraGocNhin`, `KiemTraVideo5`, `ChupGiaoDien` đều đạt và đã xem bằng mắt ảnh chụp (đã sửa lỗi format số `"0.1"`/`"0.2"`, nền bảng đè chữ, CSS cuộn `ScrollView` và thanh trượt); build APK cục bộ `work/build/ARLab.apk` v0.5.0 (48,22 MB, `loi 0`, ký khoá phát hành `c81c635e…6e49d2`). Báo cáo: `docs/reports/2026-12-01-boyle-ostet-3d-vat-ly-dong-bo.md`.
- **Đẩy Git an toàn:** commit gọn theo khu vực và `git push origin main` theo yêu cầu thầy; vì 2 gói mới ở trạng thái `draft` chưa có `"publish": true` nên GitHub Actions chủ động dừng trước bước deploy Firebase Hosting.

### 2026-11-29 (16:40) — Phát hành app 0.4.1, cài lên SOG06 (Claude Code)

Thầy: "Phát hành và cài".

- `tools/phat_hanh_app.ps1`: build ký khoá phát hành, kiểm `apksigner` / `aapt`, GitHub Release `app-v0.4.1` (34,1 MB), sửa `tools/app.json` (mã 5). Push → workflow đưa `app.json` lên máy chủ. Link `releases/latest/download/ARLab.apk` tải về đúng tệp (so mã băm).
- SOG06: app 0.4.0 hiện "Có bản 0.4.1 (…) — Tải về"; bấm mở đúng link GitHub (đã đóng bảng chọn trình duyệt, không tải). Video 5 góc của 2 gói chưa có link nên không cần chép cấu hình.
- Gỡ 0.4.0 (ký debug), cài tệp tải từ Release: 0.4.1 (mã 5) chạy, 3 gói từ máy chủ, không còn dải báo. Cài đè bản build lần 1 (khác mã băm, cùng khoá): thành công, nhật ký và danh mục đã lưu còn nguyên.

Phiếu 07 đạt đủ tiêu chí A, B; C còn gửi Zalo thật (thầy).

### 2026-11-29 (16:45) — Khoá ký phát hành, bản 0.4.1, trang /app/ (Claude Code)

Phiếu 07 phần B, thầy: "Tạo khoá ngay".

- Khoá `D:\Khoa-ky\AR-Lab\arlab-release.jks` (PKCS12, alias `arlab`, RSA 4096, 10 000 ngày). Không để OneDrive vì quy tắc chung của thầy cấm đưa khoá vào OneDrive. Vân tay SHA-256 `c81c635e…6e49d2` (đủ trong `unity/README.md`).
- Ô hỏi mật khẩu của `keytool` không nhận phím trong Terminal của app: thầy đặt mật khẩu bằng `tools/dat_mat_khau_ky.ps1` (biến môi trường tài khoản Windows), `tools/tao_khoa_ky.ps1` đọc biến đó, không ai thấy mật khẩu. Build đọc thêm biến của tài khoản Windows nên không cần mở lại Unity.
- App 0.4.1 (mã 5), build ký khoá phát hành: `apksigner` Verifies (v2), chứng chỉ `CN=AR Lab…`; ARCore `required`, minSdk 26; 34,1 MB.
- Trang `https://arlab-thi-nghiem.web.app/app/` (nguồn `firebase/app/`, không lưu đệm): nút tải, QR tới `releases/latest/download/ARLab.apk` (đã giải mã lại đúng), 3 bước cài, lưu ý gỡ bản thử. `tools/app.json` trỏ link đó.
- `tools/phat_hanh_app.ps1`: build → từ chối nếu ký debug / sai phiên bản → `gh release create app-v<bản>` → sửa `tools/app.json`. Chạy thử `-KhongPhatHanh` đạt.

Chưa làm (⏸ thầy): tạo Release công khai (link trên trang /app/ còn 404 tới khi có Release); cài 0.4.1 lên SOG06 phải gỡ bản 0.4.0 ký debug trước.

### 2026-11-29 (16:10) — Tự phát hành gói bằng GitHub Actions (Claude Code)

Thầy chạy `firebase init hosting:github` trong `firebase/`: secret `FIREBASE_SERVICE_ACCOUNT_ARLAB_THI_NGHIEM` (tài khoản dịch vụ chỉ có quyền Hosting admin).

- `.github/workflows/phat-hanh.yml`: push `main` có đổi `experiments/**`, `tools/phat_hanh_goi.py`, `tools/video-5-goc/**`, `tools/app.json`, `firebase/firebase.json` (hoặc bấm Run workflow) → test → `--kiem-tra` → deploy live. Có `concurrency` để hai lần push không deploy chồng nhau.
- `firebase-hosting-pull-request.yml` (CLI sinh): giữ, thêm bước dựng gói, `entryPoint: firebase`, xem trước hết hạn 7 ngày. Bỏ thay đổi định dạng CLI ghi vào `firebase.json` (nội dung y hệt).
- Sửa: `updatedAt` của danh mục ghi theo giờ máy, trên Actions thành giờ UTC (app hiện "cập nhật 08:59" thay vì 15:59). Nay luôn ghi giờ Việt Nam.
- Kiểm theo tiêu chí phần A: lần chạy đầu xanh, `catalog.json` đổi; gói cố ý thiếu `version` → đỏ, in "LỖI thu-loi: thiếu trường version", máy chủ giữ nguyên (so md5 trước/sau), gỡ gói sai → xanh; commit này chỉ sửa tài liệu → không chạy. Log Actions không có khoá.
- Gói thử `thu-phat-hanh` đã gỡ (thầy đồng ý), máy chủ còn 3 gói.

Chưa thử: app trên SOG06 thấy "Bản cập nhật" qua đường Actions (đã thử qua deploy tay lúc 15:35; gói thử đã gỡ).

### 2026-11-29 (15:45) — Thử APK 0.4.0 trên SOG06 qua adb (Claude Code)

Thầy cắm máy, bảo "triển khai tự động". Claude Code điều khiển SOG06 bằng adb (trước mỗi lần chạm kiểm màn hình đang là AR Lab; không gửi gì qua Zalo).

- Cài APK, app đọc danh mục từ máy chủ (4 gói).
- Nhãn **Mới**: không thử được trên máy vì `thu-phat-hanh` 0.0.1 nằm sẵn trong APK (build chép mọi gói trong `experiments/`), app coi là đã có. Ca "Mới" vẫn có ở `KiemTraTaiGoi` trong Editor.
- Nâng `thu-phat-hanh` lên 0.0.2 (`"publish": true`), `phat_hanh_goi.py --trien-khai` đạt; mở lại app: thẻ hiện **Bản cập nhật**.
- Tab Đã tải: "1 thí nghiệm chưa tải, tổng 1,1 MB" → Tải tất cả → `goi/thu-phat-hanh/0.0.2/` có `scene.glb` đúng 1 064 244 byte như bản gốc.
- Chế độ máy bay (tắt cả wifi, 4G): app báo "Không kết nối được máy chủ — đang dùng bản lưu trong máy", log `nguon bản lưu trong máy`; mở được cả 3 gói có mô hình. Đã bật lại mạng.
- Gửi nhật ký: tạo `Tải xuống/AR Lab/ARLab-nhatky-*.txt`, mở bảng chia sẻ (đã đóng, không gửi). Tệp đủ thông tin máy, danh mục, log; tiếng Việt đúng.
- Sửa 2 lỗi tìm ra: tệp nhật ký **không có BOM** dù phiếu ghi có (`GetBytes` không tự thêm BOM; thêm test); tên gói 2 dòng đè lên dòng "Lớp 9 · …" ở bảng chi tiết (`.bang-chi-tiet > Label { flex-shrink: 0 }`). Test EditMode 36/36, build 0 lỗi (APK 15:41, 37,0 MB, ký debug), cài lại: cả 2 lỗi đã hết trên máy.

Chưa thử: gửi thật qua Zalo, Video 5 góc với 5 link thật (cần thầy). Gói thử 0.0.2 còn trên máy chủ, chờ thầy đồng ý gỡ.

### 2026-11-29 (11:45) — Vận hành không phụ thuộc PC: phần C, phần không cần khoá của A và B (Claude Code)

Theo phiếu `docs/handoff/2026-11-29-van-hanh-khong-phu-thuoc-may-pc.md` (thầy: "làm nốt").

Đã làm:

- **C:** tab Đã tải có Tải tất cả (dung lượng, tiến trình), Xoá bộ nhớ đệm (hỏi lại), Gửi nhật ký. Log ra tệp xoay vòng 1 MB. Tệp nhật ký có thông tin máy, ARCore, nguồn danh mục, `baoCao()` video, 500 dòng log; Android 10+ ghi qua MediaStore rồi mở bảng chia sẻ.
- **A:** `phat_hanh_goi.py --kiem-tra` cùng các quy tắc từ chối (tệp > 20 MB, bản nháp mới chưa `"publish": true`, mất mạng thì dừng) và 10 test.
- **B:** build ký bằng khoá phát hành nếu có `keystore` + 2 biến môi trường, không có thì ký debug và cảnh báo to. Có `app.json` trên máy chủ; app hiện dải "Có bản mới".
- Sửa lỗi phần tử con của danh sách cuộn bị co (chữ thẻ chồng nhau).

Kiểm tra: test EditMode 36/36, `unittest` 10/10. Các bài kiểm Editor đều đạt; ảnh ở `work/logs/22-chup-*.png`. Build 0 lỗi, APK 37,0 MB, ký debug. `app.json` đã lên máy chủ.

Chưa làm (chờ thầy ⏸): workflow GitHub Actions (cần secret từ `firebase init hosting:github`), tạo khoá ký, trang `/app/` có QR, `phat_hanh_app.ps1` + GitHub Release. Chưa thử trên SOG06 (máy không cắm).

### 2026-11-29 (11:15) — GĐ 5: Firebase `arlab-thi-nghiem`, app tải gói không cần cài lại (Claude Code)

Thầy chọn Firebase Hosting, dự án mới (29/11).

Đã làm:

- Tạo dự án Firebase `arlab-thi-nghiem` ("AR Lab", gói Spark). Tạo `firebase/firebase.json`: `catalog.json` và `phat5goc.html` không lưu đệm; thư mục `<mã>/<phiên bản>/` lưu đệm 1 năm. Thêm `.firebaserc`.
- `tools/phat_hanh_goi.py`: kiểm gói, dựng `firebase/public/` (không vào git), `--trien-khai` thì deploy rồi tải lại để đối chiếu. Dừng khi phiên bản đã phát hành mà nội dung khác.
- Đã phát hành 4 gói (3 gói thật và gói thử `thu-phat-hanh` 0.0.1) cùng trang phát video. `cau-hinh-video.json` trỏ tới `https://arlab-thi-nghiem.web.app/phat5goc.html`, hết nguy cơ lỗi 153 do nạp từ tệp nội bộ.
- App (`KhoGoi`):
  - Danh mục lấy từ máy chủ → bản lưu trong máy → bản đóng sẵn trong APK. Tệp gói lấy từ bộ nhớ đệm → APK cùng phiên bản → tải rồi lưu (ghi qua tệp tạm).
  - Nhãn Mới / Bản cập nhật / Cần cập nhật app; tab Đã tải; % tải mô hình; báo khi không có mạng. Màn Thông tin hiện phiên bản app, nguồn và thời điểm danh mục.
  - App 0.4.0 (mã 4).
- Sửa ô nhập link bị đè nhãn khi bàn phím hiện (thầy gửi ảnh từ SOG06).

Kiểm tra:

- `KiemTraTaiGoi`: `ARLAB_TAIGOI OK`. Máy chủ giả: máy mới tải về; phát hành thêm gói thì thấy và mở được, không build lại; tăng phiên bản thì có nhãn Bản cập nhật; gói cần app mới thì báo; mất mạng thì dùng bản lưu. Máy chủ Firebase thật: tải đủ, gói thử có nhãn Mới.
- Test EditMode 34/34. `KiemTra`, `KiemTraAR`, `KiemTraGocNhin`, `KiemTraVideo5`, `ChupGiaoDien` đạt.
- Build 0 lỗi, APK 35,7 MB, v0.4.0. `aapt`: ARCore `required`, không có depth, minSdk 26.
- Trên SOG06 (bản 11:02, wifi): log "ARLAB goi: 3 goi, nguon máy chủ". Sau đó điện thoại ngắt kết nối USB, nên chưa thử nhãn Mới / Cập nhật, 4G và chế độ máy bay trên máy (mục Tiếp 14).

Chưa làm: GitHub Actions, khoá ký, kênh cập nhật app, tải tất cả để dùng ngoại tuyến, gửi nhật ký (phiếu `2026-11-29-van-hanh-khong-phu-thuoc-may-pc.md`).

Rủi ro: gói tải về có vật liệu khác tổ hợp shader của các gói lúc build thì có thể hiện sai màu (biến thể shader glTFast chỉ giữ theo gói lúc build).

### 2026-11-29 (10:50) — App v0.3b: 5 ô link YouTube, lớp video chọn theo góc nhìn (Claude Code)

Làm theo phiếu `docs/handoff/2026-11-29-app-v03b-5-o-link-youtube.md` (thay mục B6 của phiếu v0.3; các mục B1–B5 vẫn giữ). Thầy duyệt 4 điểm ⏸ (29/11): tải plugin `gree/unity-webview`; nếu gặp lỗi 153 thì dừng và báo; dựng lại video thử; nâng phiên bản 0.3.0.

Đã làm:

- Trang `phat5goc.html` và 5 video thử ngày 27/11 không có trên máy. Em viết lại trang trong `tools/video-5-goc/` (API cũ, nhận ô trống, có chế độ tệp MP4 để thử) và dựng lại 5 video thử bằng ffmpeg trong `work/video-5-goc-thu/`.
- Plugin `gree/unity-webview` (zlib), ghim commit `950cfba`.
- Phần app:
  - `LinkYouTube.TachMa`, `KhoVideo5Goc` (PlayerPrefs, chuỗi `ARLAB-V5`, góc thay thế).
  - Màn "Video 5 góc".
  - `LopVideo` (WebView khung nhỏ hoặc toàn màn hình, 5 nút chọn tay, công tắc Tự động); nút Video ở màn AR, nút Video 5 góc ở màn chi tiết.
  - Màn Xem 3D cũng chọn góc theo camera ảo.

Kiểm tra:

- Test EditMode 34/34 đạt.
- `KiemTraVideo5`: `ARLAB_VIDEO5 OK`. Link còn sau khi thoát Play Mode; AR đi 5 góc cho đúng chuỗi lệnh `chonGoc` không lặp; góc thiếu link chiếu góc thay thế; chọn tay đúng; chép/dán cấu hình sang gói khác đúng.
- Trang phát trên Edge với 5 tệp MP4: 37 lần đổi góc, lệch lúc đổi ≤ 21 ms. Đổi sang video lệch 2,5–5 s thì chờ ≤ 138 ms rồi chuyển, lệch còn ≤ 67 ms.
- `ChupGiaoDien`, `KiemTraAR`, `KiemTraGocNhin` vẫn đạt. Ảnh ở `work/logs/20-chup-video5.png` và `18-chup-*-thau-kinh.png`.
- Build 0 lỗi, APK 35,7 MB, v0.3.0. `aapt`: ARCore `required`, không có depth, minSdk 26. Đã cài lên SOG06 qua USB, app mở bình thường.

Phát hiện:

- Lần đầu trang phát chuyển góc khi video còn đang tua (thời điểm đọc được ngay sau lệnh tua là đích tua), và độ trễ tua tự học bị đẩy lên 982 ms khi video bị trình duyệt dừng. Đã sửa cả hai.
- Trình duyệt dừng video khi trang bị ẩn; trang giờ tự phát lại.

Chưa kiểm: phát YouTube thật trên SOG06 (chưa có link), lỗi 153 khi nạp bằng `LoadHTML`, độ lệch và độ nóng máy khi chạy 5 trình phát.

Tiếp: thầy tải video lên YouTube và thử (mục Tiếp 11, 13).

### 2026-11-29 (10:15) — App v0.3 phần A: góc nhìn không bị "reset", vòng phương hướng, chip "Đang nhìn" (Claude Code)

Làm theo phiếu `docs/handoff/2026-11-27-app-v03-goc-nhin-va-video-tham-chieu.md` mục 3.A1–A6, chỉ phần A. Phần B (video, WebView, 5 ô link) chưa làm.

Đã làm:

- Commit riêng 4 tài liệu của Cowork (`24688b6`).
- Chạm ngắn không còn dời mô hình hay quay mặt trước về người xem. Chỉ lần đặt đầu mới quay về người xem; nút **Dời chỗ** giữ nguyên hướng neo. Xoay 1 ngón mặc định tắt, bật bằng nút **Xoay tay**.
- Lớp thuần `GocNhin.cs` (vị trí camera trong hệ mô hình → `truoc|trai|phai|sau|tren` + độ, vùng đệm 10°, góc Trên vào 55° / ra 45°). Dùng được cho camera ảo màn Xem 3D ở phiên sau.
- Vòng phương hướng 4 màu, chữ nằm phẳng trên mặt bàn (shader mới `ARLab/ChuPhang`). Chip "Đang nhìn: … · …°". Chip đỏ khi mất định vị. Dòng phụ ở màn Xem 3D.
- Thầy duyệt 4 điểm (29/11): vòng và chip bám theo mô hình khi Xoay tay; Chú thích bật sẵn khi đặt và ẩn/hiện cả nhãn lẫn vòng; chip góc tách riêng; không có nút Huỷ dời chỗ.

Kiểm tra:

- `unity test` EditMode `GocNhinTests`: 8/8 đạt (`work/logs/19-test-gocnhin.xml`).
- `ARLabSetup.KiemTraGocNhin` (XR Simulation): `ARLAB_GOCNHIN OK`. Chip đúng 5 góc; neo không đổi hướng và vị trí; chạm ngắn và kéo 1 ngón (Xoay tay tắt) không xoay, không dời; dời chỗ lệch 0,00°. **Dấu trái/phải đúng**: dịch camera sang tay trái thì chip báo "Trái · 61°". Ảnh ở `work/logs/19-gocnhin-*.png`.
- `ChupGiaoDien` đạt (khúc xạ vẫn đúng chiều); `KiemTraAR` đạt.
- Build: `ARLAB_BUILD Succeeded`, 0 lỗi, APK 35,6 MB. `aapt`: minSdk 26, ARCore `required`, không có `com.google.ar.core.depth`, không có tệp XR Simulation.

Phát hiện: lần đầu vòng to gấp khoảng 3 lần vì hộp bao tính cả tấm nhận bóng "BongDo"; đã sửa để bỏ tấm này khi đo. AR Foundation 6.6.2 ghi `AssertionException` khi tạo neo thứ hai (lỗi trong gói, chỉ hiện ở Editor, có từ v0.2). Chi tiết ở mục 6 phiếu.

Chưa kiểm: báo mất định vị (Simulation không giả lập được) và đi vòng trên máy thật.

Tiếp: thầy thử APK (mục Tiếp 12); Claude Code làm phiên B theo phiếu v0.3b (mục Tiếp 13).

### 2026-11-29 (09:50) — Phương hướng app tạm 5 video, hướng dài hạn, quy trình + prompt mẫu (Cowork)

Thầy hướng dẫn yêu cầu (29/11): tạm làm app với video thử, **5 ô điền link YouTube**, điền xong thì đi quanh / xoay là đổi video. Thầy Linh đề xuất hướng dài hạn: sửa lỗi chạm làm reset hướng mô hình; dựng lại thông số → 3D + hoạt ảnh, video các góc chạy song song; đứng đúng chỗ máy quay thì chồng video lên vật AR; chuẩn quay có mốc vỗ tay / LED, cùng fps (ưu tiên 120 fps).

Đã làm:

- Chép vào repo báo cáo và phiếu soạn ngày 27/11 trên máy MSI (trước đó chưa có trên máy này): `docs/reports/2026-11-27-phan-hoi-thay-goc-nhin-va-5-video.md`, `docs/handoff/2026-11-27-app-v03-goc-nhin-va-video-tham-chieu.md` (thêm ghi chú: mục B6 được thay bằng phiếu v0.3b).
- Báo cáo mới `docs/reports/2026-11-29-phuong-huong-video-5-goc-va-quy-trinh.md`: app tạm chia 2 phiên (A góc nhìn, B 5 ô link + WebView); đề xuất ghép 5 video thành 1 video lưới để đồng bộ tuyệt đối; cách chồng video đúng chỗ máy quay ("màn chiếu ảo", chỉ cần trùng vị trí); chuẩn quay nhiều máy; lộ trình nhánh video V0–V5; quy trình Cowork ↔ Claude Code; prompt mẫu P0–P5.
- Phiếu mới `docs/handoff/2026-11-29-app-v03b-5-o-link-youtube.md`.

Phát hiện: gói thử `phat5goc.html` + 5 video `AR-Lab_test-dong-bo_*.mp4` (27/11) **không có trên máy** → cần tải lại vào `tools/video-5-goc/`, nếu không Claude Code viết lại theo đặc tả (prompt P2).

Chưa commit (để phiên Claude Code kế tiếp commit cùng).

### 2026-11-16 (03:00) — App v0.2 bước 3/3 xong: thanh công cụ AR, thấu kính 2 cụm, kính khúc xạ, ánh sáng + bóng (Claude Code)

Thầy đổi phạm vi: làm thêm **hiệu ứng quang học khi nhìn qua thấu kính** cùng bước 3 (phiếu ghi hoãn). Lớp phủ tia sáng (màn 5) vẫn để sau.

Đã làm:

- `ManHinhAR`: kéo xoay, chụm phóng, chạm mặt phẳng dời chỗ; thanh công cụ Tỉ lệ 1:1 · Chú thích (nhãn bám bộ phận) · Tách rời (nâng `ThauKinh` 4 cm / 0,4 s; kéo dọc 0–6 cm) · Chụp (vào Thư viện ảnh) · Thông tin; ước lượng ánh sáng ARCore HDR.
- Kính `ARLab/KinhKhucXa`: nhìn qua kính thấy nền phóng / lật theo thấu kính mỏng, k = 1 − D·L / (f·(L + D)); f, n đọc từ `extras` của nút `ThauKinh` trong GLB.
- Bóng `ARLab/BongDo`: mặt phẳng trong suốt dưới mô hình. URP: bật Opaque Texture, bóng 3 m, bóng mềm, **nhận bóng cho vật trong suốt** (renderer Mobile đang tắt — nguyên nhân bóng không hiện lúc đầu).
- Lệnh `ARLabSetup.ChupGiaoDien` chụp giao diện thành PNG + tự kiểm chiều ảnh qua kính bằng tấm hình mẫu (d = 0,1 m cùng chiều; d = 0,6 m ngược chiều).
- Mục 6 phiếu `docs/handoff/2026-11-15-app-v02-giao-dien-va-thau-kinh.md` đã ghi; `unity/README.md` cập nhật.

Kiểm tra: `ARLAB_KIEMTRA OK` (27), `ARLAB_KIEMTRA_AR OK` (33), `ARLAB_CHUP xong 0` + khúc xạ `DUNG` 2 trường hợp (32), `ARLAB_BUILD Succeeded` 0 lỗi, APK 35,6 MB, ARCore `required`, không có `depth` (34). **Chưa thử bản này trên điện thoại** (adb báo unauthorized, chờ thầy bấm cho phép).

### 2026-11-16 (02:35) — Thầy xác nhận app v0.2 (bước 1–2) chạy trên điện thoại (Claude Code)

Thầy mở bản cài lúc 02:30 trên Sony SOG06: giao diện hiện, chạy tốt. Còn chờ bước 3 của phiếu.

### 2026-11-16 (02:30) — Sửa lỗi app v0.2 mở ra màn đen sau logo Unity (Claude Code)

Thầy cài APK bước 2 lên điện thoại (Sony SOG06, Android 14): sau "Made by Unity" màn hình đen.

Tìm nguyên nhân:

- `work/logs/19-logcat-man-den.log` (adb logcat): không có lỗi hay ngoại lệ; app vẫn chạy nhưng không vẽ gì.
- Thêm `ARLabSetup.ChupGiaoDien`: chạy cảnh trong Play Mode, vẽ giao diện vào ảnh PNG và ghi trạng thái phần tử. Lần đầu chạy, `UIDocument.panelSettings` = null; file cảnh lưu `m_PanelSettings: {fileID: 0}`.
- **Nguyên nhân 1:** `BuildScene` nạp PanelSettings trước `EditorSceneManager.NewScene(... Single)`. Mở cảnh mới thì Unity gỡ các asset không được tham chiếu, nên cảnh lưu ra mà không có PanelSettings → UI Toolkit không vẽ. Sửa: nạp asset sau `NewScene`; `BuildScene` báo lỗi nếu cảnh lưu thiếu PanelSettings.
- **Nguyên nhân 2:** theme riêng `ARLab.tss` thiếu quy tắc kéo giãn gốc UIDocument (theme mặc định của Unity vẫn có), nên giao diện cao 0. Sửa: thêm `.unity-ui-document__root` (absolute, giãn 4 cạnh). Thêm căn giữa chữ cho nút, lề cho nội dung thư viện.

Kiểm tra:

- `work/logs/24-chup.log` + ảnh `work/logs/18-chup-thu-vien.png`, `18-chup-chi-tiet.png`: thư viện hiện đủ 3 thẻ có ảnh, phông tiếng Việt đúng; màn chi tiết hiện mô hình đèn, 8 bộ phận, nút AR.
- `work/logs/25-build-sua-man-den.log`: `ARLAB_BUILD Succeeded`, 0 lỗi. Đã cài lên điện thoại bằng `adb install -r` (02:30); chưa thấy thầy mở thử.

Bài học: kiểm tra phải gồm **nhìn thấy giao diện** (ảnh chụp), không chỉ log của lớp nạp gói và XR.

### 2026-11-16 (02:20) — App v0.2 bước 2/3 xong: kiểm tra và build sạch (Claude Code)

Thầy đã đăng nhập lại Unity Hub; Unity chạy nền được.

- Sửa `ARLabSetup.KiemTraAR`: dự án tắt Reload Domain khi vào Play, nên đăng ký trình theo dõi ngay khi gọi lệnh (lượt đầu bị treo trong Play Mode, `work/logs/15-kiemtra-ar.log`, đã dừng).
- `work/logs/16-kiemtra-ar.log`: `ARLAB_KIEMTRA_AR OK` — mở app XR chưa nạp, không có ARSession; vào màn AR: SimulationLoader nạp, `ARSession.state = SessionTracking`, camera xem 3D tắt; rời màn: XR gỡ hẳn, camera xem 3D bật lại; đúng cả 2 lượt.
- Xoá `Library/Bee/Android/Prj/IL2CPP/Gradle`, build sạch: `work/logs/17-build-v02-buoc2.log` — `ARLAB_BUILD Succeeded`, 0 lỗi, 1 phút 37 giây. APK 35,3 MB; `aapt`: 0.2.0 (mã 2), minSdk 26, ARCore `required`, không có `com.google.ar.core.depth`, `SkipPermissionsDialog` = true, không có tệp XR Simulation trong APK.

Chưa thử:

- Trên điện thoại: quyền camera chỉ hỏi lần đầu bấm "Đặt vào không gian (AR)", vòng ngắm, "Đặt ở đây", tự tắt sau 2 phút, app vào nền.
- Trong XR Simulation lượt kiểm tra không thấy mặt phẳng nào sau 5 giây (camera mô phỏng đứng yên), nên vòng ngắm và "Đặt ở đây" chưa được thử tự động. Thầy có thể thử trong Editor: Play → mở thí nghiệm → bấm AR, giữ chuột phải + W/A/S/D để đi lại trong phòng mô phỏng.

### 2026-11-16 (02:05) — App v0.2 bước 2/3: XR nạp theo yêu cầu, tự tắt sau 2 phút — đã viết mã, CHƯA kiểm tra (Claude Code)

Đã viết (chưa biên dịch được, xem phần Kẹt):

- `Assets/Scripts/PhienAR.cs`: vào màn AR thì `InitializeLoader` → `StartSubsystems` → tạo khung AR (AR Session + XR Origin) từ prefab `Assets/Prefabs/KhungAR.prefab`; rời màn AR thì huỷ khung → `StopSubsystems` → `DeinitializeLoader`. Camera xem 3D tắt khi AR chạy.
- `Assets/UI/ManHinhAR.cs` + màn `manAR` trong `ARLab.uxml`: nút ×, chip trạng thái ("Đang tìm mặt bàn…", "Đã thấy mặt bàn"), vòng ngắm xanh lơ ở giữa màn hình, thẻ hướng dẫn với nút "Đặt ở đây" và dòng "Tự tắt camera sau 2 phút không thao tác". Sau 120 giây không chạm, hoặc khi app vào nền: tắt hẳn AR, hiện "Đã tắt camera để tiết kiệm pin" + nút "Bật lại camera". Nút Back của Android rời màn AR.
- `ARLabSetup`: Android dùng ARCore, Standalone dùng XR Simulation (chỉ để thử trong Editor), cả hai `InitManagerOnStart = false`; dựng prefab khung AR, vật liệu vòng ngắm; thêm `ARLabSetup.KiemTraAR` (Play Mode + XR Simulation, bật/tắt AR 2 lượt, kiểm tra XR được gỡ hẳn).
- Bỏ `ARLabPlacer.cs` (IMGUI của bản 0.1); xoay, chụm, tỉ lệ 1:1 sẽ viết lại trong `ManHinhAR` ở bước 3.

Kẹt: Unity chạy nền thoát mã 198 — "No valid Unity Editor license found" ("Access token is unavailable"), 2 lần (`work/logs/14-kiemtra-ar.log`). Phiên đăng nhập Unity Hub hết hạn; tối 15/11 vẫn chạy được.

Tiếp: thầy mở Unity Hub, đăng nhập lại, kiểm tra giấy phép Personal còn hiệu lực → Claude Code chạy `ARLabSetup.KiemTraAR`, sửa lỗi nếu có, xoá `Library/Bee/Android/Prj/IL2CPP/Gradle`, build sạch, kiểm tra APK bằng `aapt`.

### 2026-11-15 (23:00) — App v0.2 bước 1/3: nạp gói, thư viện, xem 3D không bật camera (Claude Code)

Làm theo phiếu `docs/handoff/2026-11-15-app-v02-giao-dien-va-thau-kinh.md`; thầy đã duyệt kế hoạch 3 bước.

Đã làm:

- `Assets/Scripts/GoiThiNghiem.cs`: lớp nạp gói `KhoGoi` đọc `catalog.json` (theo docs/05 mục 5) → `experiment.json` → `media/thumb.png` → `model/scene.glb` (glTFast lúc chạy). Mọi file tải qua `UnityWebRequest` từ `KhoGoi.Goc`; GĐ 5 chỉ đổi `Goc` sang URL máy chủ.
- Giao diện UI Toolkit `Assets/UI/` (bỏ IMGUI ở màn mới): màn Thư viện (tìm kiếm, chip Tất cả / Điện / Quang / Cơ, thẻ lớn + lưới thẻ nhỏ, "Rơi tự do" hiện "Sắp có" vì gói chưa có mô hình) và màn Chi tiết 3D (chip "Xem 3D · camera tắt", tab Bộ phận / Thông số / Nguồn, chiều cao mô hình theo cm). Phông Be Vietnam Pro (OFL) trong `Assets/UI/Fonts/`.
- `XemMoHinh3D.cs`: camera thường, kéo xoay, chụm / lăn chuột phóng to, giới hạn góc −5…80° và khoảng cách 1,2–6 lần bán kính mô hình. Nút Back của Android quay về thư viện.
- `BangTenBoPhan.cs`: tên bộ phận theo tên nút GLB, đặt tạm trong app (không đụng `experiment.json`).
- `ARLabSetup`: chép gói từ `experiments/` vào `StreamingAssets`, giữ biến thể shader glTFast bằng vật liệu mẫu trong `Resources/BienTheShader`, PanelSettings 390 × 844, dựng cảnh mới không có XR, tắt "Initialize XR on Startup", phiên bản 0.2.0 (mã 2). Thêm `ARLabSetup.KiemTra` để tự kiểm tra lớp nạp gói ở chế độ nền.
- `unity/ARLab/.gitignore`: các thư mục chép sinh ra không vào git; bỏ `Assets/Models/den-soi-dot` khỏi git.

Kiểm tra:

- `work/logs/12-kiemtra-goi.log`: `ARLAB_KIEMTRA OK` — đọc 3 gói; đèn cao 15,1 cm (12 renderer, 8 bộ phận); thấu kính cao 17,8 cm (10 renderer, có `DeKep`, `ThauKinh`, `TamQuang`); ảnh thumb 512 × 512.
- `work/logs/13-build-v02-buoc1.log`: `ARLAB_BUILD Succeeded`, 0 lỗi, 2 phút 9 giây. APK 35,3 MB; `aapt`: versionName 0.2.0, minSdk 26, ARCore `required`, không có `com.google.ar.core.depth`, `SkipPermissionsDialog` = true.
- **Chưa** chạy Play Mode và chưa thử trên điện thoại: giao diện cần thầy xem (menu AR Lab → 1, mở cảnh `ARLab`, Play).

Ghi chú: nút "Đặt vào không gian (AR)" đang mờ, bật ở bước 2. Băng báo gói mới (nút "Tải") và nút chia sẻ của mockup chưa làm vì chưa có nguồn gói trên mạng.

### 2026-11-15 (22:45) — Thấu kính tách 2 cụm, phiếu giao app v0.2 (Claude Opus 5.5)

Thầy góp ý: thấu kính bị tụt vào đế; thật ra đế là **đế kẹp**, chân thấu kính là **que kim loại** cắm vào và được núm vặn giữ.

Đã làm:

- `thau_kinh_blender.py`: thêm gờ nổi và lỗ chữ nhật xuyên suốt cho đế; que thép gỉ to hơn (Ø 0,066 Dd), nhô 0,10 Dd (tham số `--que-nho`); khối kẹp đứng trên đầu que rồi mới loe chữ V. Xuất **2 nút gốc** `DeKep` và `ThauKinh` (gốc ở đáy que, nút con `TamQuang` ở quang tâm, `extras` ghi f, n, R). Thêm `--tach` để render ảnh tách rời.
- GLB mới: 801 kB, cao 0,178 m, quang tâm cao 11,8 cm. Báo cáo: mục 3b trong `docs/reports/2026-11-15-chat-lieu-thau-kinh-soat-hinh.md`.
- Mockup: thay ảnh thấu kính mới; số d′ không còn bị xuống dòng.
- Phiếu giao Claude Code: `docs/handoff/2026-11-15-app-v02-giao-dien-va-thau-kinh.md`.

Ghi chú: hiệu ứng ánh sáng qua thấu kính (khúc xạ nền, tia sáng, vệt hội tụ) thầy hoãn; hướng giải quyết ghi trong câu trả lời phiên này, chưa đưa vào phiếu.

### 2026-11-15 (khuya) — Chất liệu kim loại, mô hình thấu kính, mockup app v0.2 (Claude Opus 5.5)

Thầy đã thử APK trên điện thoại: đặt được mô hình, hiện "x1,00 · cao 15,1 cm". Thầy góp ý: giao diện đơn điệu; vào app bật camera ngay thì tốn pin; đế đèn trông "nhựa nhựa"; màu cột dẫn chưa đúng. Thầy chụp thêm 25 ảnh thấu kính hội tụ f = 200 mm vào `01_Anh_Da_Goc/Thau-kinh/`.

Đã làm:

- `pipeline/4_dung_3d/chat_lieu.py` (mới): thư viện chất liệu dùng chung, nướng ra 3 texture (màu, ORM, normal) để glTF chở được. Công thức: bakelit nâu, kim loại gỉ than chì, bạc xỉn, sơn xám mòn mép, thép gỉ, nhựa đen bụi.
- Đèn sợi đốt v0.3 (gói 0.2.0): đế 8 mặt có vát, vân bakelit + bụi mép; cột dẫn xám đen gỉ, chân bạc màu; dây đỡ be xám mờ. GLB 1 039 kB.
- `pipeline/4_dung_3d/thau_kinh_blender.py` (mới) và gói `experiments/thau-kinh-f200/` (bản nháp 0.1.0): đế sơn xám + núm vặn, cần thép gỉ, kẹp chữ V, đĩa đen lõm bậc, đinh tán đồng, nhãn "+200 mm"; kính hai mặt lồi R = 2(n − 1)f = 208 mm, tâm dày 3,4 mm. GLB 751 kB, kính `alphaMode = BLEND`.
- Soát hình: `docs/reports/2026-11-15-chat-lieu-thau-kinh-soat-hinh.md` — kết luận `can-sua` (đủ thử AR, chờ số đo).
- Build lại APK với đèn mới: `ARLAB_BUILD Succeeded`, 0 lỗi, 40,6 MB (tăng 9 MB do texture).
- Mockup app v0.2 trên canvas Design của Claude (riêng tư): 5 màn hình 390 × 844 — Thư viện, Chi tiết 3D (camera tắt), AR tìm mặt phẳng, AR đã đặt + chú thích + thanh công cụ, AR lớp phủ tia sáng thấu kính (thanh trượt d, tính d′ và k theo 1/f = 1/d + 1/d′).

Ghi chú:

- Bản render Cycles vẽ kính hơi trắng đục; GLB vẫn đặt kính trong suốt. Cần xem trên điện thoại.
- Thấu kính chưa có trong app (app hiện chỉ nạp 1 mô hình); để cho app v0.2.
- Định dạng gói chưa có chỗ ghi f, n; tạm ghi trong `provenance.method`. Thêm trường mới là đổi schema → chờ thầy quyết.
- Ảnh trong báo cáo chỉ có dụng cụ, không có học sinh (repo công khai).

### 2026-11-15 (tối) — Mô hình đèn sợi đốt và APK AR đầu tiên (Claude Opus 5.5)

Thầy chốt: **Unity 6.6** (6000.6.9f1) thay cho 6.3 LTS. Thầy chụp 26 ảnh mô hình cấu tạo đèn sợi đốt vào `01_Anh_Da_Goc/Den-soi-dot/`.

Đã làm:

- Đánh giá ảnh: đủ 360°, có ảnh trên và dưới, ánh sáng đều. Sợi tóc và dây đỡ mảnh 1–2 mm nên chọn dựng bằng script Blender thay cho quét ảnh / AI tạo 3D.
- `pipeline/4_dung_3d/den_soi_dot_blender.py`: dựng đế (8 khe vòm), gioăng, đĩa, 3 trụ, 2 ống sợi tóc, dây đỡ hình trái tim; xuất `experiments/den-soi-dot/model/scene.glb` (549 kB, ~21 000 tam giác); render 4 góc để so hình. Báo cáo: `docs/reports/2026-11-15-den-soi-dot-soat-hinh.md`.
- Gói `experiments/den-soi-dot/` (bản nháp 0.1.0, kích thước ước lượng D = 12 cm).
- Dự án `unity/ARLab` từ mẫu `urp-blank` (URP, vì Built-in bị khai tử từ 6.5); thêm AR Foundation 6.6.2, ARCore 6.6.2, glTFast 6.21.0.
- `Assets/Scripts/ARLabPlacer.cs`: chạm mặt phẳng để đặt, kéo xoay, chụm thu phóng, nút "Tỉ lệ 1:1", ẩn/hiện mặt phẳng, hiện chiều cao theo cm.
- `Assets/Editor/ARLabSetup.cs`: thiết lập Player, gán ARCore, gắn `ARBackgroundRendererFeature` vào URP, ARCore Depth = tuỳ chọn, dựng cảnh, build APK.
- Cập nhật `docs/00`, `01`, `04`, `AGENTS.md`, `unity/README.md` theo quyết định Unity 6.6.

Kiểm tra:

- Build lần 1: `ARLAB_BUILD Succeeded`, 0 lỗi, 7 phút 55 giây. APK 31,2 MB; `aapt` xác nhận gói `vn.arexperiment.arlab`, minSdk 26, targetSdk 36, arm64-v8a, quyền CAMERA, ARCore `required`.
- Phát hiện ARCore mặc định đặt Depth bắt buộc (máy không có Depth sẽ không cài được qua CH Play) → chuyển sang tuỳ chọn. Gói ARCore chỉ thêm, không xoá dòng này khỏi manifest, nên phải xoá dự án Gradle trung gian (`Library/Bee/Android/Prj/IL2CPP/Gradle`) rồi build lại. APK cuối (21:51): 31,2 MB, không còn `com.google.ar.core.depth`, ARCore vẫn `required`.
- **Chưa thử trên điện thoại thật** (chưa có máy cắm vào PC).

Ghi chú:

- `device_commit_files` có lúc chép bản cũ khi chép lại cùng đường dẫn tạm; đã kiểm tra MD5 sau mỗi lần chép.
- Ảnh đèn sợi đốt nằm thẳng trong `Den-soi-dot/`, không có thư mục phiên; giữ nguyên, không di chuyển.
- Thư mục `experiments/roi-tu-do` đã bị đổi tên thành `den-soi-dot` trước 21:30 (không phải do phiên này). Đã khôi phục `roi-tu-do` từ git; `den-soi-dot` giữ làm gói của đèn sợi đốt.
- Thêm `.utmp/` (thư mục build tạm của Android) vào `.gitignore`.

### 2026-11-15 (tối) — Chuẩn bị ảnh mẫu và môi trường build (Claude Opus 5.5)

- Phát hiện máy đã có **Unity 6000.6.9f1** tại `D:\Unity` (Unity Hub đặt thư mục cài là `D:\Unity`), nhưng chỉ có module Windows, **chưa có Android Build Support**.
- Unity 6.6 là bản *Supported* (được cập nhật như LTS cho tới khi 6.7 ra); 6.7 LTS dự kiến ra quý 4/2026. Đề xuất dùng 6.6 cho GĐ 1 thay vì cài thêm 6.3 LTS, rồi nâng lên 6.7 LTS. Chưa sửa `docs/00`, `docs/04` — chờ thầy chốt.
- Tạo thư mục phiên chụp đầu tiên `01_Anh_Da_Goc/roi-tu-do/2026-11-15_1/` gồm `4-goc/`, `quet-vong/`, `ghi-chu.md` (chép từ mẫu).
- Ổ trống: C 18 GB, D 129,8 GB → module Android phải cài vào ổ D.

### 2026-11-15 — Khởi tạo hệ thống (Claude Fable 5.2)

Đã làm:

- Khảo sát thư mục dự án cũ, vault Obsidian, connector và plugin, phần mềm trên máy HOANGLINH-PC.
- Chốt với thầy: repo ở `D:\Dev\AR-Experiment` (ngoài OneDrive, đường dẫn không dấu); Android trước; gói nội dung đặt trên Firebase.
- Clone repo trống `ArisuTsuberuku/AR-Experiment`, dựng cấu trúc thư mục chuẩn.
- Tạo kho dữ liệu gốc trong OneDrive: `01_Anh_Da_Goc/` (ảnh nhiều góc), `02_Video_Goc/` (video gốc), kèm phiếu ghi mẫu.
- Viết bộ tài liệu nền `docs/00…05`, `AGENTS.md`, `CLAUDE.md`, mẫu spec và phiếu bàn giao.
- Viết `tools/sync_vault.py` (sao tài liệu sang vault) và `tools/kiem_tra_may.py` (kiểm tra máy).
- Tạo `30-projects/13-AR-Experiment/` trong vault, nối vào `00-Home`, MOC dự án EdTech, bảng dự án trong `CLAUDE.md` của vault, từ điển thuật ngữ, hồ sơ máy.
- Lưu tài liệu giai đoạn khảo sát (10/11/2026) vào `docs/archive/`.

Kiểm tra:

- `python tools/kiem_tra_may.py` trên HOANGLINH-PC: repo ở đường dẫn không dấu, ngoài OneDrive; thấy kho dữ liệu gốc và vault; có git, gh, node, firebase, Blender, numpy, OpenCV, matplotlib; thiếu ffmpeg, adb, scipy, pandas; không thấy Unity Hub và Unity CLI.
- `python tools/sync_vault.py`: tạo 7 ghi chú trong vault; `--check` sau đó báo 7/7 khớp.

Phát hiện:

- Máy chưa cài Unity. `ar-pipeline.zip` của giai đoạn khảo sát không có trong thư mục dự án.
- Repo GitHub đang công khai.
- Máy dùng card AMD: chọn RealityScan (hỗ trợ AMD từ bản 2.2) thay cho Meshroom / COLMAP dựng dày.
