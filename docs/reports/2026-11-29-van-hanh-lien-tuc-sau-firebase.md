# Báo cáo: vận hành liên tục sau khi lên Firebase Hosting — không cài lại app, không phụ thuộc máy PC

Ngày: 29/11/2026 · Người viết: Claude Opus 5.5 (vai Cowork) · Trạng thái: chờ thầy Linh duyệt; làm sau khi phiên C (GĐ 5 — tải gói từ máy chủ) đóng

Phiếu kèm: `docs/handoff/2026-11-29-van-hanh-khong-phu-thuoc-may-pc.md`.

## 0. Tóm tắt

Thầy chọn **Firebase Hosting, dự án mới** (`arlab-thi-nghiem`). Hosting đã chạy. Mục tiêu tiếp: điện thoại mang đi đâu cũng dùng được, thí nghiệm mới tự tới máy, và **việc phát hành không cần máy HOANGLINH-PC bật**.

| Việc | Vì sao cần | Ai làm |
|---|---|---|
| 5a. Đóng phiên C, nghiệm thu bằng **4G** (không dùng wifi nhà) | Chứng minh app đọc từ Firebase chứ không từ PC hay bản đóng sẵn | Claude Code + thầy thử |
| 5b. **Tự động phát hành**: push lên GitHub → GitHub Actions dựng `catalog.json` + deploy Firebase | Phát hành được từ máy MSI, từ Claude Code trên web, hay sửa thẳng trên GitHub; PC tắt cũng được | Thầy chạy 1 lệnh tạo khoá ⏸, Claude Code viết workflow |
| 5c. **Kênh cập nhật app** + **khoá ký APK cố định** | Khi buộc phải đổi mã app thì cài bản mới qua link/QR, không cần cáp; build ở máy nào cũng cài đè được | Thầy giữ khoá ⏸, Claude Code làm |
| 5d. **Dùng ngoài hiện trường**: tải trước để dùng ngoại tuyến, gửi nhật ký qua Zalo | Lớp học hay hội thi có thể mất mạng; không còn adb qua USB để xem lỗi | Claude Code |
| 5e. (Để sau) Build APK trên mây | Bỏ hẳn phụ thuộc Unity trên PC | ⏸ cần giấy phép Unity trong CI |

Thứ tự đề xuất: **5a → 5b → 5c → 5d**. Riêng 5b và 5c mỗi cái là một phiên Claude Code ngắn.

## 1. Hiện trạng (kiểm khoảng 11:00 ngày 29/11)

| Hạng mục | Tình trạng |
|---|---|
| Dự án Firebase | `arlab-thi-nghiem` (tên hiển thị "AR Lab"), `firebase/.firebaserc` trỏ tới dự án này |
| Hosting | `https://arlab-thi-nghiem.web.app/catalog.json` trả về 200 (3 gói: đèn sợi đốt 0.2.0, rơi tự do 0.0.0, thấu kính f200 0.1.0); `…/phat5goc.html` trả về 200 |
| Đệm (cache) | `catalog.json`, `phat5goc.html`: `no-cache`; thư mục gói `<mã>/<phiên bản>/…`: lưu đệm 1 năm, không đổi. Đúng thiết kế: muốn đổi nội dung gói thì tăng phiên bản |
| Trang phát video | `tools/video-5-goc/cau-hinh-video.json` → `urlTrang` = `https://arlab-thi-nghiem.web.app/phat5goc.html` (hết nguy cơ lỗi 153 do nạp từ tệp nội bộ) |
| App | `GoiThiNghiem.cs` có `MayChuMacDinh = https://arlab-thi-nghiem.web.app`, thêm `minAppVersion`, thư mục đệm, nhãn Mới / Cập nhật; **đang viết dở, chưa commit** (phiên C) |
| Script phát hành | `tools/phat_hanh_goi.py` (chưa commit), dựng `firebase/public/` từ `experiments/` |
| Phát hành | Chỉ chạy được trên HOANGLINH-PC (Firebase CLI đăng nhập ở máy này) |
| Ký APK | **Khoá debug của riêng máy HOANGLINH-PC** (`androidUseCustomKeystore: 0`). App 0.3.0, mã 3, `vn.arexperiment.arlab` |

