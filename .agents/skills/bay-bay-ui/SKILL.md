---
name: bay-bay-ui
description: Thiết kế, triển khai và rà soát giao diện Bay Bay (SKY BANG) trong Unity uGUI và trang tải WebGL. Dùng cho màn hình, hộp thoại, HUD, trạng thái tương tác, bố cục và kiểm thử hiển thị tiếng Việt của dự án.
---

# Bay Bay UI

## Điểm vào
Đọc Assets/_Game/Scripts/FlightUI.cs và phần HUD tương ứng. Menu dựng bằng C# trong các partial HUD. ModeMenu.cs quản lý MenuStep, SetStep, Back và FitMenu. Giữ tên GameObject có liên quan đến AutoTest, callback, điều kiện chờ server và quyền thao tác. Không đặt logic giao dịch trong hiệu ứng. Dùng Arena/ArenaMenu.cs làm mẫu thẻ chế độ, WorkshopScreen.cs cho bảng dữ liệu và xem phi cơ.

## Quy ước
- Menu 1920 × 1080 thu đồng đều bằng FitMenu. Arena có không gian riêng 1672 × 941. Chú ý Rect đặt pivot theo anchor. Đặt nền tràn qua Cover, nội dung ở trong layout, mở popup trên cùng, khóa nhấp xuyên. Màn trận dùng canvas trực tiếp, tính cả tỉ lệ ngoài 16:9.
- Dùng FlightUI và các hàm chung BtnSmall, Wire, Sheet, FitLabel. Nền navy, viền thép, chọn cyan kèm dấu chọn hoặc nhãn, vàng cho hành động chính, nền trầm và lý do cho trạng thái khóa. Giữ màu đội, độ hiếm, cảnh báo và minh họa đặc trưng. Chỉ đổi màu nền sẽ không đủ nếu nút có lớp ảnh con che kín.
- Thanh đầu có quay lại và tên màn bên trái, tiện ích bên phải. Nút thoát trận ghi rõ Rời phòng. Dùng Phi cơ, Luyện tập, Bay thử bản đồ, Ghép trận, Luật ngẫu nhiên. Nhà máy dùng Quay, Xưởng dùng Ghép và Nâng cấp.
- Dùng TextMeshProUGUI và TMP_InputField với Be Vietnam Pro SDF và ký hiệu FlightSymbols. Tạo lại atlas bằng BayBay/UI/Bake Vietnamese SDF khi thêm ký tự. Nghiêng tiêu đề ngắn. Cỡ tham khảo theo đơn vị thiết kế 20–22 cho nhãn, 24–28 cho nội dung chính, 32–40 cho tiêu đề. Txt và FitLabel dùng trực tiếp đơn vị thiết kế, scale của RectTransform bằng 1. Giữ UI ở độ phân giải màn hình, chỉ áp dụng renderScale cho cảnh 3D. Kiểm tra cả bốn cỡ giao diện từ 90% đến 125% và DPR 2 trên WebGL. Kiểm tra dấu và xuống dòng với tên dài. Đặt chỉ dẫn HUD trên nền tối cục bộ, giữ vùng ngắm thông thoáng.
- Chuyển động dùng thời gian thực khi tạm dừng. Chỉ phản hồi thao tác hợp lệ. Giữ nguyên thứ tự con nếu có GetChild hoặc GetComponentInChildren. Kiểm tra lớp phủ đóng bằng Esc và nút bấm, không cho gửi lặp.

## Kiểm thử theo phạm vi
Xem luồng trước và sau màn thay đổi, đủ và thiếu vật phẩm, danh sách 14 phi cơ, đội 1v1 và 5v5, tên dài, lúc chờ mạng. Kiểm tra 960 × 540, 1280 × 720, 1920 × 1080 và khung rộng khi phù hợp. Dùng ProjectBuilder.BuildTest với AutoTest và ảnh mới trong Logs. Bản chơi dùng ProjectBuilder.BuildStaged rồi đối chiếu Windows/BayBay.exe cạnh Launcher. WebGL dùng Assets/WebGLTemplates/BayBay/index.html. Ghi rõ phần thực sự đã chạy, phân biệt kiểm thử cục bộ với phát hành.
