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

## Phát hành (chạy tay trên máy có Firebase CLI đã đăng nhập)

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