Hai chỗ đang "buộc" vào máy PC: (1) deploy Firebase bằng CLI trên máy này; (2) khoá ký APK. Mục 3 gỡ hai chỗ này.

## 2. Cái gì tới điện thoại mà không cần cài lại

| Thay đổi | Ví dụ | Đường tới điện thoại | Cần Unity / PC? |
|---|---|---|---|
| Gói thí nghiệm (tầng 1) | Thí nghiệm mới, mô hình GLB mới, số liệu mới, sau này video tham chiếu | Sửa `experiments/` → push → Actions deploy → app thấy nhãn **Mới** khi mở | **Không** |
| Trang web | `phat5goc.html` sửa cách đồng bộ | Như trên | **Không** |
| Mã app (tầng 3) | Màn hình mới, lớp phủ mới | Build APK → đưa lên GitHub Releases → app báo **Có bản mới** → bấm tải, cài đè | **Có** (Unity), cho tới khi làm 5e |

Muốn ít phải build lại: dồn mọi thứ có thể vào gói (đúng nguyên tắc 3 của tài liệu tổng quan).

## 3. Các bước

### 5a. Đóng phiên C — tiêu chí bổ sung

Ngoài kế hoạch Claude Code đã đề ra, thêm:

- Thử trên SOG06 bằng **4G, tắt wifi**, máy PC tắt hoặc ở chỗ khác.
- Phát hành một **gói thử** (ví dụ `thu-phat-hanh` 0.0.1, chỉ có `experiment.json` + ảnh) → mở lại app **không cài lại** → thấy nhãn Mới → mở được. Sau đó tăng lên 0.0.2 → thấy nhãn Cập nhật.
- Bật chế độ máy bay → app vẫn mở được gói đã tải, báo rõ "Đang dùng bản đã lưu".
- Màn Thông tin hiện: phiên bản app, nguồn danh mục (máy chủ / bản đã lưu / bản trong app), thời điểm cập nhật danh mục.

### 5b. Tự động phát hành bằng GitHub Actions

Firebase có sẵn cách nối GitHub. Lệnh `firebase init hosting:github` sẽ tạo một service account trong dự án Firebase với quyền deploy lên Firebase Hosting, mã hoá khoá JSON của service account đó và tải lên repo GitHub đã chọn dưới dạng GitHub secret, rồi viết tệp workflow. Khoá nằm trong GitHub Secrets, không vào repo (repo đang công khai).

Luồng sau khi xong:

```mermaid
flowchart LR
  A[Sửa experiments/ hoặc tools/video-5-goc/<br/>ở PC, máy MSI, Claude Code trên web,<br/>hay sửa thẳng trên github.com] -->|git push main| B[GitHub Actions]
  B --> C[python tools/phat_hanh_goi.py<br/>kiểm gói, dựng firebase/public + catalog.json]
  C -->|lỗi| X[Dừng, không deploy<br/>email báo lỗi]
  C --> D[Deploy Firebase Hosting live]
  D --> E[Điện thoại mở app → thấy Mới / Cập nhật]
```

Quy ước:

- `firebase/public/` **không commit** nữa; Actions dựng lại mỗi lần (tránh hai bản lệch nhau). Trên PC vẫn chạy tay được để thử.
- Workflow chỉ chạy khi đổi `experiments/**`, `tools/phat_hanh_goi.py`, `tools/video-5-goc/**`, `firebase/firebase.json`. Sửa tài liệu thì không deploy.
- Script phát hành phải **từ chối** khi: thiếu trường bắt buộc, phiên bản đã phát hành mà nội dung khác (vì thư mục gói được lưu đệm 1 năm), `minAppVersion` sai dạng, tệp > 20 MB, gói `status: draft` mà chưa đánh dấu cho phép phát hành.
- Pull request (nếu dùng) được một **địa chỉ xem trước** riêng; nhánh `main` mới lên bản thật.

