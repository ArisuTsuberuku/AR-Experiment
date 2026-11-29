# Phiếu: Vận hành không phụ thuộc máy PC — tự động phát hành, khoá ký + kênh cập nhật app, dùng ngoài hiện trường

- Ngày: 2026-11-29
- Từ: Claude Opus 5.5 (Cowork) → Tới: Claude Code (HOANGLINH-PC; phần A làm được cả từ Claude Code trên web)
- Trạng thái: moi
- Báo cáo nền: `docs/reports/2026-11-29-van-hanh-lien-tuc-sau-firebase.md`
- Điều kiện: phiên C (GĐ 5 — tải gói từ máy chủ) đã đóng và đạt tiêu chí 5a của báo cáo.
- Chia 3 phiên: **A** (prompt P7), **B** (P8), **C** (P9). Mỗi phiên chỉ làm phần của mình.

## 1. Việc cần làm

Gỡ hai chỗ đang buộc dự án vào máy HOANGLINH-PC: deploy Firebase bằng CLI trên máy này, và khoá ký debug của máy này. Thêm các thứ cần khi mang điện thoại đi dùng ở nơi khác: tải trước để dùng ngoại tuyến, gửi nhật ký không cần cáp USB.

## 2. Đầu vào

- Dự án Firebase `arlab-thi-nghiem`; `firebase/firebase.json`, `firebase/.firebaserc`; `tools/phat_hanh_goi.py`; `docs/05-DINH-DANG-GOI-THI-NGHIEM.md` mục 5.
- App: `GoiThiNghiem.cs` (`MayChuMacDinh`), `AppARLab.cs`, `ARLabSetup.cs` (build), `ProjectSettings` (0.3.0, mã 3, `vn.arexperiment.arlab`, khoá debug).
- Phần A cần: tên GitHub secret do `firebase init hosting:github` tạo (thầy báo).
- Phần B cần: thầy đồng ý tạo khoá, tự nhập mật khẩu, chọn chỗ cất.

## 3. Đầu ra mong muốn

### A. Tự động phát hành (GĐ 5b)

1. `.github/workflows/phat-hanh.yml`: chạy khi push `main` có đổi `experiments/**`, `tools/phat_hanh_goi.py`, `tools/video-5-goc/**`, `firebase/firebase.json`, `tools/app.json` (nếu có). Các bước: checkout → Python 3.12 → `python tools/phat_hanh_goi.py --kiem-tra` → deploy live bằng `FirebaseExtended/action-hosting-deploy@v0` (`entryPoint: firebase`, `channelId: live`, `projectId: arlab-thi-nghiem`). Có thêm `workflow_dispatch` để bấm chạy tay trên github.com.
2. Workflow pull request (nếu CLI đã sinh): giữ, deploy kênh xem trước, hết hạn 7 ngày.
3. `phat_hanh_goi.py` từ chối (thoát mã ≠ 0, in lí do tiếng Việt) khi:
   - thiếu `id`, `title`, `version`, `minAppVersion`, `scene` theo docs/05;
   - `version` hoặc `minAppVersion` không đúng dạng `x.y.z`;
   - phiên bản đã có trên máy chủ (đọc `catalog.json` đang chạy) mà nội dung khác — vì thư mục gói lưu đệm 1 năm; phải tăng phiên bản;
   - tệp > 20 MB;
   - `status: draft` mà không có `"publish": true`.
   Có test (`pytest` hoặc `unittest`) cho từng ca.
4. `firebase/public/` thôi theo dõi trong git (`.gitignore` + `git rm --cached`); README ghi cách dựng và deploy tay trên PC.
5. `firebase/README.md`: luồng phát hành mới, cách xem lần chạy trên tab Actions, cách quay lại bản trước (Firebase console → Hosting → lịch sử phát hành → Rollback).

### B. Khoá ký phát hành + kênh cập nhật app (GĐ 5c)

