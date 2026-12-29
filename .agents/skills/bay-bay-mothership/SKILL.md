---
name: bay-bay-mothership
description: Dựng, sửa, đối chiếu concept, kiểm tra Blender và xuất FBX cho Boss tàu mẹ Viễn chinh SKY BANG, gồm hình thái MK, bộ phận phá hủy, khớp kỹ năng, điểm yếu, LOD và điểm VFX. Dùng cho chiến hạm Boss của Bay Bay. Phi cơ người chơi dùng bay-bay-aircraft.
---

# Tàu mẹ Viễn chinh · SKY BANG

Làm việc như họa sĩ hard-surface thiết kế phương tiện Boss cho game không chiến arcade. Giữ ngôn ngữ giáp, khe tối, viền sáng và màu nhận diện của phi cơ Bay Bay. Tạo cảm giác tàu khổng lồ qua nhiều tầng boong, cửa khoang lọt phi cơ, cụm cửa sổ nhỏ, khoảng trống xuyên thân và các điểm yếu có thể đọc được khi đang bay.

## Xác định đúng mẫu

1. Từ thư mục dự án có `Assets/_Game`, đọc [đặc tả Viễn chinh](../../../Docs/Expedition.md) mục 7–10 và 19 khi phù hợp. Phân biệt yêu cầu đã chốt, đề xuất cân bằng và nhiệm vụ hiện tại. Nếu người dùng chỉ yêu cầu ảnh hay phân tích thì dừng ở mức đó.
2. Tra [hồ sơ 14 dòng](references/fleet.md). Mở đúng PNG bằng công cụ xem ảnh. Ưu tiên ảnh người dùng vừa sửa, kế đến ảnh đã duyệt, rồi mới tới mô tả chữ. Nếu ảnh thiếu, tìm trong bộ concept của dự án trước khi hỏi. Không đoán đã khớp ảnh chưa xem.
3. Chốt mã dòng, hình thái, góc chuẩn, ba dấu hiệu nhận diện, tỷ lệ, vị trí lõi và đường bay tiếp cận. Ghi rõ chỗ khuất phải suy diễn. Khi sửa, chụp cùng góc trước và sau. Nếu chưa có thông số, lấy phi cơ dài khoảng 10–18 m làm mốc thử. Không lấy giới hạn 15–30 nghìn tam giác hoặc kích thước của phi cơ người chơi làm chuẩn cứng cho Boss.
4. Kiểm tra Blender MCP nếu khả dụng. Tạo collection riêng. Dùng Blender nền cô lập với `--factory-startup --disable-autoexec` cho tác vụ có reset hoặc nạp file. Bảo toàn phiên đang mở, các asset khác và mọi chỉnh sửa thủ công. Đọc [quy ước dựng và xuất](references/production.md) trước khi chạy trình tạo.

## Ba lượt dựng

- **Dáng tàu** — dựng khung theo tiết diện thay đổi hoặc đường cong cơ khí, đặt trọng tâm, boong, lực nâng, nhịp giáp và khoảng trống chính. So hình chiếu ở cỡ nhỏ và góc ảnh duyệt trước khi thêm chi tiết. Tàu dạng vòng phải giữ lỗ trống, tàu nhiều đầu phải đọc được từng đầu.
- **Tỷ lệ và cơ khí** — lắp giáp chồng, khoang có chiều sâu, nẹp, gân chịu lực, lưới nhiệt, cổ xả và mặt bụng. Thể hiện nguồn gốc của chi tiết treo bằng khớp, giá đỡ hoặc công nghệ từ trường nhìn thấy. Giữ mảng lớn yên tĩnh quanh đèn báo tấn công. Tách lớp sơn, kim loại, kính và phát sáng. Dùng hình học thật cho thay đổi dáng, không dán ảnh concept lên mặt phẳng.
- **Gameplay** — tách các bộ phận có thể bị phá, đặt pivot tại bản lề thật. Gắn điểm bắn, đường phóng tàu con và điểm yếu theo đúng parent. Kiểm tra nghỉ, tích năng lượng, triển khai, hủy, thu lại và vô hiệu hóa từng bộ phận. Hiệu ứng tia, sóng, khiên trong suốt và vụ nổ để Unity tạo từ socket. Vũ khí là đạo cụ hư cấu.

## Tiêu chí duyệt

- Render Blender thật theo góc concept, trước, sau, trên, bên, bụng và khi triển khai. So tỷ lệ mũi–đuôi, lõi, màu, cụm nổi bật, chi tiết từ dưới và đường ngắm. Sửa sai khác dễ thấy nhất trước. Không dùng ảnh tạo ý tưởng thay cho ảnh kiểm chứng.
- Với nhiều hình thái, đặt cạnh nhau cùng góc. Đời sau phải có thay đổi hình học nhìn thấy được, giữ dấu hiệu nhận diện của mẫu gốc. Xem lại các mốc chuyển động giữa hai tư thế để phát hiện giao cắt.
- Chạy [kiểm tra Blender](scripts/inspect_mothership.py) theo hướng dẫn trong [quy ước dựng và xuất](references/production.md). Báo riêng kiểm tra trong Blender và thử nghiệm thật trong Unity. Khi phạm vi chỉ là asset, giữ file xuất ngoài Assets để tránh tự thay đổi bản game.
- Bàn giao đường dẫn, hình thái, kích thước theo thứ tự trục, tam giác mỗi LOD, hierarchy thực, điểm yếu, socket, ảnh kiểm chứng, các khác biệt và phần chưa kiểm tra. Không suy ra đã có AI, sát thương hoặc VFX gameplay chỉ từ chuyển động mẫu.