### 5c. Kênh cập nhật app và khoá ký cố định

**Khoá ký (keystore) — điểm quan trọng nhất khi mang máy đi.** Android chỉ cho cài đè bản mới khi bản mới **ký cùng khoá** với bản đang cài. Hiện mỗi máy build bằng khoá debug của chính nó, nên APK build ở máy MSI sẽ **không cài đè** được bản build ở PC: phải gỡ app (mất link video đã lưu, mất gói đã tải).

- Tạo một **khoá phát hành** cho dự án (Claude Code tạo bằng `keytool`, thầy đặt mật khẩu) ⏸.
- Cất khoá **ngoài repo**: thư mục riêng tư trong OneDrive (đồng bộ cả 2 máy) + mật khẩu trong trình quản lí mật khẩu. Mất khoá là không bao giờ cập nhật đè được nữa → sao lưu 2 nơi.
- Đường dẫn khoá đọc từ `config.local.json` (đã có cơ chế theo máy); mật khẩu đọc từ biến môi trường khi build, không ghi vào tệp nào trong repo.
- Lần chuyển từ khoá debug sang khoá phát hành: phải **gỡ bản 0.3 một lần**. Trước khi gỡ, dùng **Chép cấu hình** ở màn Video 5 góc để giữ 5 link.

**Kênh cập nhật:**

- APK để ở **GitHub Releases** của repo (tag `app-v0.4.0`), không để trên Firebase: gói miễn phí Spark của Firebase Hosting chỉ miễn phí tới 360 MB/ngày truyền tải, một APK 36 MB tải 10 lần là hết hạn mức trong ngày, trong khi gói thí nghiệm mới là thứ cần hạn mức đó.
- Trên Firebase chỉ đặt `app.json` nhỏ (no-cache):
  ```json
  { "phienBan": "0.4.0", "maPhienBan": 4, "toiThieu": 3,
    "url": "https://github.com/ArisuTsuberuku/AR-Experiment/releases/download/app-v0.4.0/ARLab-0.4.0.apk",
    "ghiChu": "Tải gói từ máy chủ, dùng ngoại tuyến" }
  ```
- App mở lên đọc `app.json`: có bản mới thì hiện dải "Có bản 0.4.0 — Tải về" (mở trình duyệt để tải, Android tự hỏi quyền cài); bản đang chạy thấp hơn `toiThieu` thì nhắc mạnh hơn nhưng vẫn cho dùng gói đã tải.
- Trang `https://arlab-thi-nghiem.web.app/app/` có mã QR + 3 bước cài, để thầy hướng dẫn hay học sinh quét là cài được.

### 5d. Dùng ngoài hiện trường

- Nút **Tải tất cả để dùng ngoại tuyến** ở tab Đã tải, hiện tổng dung lượng; nút xoá bộ nhớ đệm.
- Nút **Gửi nhật ký** ở màn Thông tin: gom 500 dòng log gần nhất của app + `baoCao()` của lớp video + thông tin máy (model, Android, ARCore) thành một tệp `.txt`, mở bảng chia sẻ của Android (gửi Zalo, email). Thay cho `adb logcat` qua USB khi không ở cạnh PC.
- Log app ghi ra tệp xoay vòng trong `persistentDataPath/logs/` (tối đa 1 MB).

### 5e. Build APK trên mây (để sau)

GitHub Actions build được Unity (GameCI) nhưng cần kích hoạt giấy phép Unity trong CI và runner đủ mạnh; build Android với AR Foundation lâu và nặng. Chỉ làm khi thật sự cần build lúc PC tắt. Trước mắt: **cài Unity 6.6 cùng bản trên máy MSI** + dùng chung khoá phát hành (5c) là đủ build ở cả hai máy ⏸.