1. Khoá: `keytool -genkeypair -v -keystore arlab-release.jks -alias arlab -keyalg RSA -keysize 4096 -validity 10000` — đưa lệnh và chỗ cất cho thầy duyệt trước; thầy tự nhập mật khẩu. Không đặt khoá trong repo.
2. Build: `config.local.json` có `"keystore": "<đường dẫn>"`; mật khẩu lấy từ biến môi trường `ARLAB_KS_PASS`, `ARLAB_KEY_PASS`. Thiếu thì build bằng khoá debug **và in cảnh báo to** (để vẫn build thử được). `unity/README.md` ghi cách đặt biến môi trường trên Windows.
3. Nâng app 0.4.0, mã 4.
4. `tools/app.json` (nguồn) → `phat_hanh_goi.py` chép lên máy chủ thành `/app.json` (no-cache): `phienBan`, `maPhienBan`, `toiThieu`, `url`, `ghiChu`.
5. App: khi mở, đọc `app.json` (giới hạn 5 s, lỗi mạng thì bỏ qua); `maPhienBan` lớn hơn bản đang chạy → dải "Có bản <x> — Tải về" (mở `url` bằng trình duyệt); bản đang chạy < `toiThieu` → hộp thoại nhắc, vẫn cho dùng.
6. Trang `firebase/app/index.html` (dựng vào `public/app/`): mã QR tới `url`, 3 bước cài (cho phép trình duyệt cài ứng dụng không rõ nguồn, mở tệp, Cài đặt), ghi chú "Lần đầu chuyển từ bản 0.3: gỡ bản cũ, nhớ Chép cấu hình video trước".
7. `tools/phat_hanh_app.ps1`: build → kiểm `aapt`/`apksigner` → `gh release create app-v<phiên bản> <apk>` → sửa `tools/app.json` → nhắc commit + push.
8. Mục 6 ghi **cách khôi phục khi mất máy PC**: khoá ở đâu, cần gì để build ở máy khác.

### C. Dùng ngoài hiện trường (GĐ 5d)

1. Tab Đã tải: nút **Tải tất cả để dùng ngoại tuyến** (hiện tổng dung lượng trước khi tải, có thanh tiến trình), nút **Xoá bộ nhớ đệm** (hỏi lại).
2. Log app ghi ra `persistentDataPath/logs/arlab.log`, xoay vòng tối đa 1 MB (giữ 1 tệp cũ).
3. Màn Thông tin: nút **Gửi nhật ký** → tệp `ARLab-nhatky-<ngày giờ>.txt` gồm: phiên bản app, model máy, Android, trạng thái ARCore, nguồn danh mục, 500 dòng log cuối, `baoCao()` của lớp video nếu đang mở → bảng chia sẻ Android (`Intent.ACTION_SEND`, FileProvider).

## 4. Tiêu chí đạt

**Phần A**
- [x] Commit chỉ sửa `docs/` → workflow **không** chạy.
- [x] Commit tăng phiên bản gói thử → workflow xanh; `catalog.json` trên `arlab-thi-nghiem.web.app` đổi; app trên SOG06 (4G) thấy nhãn Cập nhật mà không cài lại. (Workflow xanh và catalog đổi: thử bằng commit workflow/script; nhãn Cập nhật: thử qua deploy tay 15:35.)
- [x] Commit gói cố ý sai (thiếu `version`) → workflow đỏ, máy chủ giữ bản cũ.
- [x] Test của `phat_hanh_goi.py` đạt hết (10/10 trên PC và trên Actions); secret không xuất hiện trong log Actions.

**Phần B**
- [x] `apksigner verify --print-certs` cho thấy chứng chỉ không phải `CN=Android Debug`; ghi vân tay SHA-256 vào mục 6.
- [x] Đặt `app.json` thử với mã 5 → app 0.4.0 hiện dải "Có bản mới"; bấm mở đúng link Releases. (Mã 5 là bản thật 0.4.1; "Tải về" mở `https://github.com/...` qua bảng chọn trình duyệt.)
- [x] Trang `/app/` mở được trên điện thoại, QR quét ra đúng link. (Mở trên trình duyệt PC; QR giải mã lại bằng OpenCV ra `releases/latest/download/ARLab.apk`, link tải về đúng tệp, so mã băm.)
- [x] Build lại lần 2 (hoặc ở máy khác nếu có) → cài **đè** lên bản trước được, dữ liệu trong app còn nguyên.

**Phần C**
- [x] Trong Editor: log ghi ra tệp, vượt 1 MB thì xoay vòng; `ChupGiaoDien` chụp tab Đã tải và màn Thông tin.
- [ ] Trên SOG06 (thầy thử): tải tất cả → bật chế độ máy bay → mở được mọi gói; Gửi nhật ký qua Zalo nhận được tệp đọc được tiếng Việt.

## 5. Ràng buộc

- Ghi trong `.github/`, `firebase/`, `tools/`, `unity/`; thêm mục vào `TIEN_TRINH.md`. Không sửa `docs/05-…` (đổi schema ⏸), không sửa `experiments/*/experiment.json` ngoài gói thử.
- **Không bao giờ** đưa khoá ký, mật khẩu, khoá service account vào repo, vault, log hay mục 6.
- Không đổi quyền repo, không nâng Firebase lên gói trả phí, không tạo dự án Firebase khác (⏸).
- Gói thử dùng để kiểm (ví dụ `thu-phat-hanh`) phải gỡ khỏi máy chủ sau khi kiểm — hỏi thầy trước khi gỡ.

