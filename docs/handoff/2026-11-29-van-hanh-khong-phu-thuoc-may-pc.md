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
- [ ] Commit chỉ sửa `docs/` → workflow **không** chạy.
- [ ] Commit tăng phiên bản gói thử → workflow xanh; `catalog.json` trên `arlab-thi-nghiem.web.app` đổi; app trên SOG06 (4G) thấy nhãn Cập nhật mà không cài lại.
- [ ] Commit gói cố ý sai (thiếu `version`) → workflow đỏ, máy chủ giữ bản cũ.
- [ ] Test của `phat_hanh_goi.py` đạt hết; secret không xuất hiện trong log Actions.

**Phần B**
- [ ] `apksigner verify --print-certs` cho thấy chứng chỉ không phải `CN=Android Debug`; ghi vân tay SHA-256 vào mục 6.
- [ ] Đặt `app.json` thử với mã 5 → app 0.4.0 hiện dải "Có bản mới"; bấm mở đúng link Releases.
- [ ] Trang `/app/` mở được trên điện thoại, QR quét ra đúng link.
- [ ] Build lại lần 2 (hoặc ở máy khác nếu có) → cài **đè** lên bản trước được, dữ liệu trong app còn nguyên.

**Phần C**
- [ ] Trong Editor: log ghi ra tệp, vượt 1 MB thì xoay vòng; `ChupGiaoDien` chụp tab Đã tải và màn Thông tin.
- [ ] Trên SOG06 (thầy thử): tải tất cả → bật chế độ máy bay → mở được mọi gói; Gửi nhật ký qua Zalo nhận được tệp đọc được tiếng Việt.

## 5. Ràng buộc

- Ghi trong `.github/`, `firebase/`, `tools/`, `unity/`; thêm mục vào `TIEN_TRINH.md`. Không sửa `docs/05-…` (đổi schema ⏸), không sửa `experiments/*/experiment.json` ngoài gói thử.
- **Không bao giờ** đưa khoá ký, mật khẩu, khoá service account vào repo, vault, log hay mục 6.
- Không đổi quyền repo, không nâng Firebase lên gói trả phí, không tạo dự án Firebase khác (⏸).
- Gói thử dùng để kiểm (ví dụ `thu-phat-hanh`) phải gỡ khỏi máy chủ sau khi kiểm — hỏi thầy trước khi gỡ.

## 6. Kết quả (agent nhận ghi)

- Tên GitHub secret:
- Đã làm (A / B / C):
- File sinh ra:
- Kiểm tra đã chạy và kết quả:
- Vân tay SHA-256 chứng chỉ phát hành:
- Cách khôi phục khi mất máy PC:
- Chưa làm được / cần hỏi:
