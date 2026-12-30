# Khe Băng Bắc Cực · SKY BANG

**Luyện tập → Bay thử map → Khe Băng Bắc Cực → Chọn phi cơ → Bay thử**

Có thể lao qua khe giữa theo cả hai hướng. Từ trên 187 m, hạ mũi khi gần tâm, xuyên mặt băng ở 180 m rồi xuống dưới 145 m. Luồng khí hồi đầy năng lượng và tăng tốc 30% trong 2,4 giây. Ngóc lên sau khi xuyên để tránh các đảo bên dưới.

Bấm F để tập né radar. Mỗi 10 giây trạm quét một lần. Phi cơ lộ diện có 3 giây để cắt tầm nhìn trước khi trạm phóng tên lửa. Có thể dùng mái băng để cắt khóa khi tên lửa đang bay. R đưa phi cơ về vị trí đầu. Esc mở menu đổi bản đồ.

## Dựng lại

- Dùng Blender 5.3.1 chạy nền, từ thư mục này chạy `blender -b --factory-startup --python-exit-code 2 -P bake.py`. Đây là công cụ tạo lại tệp nguồn, ghi đè bản blend và ảnh render cùng tên. Sao lưu các chỉnh sửa thủ công trước.
- Camera 03 dùng phối cảnh cố định 1672 × 941. Mặt băng ở Z = 180 m. Bộ xuất chuyển (X, Y, Z) thành (X, Z, Y), lưu màu từng góc và chỉ số bề mặt trong Rift.bytes.
- Bộ xuất đọc các nhóm 01 đến 06. Nhóm 05 nằm ngoài phạm vi bay. Nhóm 90–92 chỉ phục vụ ảnh minh họa, gồm phi cơ mẫu, máy quay và hiệu ứng ánh sáng. Trong Unity, phi cơ do người chơi chọn.
- Đồng bộ BacCuc.png thành Preview.png và Dawn.png vào Assets/_Game/Resources/FreeFlight/Arctic. Chạy bản Development Build với `-autotest <thư_mục_ảnh> -camera 1 -trial Arctic -plane 0` để thử hai tầng, radar, né tên lửa và đường bổ nhào.