## 6. Kết quả (agent nhận ghi)

- Tên GitHub secret: `FIREBASE_SERVICE_ACCOUNT_ARLAB_THI_NGHIEM` (thầy chạy `firebase init hosting:github` 29/11 15:58; tài khoản dịch vụ `github-action-1458631144`, quyền Firebase Hosting admin).
- Phần A xong (29/11 16:10): `.github/workflows/phat-hanh.yml`, `firebase-hosting-pull-request.yml` (sửa: dựng gói, `entryPoint: firebase`, hết hạn 7 ngày). Lần chạy: xanh 46245162706, đỏ có chủ đích 46245321091, xanh 46245366417. Sửa `updatedAt` theo giờ Việt Nam. Thầy có thể thu hồi quyền ứng dụng OAuth "Firebase CLI" ở github.com/settings/connections/applications (CLI nhắc); secret vẫn dùng được.
- Đã làm (Claude Code, 29/11, thầy bảo "làm nốt"):
  - **C (đủ):**
    - Tab Đã tải: "Tải tất cả (x MB)" hiện tiến trình từng gói, "Xoá bộ nhớ đệm" có hỏi lại, "Gửi nhật ký".
    - `NhatKy`: log ra `persistentDataPath/logs/arlab.log`, quá 1 MB thì đổi thành `arlab.1.log`.
    - "Gửi nhật ký" (ở tab Đã tải và màn Thông tin AR) tạo `ARLab-nhatky-<ngày giờ>.txt` gồm app, model máy, Android, RAM, trạng thái phiên ARCore, nguồn và ngày danh mục, `baoCao()` của lớp video nếu đang mở, 500 dòng log cuối. Tệp UTF-8 có BOM.
    - **Khác phiếu:** Android 10+ ghi tệp vào Tải xuống/AR Lab qua MediaStore rồi chia sẻ `content://` đó (cách đã dùng cho ảnh chụp), không dùng FileProvider nên không phải thêm thư viện androidx. Android 8–9 gửi nội dung dạng chữ.
  - **A (phần không cần secret):**
    - `phat_hanh_goi.py` có `--kiem-tra`. Từ chối khi: thiếu `scene` / trường bắt buộc; sai dạng `x.y.z`; có tệp > 20 MB; cùng phiên bản mà nội dung khác; bản `draft` **mới** chưa có `"publish": true`.
    - Cũng dừng khi không đọc được danh mục trên máy chủ (trước đây bỏ qua bước so phiên bản). Có `tools/test_phat_hanh_goi.py` (10 ca).
    - `firebase/public/` chưa từng vào git (`firebase/.gitignore`). README ghi cách chạy tay và cách Rollback.
    - **Chưa viết workflow** vì chưa có secret.
  - **B (phần không cần khoá):**
    - Build đọc `keystore` từ `config.local.json`, mật khẩu từ `ARLAB_KS_PASS` / `ARLAB_KEY_PASS`. Thiếu thì ký khoá debug, in khung cảnh báo `ARLAB_KY`, dòng `ARLAB_BUILD` ghi `ky KHOA DEBUG`. Build xong xoá đường dẫn và mật khẩu khỏi PlayerSettings.
    - `tools/app.json` được chép lên máy chủ thành `/app.json` (no-cache). App đọc nó khi mở (giới hạn 5 s): có bản mới thì hiện dải "Có bản … — Tải về / Để sau"; dưới `toiThieu` thì viền cam, lời nhắc mạnh hơn, vẫn cho dùng. App đã ở 0.4.0 (mã 4) từ phiên C.
    - **Chưa làm:** tạo khoá, trang `/app/` có QR, `tools/phat_hanh_app.ps1`, GitHub Release (đều cần khoá thật và một bản ký phát hành).
- File sinh ra:
  - `unity/ARLab/Assets/Scripts/NhatKy.cs`, `BanApp.cs`, `Assets/Editor/Tests/VanHanhTests.cs`.
  - `tools/app.json`, `tools/test_phat_hanh_goi.py`.
  - Sửa: `GoiThiNghiem.cs`, `LopVideo.cs`, `AppARLab.cs`, `ManHinhAR.cs`, `ARLab.uxml`, `ARLab.uss`, `ARLabSetup.cs`, `tools/phat_hanh_goi.py`, `firebase/firebase.json`, `firebase/README.md`, `unity/README.md`.