## 4. Hạn mức gói miễn phí và ước lượng

Firebase Hosting gói Spark: lưu trữ miễn phí tới 10 GB, truyền tải 360 MB/ngày như trên.

| Tình huống | Dung lượng | So với 360 MB/ngày |
|---|---|---|
| 1 máy mở app, tải `catalog.json` | < 1 KB | Không đáng kể |
| 1 lớp 40 học sinh tải đủ 3 gói hiện có | 40 × ~2 MB ≈ 80 MB | Ổn |
| 40 học sinh tải 1 gói có video lưới MP4 (GĐ V3), ví dụ 15 MB | ≈ 600 MB | **Vượt** |
| APK 36 MB × 10 lần cài | 360 MB | **Hết hạn mức** → để APK ở GitHub Releases |

Hệ quả: khi tới GĐ V3 (video MP4 trên Firebase) cần chọn: giữ video trên YouTube, hoặc chuyển lên gói Blaze (trả theo dùng, có hạn mức miễn phí như Spark) ⏸, hoặc bắt học sinh tải trước qua wifi trường. Chưa cần quyết bây giờ.

## 5. Việc thầy cần làm

1. Trả lời Claude Code ở phiên C: dùng dự án mới `arlab-thi-nghiem` (đã tạo). Cho phiên C chạy xong theo tiêu chí 5a.
2. ⏸ Chạy `firebase init hosting:github` trong thư mục `D:\Dev\AR-Experiment\firebase` (cần đăng nhập GitHub trên trình duyệt; chọn repo `ArisuTsuberuku/AR-Experiment`; **không** chọn chạy lệnh build; đồng ý deploy live khi merge vào `main`). Lệnh này tạo khoá và đặt vào GitHub Secrets. Báo lại tên secret nó tạo (dạng `FIREBASE_SERVICE_ACCOUNT_ARLAB_THI_NGHIEM`).
3. ⏸ Đồng ý tạo khoá ký phát hành; chọn chỗ cất (OneDrive riêng tư + trình quản lí mật khẩu).
4. ⏸ Có cài Unity 6.6 (6000.6.9f1) lên máy MSI không.
5. Thử trên SOG06 sau mỗi phiên theo tiêu chí phiếu.

## 6. Prompt cho Claude Code

Dùng khung P0 trong `docs/reports/2026-11-29-phuong-huong-video-5-goc-va-quy-trinh.md` mục 5 (đọc AGENTS → TIEN_TRINH → phiếu, lập kế hoạch, chờ "ok", kiểm, đóng phiên 5 bước). Phần riêng:

### P6 — Nhắn thêm cho phiên C đang chạy

```text
Thầy chọn Firebase Hosting, dự án mới arlab-thi-nghiem (đã tạo, hosting đã chạy). Làm tiếp GĐ 5 theo kế hoạch của em.
Thêm tiêu chí đạt (docs/reports/2026-11-29-van-hanh-lien-tuc-sau-firebase.md mục 3, 5a):
- Thử bằng 4G, tắt wifi: app đọc catalog từ máy chủ.
- Phát hành gói thử thu-phat-hanh 0.0.1 rồi 0.0.2: app không cài lại vẫn thấy nhãn Mới rồi Cập nhật.
- Chế độ máy bay: mở được gói đã tải, báo "Đang dùng bản đã lưu".
- Màn Thông tin: phiên bản app, nguồn danh mục, thời điểm cập nhật danh mục.
Chưa làm GitHub Actions và khoá ký ở phiên này (đã có phiếu riêng).
Gói thử thu-phat-hanh xoá khỏi máy chủ sau khi kiểm xong (hỏi tôi trước khi xoá).
```

### P7 — Phần A: tự động phát hành (GĐ 5b)

```text
Dùng khung P0 với phiếu docs/handoff/2026-11-29-van-hanh-khong-phu-thuoc-may-pc.md, CHỈ làm phần A.
Điều kiện: phiên C đã đóng; thầy đã chạy firebase init hosting:github và báo tên secret. Chưa có thì dừng và báo.
Viết lại workflow do CLI sinh ra cho đúng phiếu (đường dẫn kích hoạt, chạy tools/phat_hanh_goi.py trước khi deploy, entryPoint firebase/).
Thêm các kiểm tra từ chối phát hành vào phat_hanh_goi.py (phiếu mục 3.A) kèm test.
Bỏ firebase/public khỏi git (thêm vào .gitignore, git rm --cached), giữ lệnh chạy tay trên PC.
Kiểm: một commit chỉ sửa docs/ không kích hoạt workflow; một commit tăng phiên bản gói thử thì workflow chạy xanh và catalog trên web.app đổi; một gói cố ý sai thì workflow đỏ, máy chủ giữ bản cũ.
Không in secret ra log, không sửa quyền repo.
```

### P8 — Phần B: khoá ký + kênh cập nhật app (GĐ 5c)

```text
Dùng khung P0 với phiếu docs/handoff/2026-11-29-van-hanh-khong-phu-thuoc-may-pc.md, CHỈ làm phần B.
Trước khi tạo khoá: đưa tôi lệnh keytool định dùng và chỗ cất; tôi tự nhập mật khẩu. Không ghi mật khẩu vào tệp nào; build đọc mật khẩu từ biến môi trường ARLAB_KS_PASS / ARLAB_KEY_PASS, đường dẫn khoá từ config.local.json.
Làm: build dùng khoá phát hành; app.json trên máy chủ (do phat_hanh_goi.py sinh từ PlayerSettings hoặc tools/app.json); app kiểm bản mới khi mở; trang firebase/…/app/ có QR + hướng dẫn cài; script tạo GitHub Release bằng gh release create với APK.
Nâng app lên 0.4.0 (mã 4). Ghi vào mục 6 cách khôi phục nếu mất máy PC (khoá ở đâu, build lại thế nào).
Kiểm: build 0.4.0 → cài → giả lập app.json báo 0.4.1 → dải "Có bản mới" hiện, bấm mở đúng link; aapt xác nhận chữ kí không còn là debug.
```

### P9 — Phần C: dùng ngoài hiện trường (GĐ 5d)

```text
Dùng khung P0 với phiếu docs/handoff/2026-11-29-van-hanh-khong-phu-thuoc-may-pc.md, CHỈ làm phần C.
Tải tất cả để dùng ngoại tuyến (kèm dung lượng, nút xoá đệm); ghi log ra tệp xoay vòng; nút Gửi nhật ký mở bảng chia sẻ Android (tệp .txt: log + baoCao() lớp video + model máy, Android, ARCore).
Kiểm trong Editor (tệp log sinh đúng, giới hạn 1 MB) và chụp giao diện; trên SOG06 thầy thử gửi nhật ký qua Zalo.
```

### Khi PC tắt (đang ở chỗ khác)

- Việc **chỉ đụng dữ liệu** (gói, trang phát, script Python): mở Claude Code trên web (claude.ai/code) với repo GitHub, dùng khung P0 như thường; push xong Actions tự phát hành. Không cần Unity.
- Việc **đụng mã Unity**: làm ở máy có Unity 6.6 + khoá phát hành (PC, hoặc MSI nếu đã cài).

## Nguồn

- Firebase, nối GitHub để deploy Hosting: https://firebase.google.com/docs/hosting/github-integration
- Bảng giá Firebase (hạn mức gói Spark): https://firebase.google.com/pricing
- Action "Deploy to Firebase Hosting": https://github.com/FirebaseExtended/action-hosting-deploy
- Hiện trạng repo và hosting: kiểm trực tiếp trên HOANGLINH-PC, 29/11/2026
