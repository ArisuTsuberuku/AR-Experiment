# Firebase — nơi đặt gói thí nghiệm

Dự án `arlab-thi-nghiem` (tên hiển thị "AR Lab", gói miễn phí Spark), tạo ngày 29/11/2026 theo quyết định của thầy. Địa chỉ: `https://arlab-thi-nghiem.web.app`.

```
/catalog.json                 Danh mục thí nghiệm (docs/05 mục 5), không lưu đệm
/phat5goc.html                Trang phát video 5 góc của app, không lưu đệm
/app.json                     Kênh cập nhật app (chép từ tools/app.json), không lưu đệm
/<mã>/<phiên bản>/            Một phiên bản gói, lưu đệm 1 năm: muốn đổi nội dung thì tăng "version"
    experiment.json
    model/scene.glb
    media/thumb.png
```

`firebase/public/` do script dựng ra, không vào git.

## Phát hành tự động (GitHub Actions)

Sửa gói trong `experiments/` (nhớ tăng `version`), commit, push lên `main`. Workflow `.github/workflows/phat-hanh.yml` tự chạy khi push có đổi `experiments/**`, `tools/phat_hanh_goi.py`, `tools/video-5-goc/**`, `tools/app.json` hoặc `firebase/firebase.json`: chạy test → `phat_hanh_goi.py --kiem-tra` → deploy kênh live. Không cần máy PC này.

- Xem lần chạy: github.com → repo → tab **Actions** → "Phát hành gói". Dấu xanh: đã lên máy chủ. Dấu đỏ: mở lần chạy, bước "Dựng firebase/public và kiểm gói" in lí do (tiếng Việt); máy chủ giữ bản cũ.
- Chạy tay: tab Actions → "Phát hành gói" → **Run workflow**.
- Khoá: secret `FIREBASE_SERVICE_ACCOUNT_ARLAB_THI_NGHIEM` (tài khoản dịch vụ chỉ có quyền Firebase Hosting admin), do `firebase init hosting:github` tạo ngày 29/11. Không chép khoá này ra đâu khác.
- Pull request (nếu có) được deploy lên kênh xem trước, link hiện trong PR, hết hạn sau 7 ngày.

## Phát hành tay (máy có Firebase CLI đã đăng nhập)

```powershell
python tools/phat_hanh_goi.py --kiem-tra    # dựng firebase/public + kiểm, chưa đẩy lên
python -m unittest tools/test_phat_hanh_goi.py  # test các quy tắc từ chối
python tools/phat_hanh_goi.py --trien-khai  # dựng, kiểm, firebase deploy, tải lại để đối chiếu
```

Script dừng (không phát hành) khi một gói:

- thiếu trường bắt buộc (gồm `scene`), hoặc `id` khác tên thư mục;
- `version` / `minAppVersion` sai dạng `x.y.z`, hoặc `status` lạ;
- thiếu tệp mô hình, hoặc có tệp > 20 MB;
- phiên bản đã có trên máy chủ mà nội dung khác;
- là phiên bản `draft` mới mà chưa ghi `"publish": true`.

Script cũng dừng khi không đọc được danh mục trên máy chủ, để không bỏ qua bước so phiên bản. GLB trên 10 MB chỉ bị cảnh báo.

App đọc `catalog.json` mỗi lần mở; gói mới hiện nhãn **Mới**, phiên bản mới hiện **Bản cập nhật**, không cần cài lại app.

Giới hạn hiện tại: mỗi lần deploy thay cả trang, nên máy chủ chỉ giữ phiên bản mới nhất của mỗi gói. Máy đã tải bản cũ vẫn dùng được nhờ bản lưu trong máy.

Quay lại bản trước: Firebase console → Hosting → lịch sử phát hành → Rollback.

Không đưa khoá dịch vụ, token vào repo.

## Cài đặt từ xa trong `app.json` (không cần cài lại app)

Ngoài các trường của kênh cập nhật (`phienBan`, `maPhienBan`, `toiThieu`, `url`, `ghiChu`), `tools/app.json` có thêm cài đặt app đọc mỗi lần mở (từ bản 0.5.1):

| Trường | Giá trị | Tác dụng |
|---|---|---|
| `videoGhepAR` | `tren` (mặc định), `sau`, `an3D` | Vị trí màn chiếu video trong Ghép AR. `tren`: video **trước** mô hình 3D, luôn vẽ đè lên (xem rõ chi tiết video). `sau`: video lùi ra **sau** mô hình (góc Trên: nằm dưới đáy), mô hình 3D đứng trước video — lồng 3D vào thí nghiệm thật. `an3D`: tạm ẩn mô hình 3D. Người dùng tự chọn trong app (bảng Ghép AR hoặc nút "Video: trước/sau 3D") thì lựa chọn đó được giữ. |

Sửa `tools/app.json`, commit, push `main` → workflow đưa lên máy chủ; app áp dụng ở lần mở Ghép AR kế tiếp. App cũ bỏ qua trường lạ, không lỗi.
