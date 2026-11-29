# Firebase — nơi đặt gói thí nghiệm

Dự án `arlab-thi-nghiem` (tên hiển thị "AR Lab", gói miễn phí Spark), tạo ngày 29/11/2026 theo quyết định của thầy. Địa chỉ: `https://arlab-thi-nghiem.web.app`.

```
/catalog.json                 Danh mục thí nghiệm (docs/05 mục 5), không lưu đệm
/phat5goc.html                Trang phát video 5 góc của app, không lưu đệm
/<mã>/<phiên bản>/            Một phiên bản gói, lưu đệm 1 năm: muốn đổi nội dung thì tăng "version"
    experiment.json
    model/scene.glb
    media/thumb.png
```

`firebase/public/` do script dựng ra, không vào git.

## Phát hành (chạy tay trên máy có Firebase CLI đã đăng nhập)

```powershell
python tools/phat_hanh_goi.py               # dựng firebase/public + kiểm, chưa đẩy lên
python tools/phat_hanh_goi.py --trien-khai  # dựng, kiểm, firebase deploy, tải lại để đối chiếu
```

Script dừng (không phát hành) khi gói thiếu trường bắt buộc, `id` khác tên thư mục, `version` / `minAppVersion` sai dạng `x.y.z`, `status` lạ, thiếu tệp mô hình, GLB quá 10 MB, hoặc phiên bản đã có trên máy chủ mà nội dung khác.

App đọc `catalog.json` mỗi lần mở; gói mới hiện nhãn **Mới**, phiên bản mới hiện **Bản cập nhật**, không cần cài lại app.

Giới hạn hiện tại: mỗi lần deploy thay cả trang, nên máy chủ chỉ giữ phiên bản mới nhất của mỗi gói. Máy đã tải bản cũ vẫn dùng được nhờ bản lưu trong máy.

Quay lại bản trước: Firebase console → Hosting → lịch sử phát hành → Rollback.

Không đưa khoá dịch vụ, token vào repo.
