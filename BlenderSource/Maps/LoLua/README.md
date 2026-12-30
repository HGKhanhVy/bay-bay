# Lò Lửa trong Unity

Từ thư mục này, chạy Blender ở chế độ nền để xuất lại địa hình sau khi sửa tệp nguồn.

```sh
blender -b SKY_BANG_06_LoLua.blend -P export_unity.py
```

- Tệp xuất là `Assets/_Game/Resources/FreeFlight/Caldera.bytes`. Giữ tên nhóm vật liệu và tiền tố đối tượng trong `classify` để phân biệt đá, dung nham, thác và trang trí.
- Mỗi điểm (x, y, z) trong Blender thành (x, z + 140, y) trong Unity. Kênh alpha của màu đỉnh lưu mã bề mặt cho `Basalt.shader`. Unity tự tạo tia lửa, khói và đá phun.
- Đường bay mẫu nằm trong `Clearance.json`. Nếu dịch chuyển cửa hang, cập nhật cả tọa độ thử trong `TrialFlightTest.cs` và điểm xuất phát trong `TrialFlight.cs`.
- Trong bản Development Build, dùng `-autotest <thư_mục_ảnh> -camera 1 -trial Volcano -plane 0` hoặc `-autotest <thư_mục_ảnh> -camera 1 -trial Islands -plane 3`. Kiểm tra dòng `TRIAL RESULT True` trong log Unity.

Trong game, chọn **Luyện tập → Bay thử map**. Phím **R** đưa phi cơ về điểm đầu. Phím **F** bật hoặc tắt bài tập né tên lửa ở Lò Lửa. Chọn **Esc → Đổi bản đồ** để quay lại.