- Kiểm tra đã chạy và kết quả:
  - Test EditMode 36/36: thêm `BanApp.CanBao` và nhật ký xoay vòng (1,2 MB → có `arlab.1.log`, tệp hiện tại ≤ 1 MB, 3 dòng cuối đúng, báo cáo có `baoCao` và phiên bản app). `python -m unittest tools/test_phat_hanh_goi.py`: 10/10.
  - `ChupGiaoDien`:
    - `work/logs/22-chup-ban-moi.png`: `app.json` giả mã 5 trên máy chủ giả, dải "Có bản 0.4.1" hiện.
    - `22-chup-da-tai.png`: tab Đã tải có 3 nút.
    - `22-chup-thong-tin.png`: màn Thông tin AR có nút Gửi nhật ký, dòng "App AR Lab 0.4.0 · danh mục: máy chủ, cập nhật 2026-11-29 11:03".
    - Sửa lỗi phần tử con trong danh sách cuộn bị co, làm chữ thẻ và dải bản mới chồng lên nhau.
  - `KiemTra`, `KiemTraTaiGoi`, `KiemTraAR`, `KiemTraGocNhin`, `KiemTraVideo5` vẫn đạt.
  - Build 0 lỗi, APK 37,0 MB, v0.4.0 (mã 4), **ký khoá debug** (chưa có khoá phát hành). `aapt`: ARCore `required`, không có depth, minSdk 26.
  - `phat_hanh_goi.py --trien-khai`: 4 gói giữ nguyên, `app.json` lên máy chủ (mã 4 nên app 0.4.0 không báo).
  - Chưa cài lên SOG06 (điện thoại không cắm). Thầy cài chiều 29/11.
- Vân tay SHA-256 chứng chỉ phát hành: `c81c635ea1ce761640c91a017b362044698798bd2dcbcf91702db47df76e49d2` (`CN=AR Lab, OU=Vat li, O=AR Experiment, C=VN`; khoá tạo 29/11 16:25).
- Cách khôi phục khi mất máy PC: `unity/README.md` mục Khoá ký. Khoá ở `D:\Khoa-ky\AR-Lab\arlab-release.jks`, không để OneDrive (quy tắc chung của thầy: không đưa khoá vào OneDrive); thầy tự cất bản sao thứ 2 (USB / trình quản lí mật khẩu). Cần thêm: mật khẩu (một, vì PKCS12), Unity 6000.6.9f1 + Android Build Support, repo, `config.local.json` có `keystore`, chạy `tools\dat_mat_khau_ky.ps1`.
- Chưa làm được / cần hỏi:
  - Phần B (29/11 16:40): khoá đã tạo (`tools/tao_khoa_ky.ps1`; mật khẩu thầy đặt qua `tools/dat_mat_khau_ky.ps1`, vì ô hỏi mật khẩu của `keytool` không nhận phím trong Terminal của app). Build 0.4.1 (mã 5) ký khoá phát hành: `apksigner` Verifies (v2), không phải `CN=Android Debug`; ARCore `required`, minSdk 26. Có trang `firebase/app/` (QR tới `releases/latest/download/ARLab.apk`) và `tools/phat_hanh_app.ps1` (chạy thử `-KhongPhatHanh` đạt).
  - Phát hành (thầy đồng ý, 29/11 16:30): GitHub Release `app-v0.4.1` bằng `tools/phat_hanh_app.ps1`; `app.json` lên máy chủ qua workflow. Trên SOG06: app 0.4.0 hiện "Có bản 0.4.1 — Tải về"; gỡ 0.4.0 (2 gói chưa có link video nên không cần chép cấu hình), cài tệp tải từ link Release → 0.4.1 chạy, 3 gói từ máy chủ; cài đè bản build lần 1 (mã băm khác) lên → thành công, `logs/arlab.log` và danh mục đã lưu còn nguyên.
  - Câu hỏi cho Cowork / thầy: trường `"publish": true` chưa có trong docs/05 (đổi schema ⏸). Hiện các gói nháp đã có trên máy chủ được giữ nguyên; chỉ phiên bản nháp **mới** mới cần cờ này.
  - Quy tắc "cùng phiên bản mà nội dung khác" chỉ so `experiment.json` và tổng dung lượng. Nếu sửa GLB mà dung lượng không đổi thì không bắt được; cần so mã băm khi danh mục có trường đó (đổi schema ⏸).
  - Gói thử `thu-phat-hanh` (nâng lên 0.0.2 ngày 29/11 15:35 để thử nhãn Bản cập nhật) còn trên máy chủ, chờ thầy đồng ý gỡ.
- Thử trên SOG06 (29/11 15:45, Claude Code qua adb): Bản cập nhật, Tải tất cả, chế độ máy bay mở đủ 3 gói, Gửi nhật ký tạo tệp + mở bảng chia sẻ: đạt. Sửa: tệp nhật ký thiếu BOM; tên gói 2 dòng đè dòng "Lớp …". Chưa thử: gửi thật qua Zalo.
