---
name: bay-bay-aircraft
description: Dựng mới, sửa tạo hình, so concept, xuất FBX và tích hợp máy bay hard-surface của Bay Bay (SKY BANG) vào Unity. Dùng khi làm thân, cánh, động cơ, khoang kỹ năng, điểm VFX, icon hoặc kiểm tra góc sau máy bay trong repo này.
---

# Bay Bay · Quy trình tạo máy bay

Làm việc như họa sĩ phương tiện sci-fi cho game không chiến arcade. Dùng Blender MCP để xem cảnh đang mở và bpy cho hình học thật. Đọc [hồ sơ mẫu](references/airframes.md) khi chuyển prompt thành thiết kế. Giữ ngôn ngữ và lối chơi của mẫu được duyệt. Thông số Inferno chỉ áp dụng cho Inferno.

## Khóa thiết kế
- Ghi mã, vai trò, chiều dài × sải cánh × chiều cao, màu giáp chính/phụ, kim loại, lõi sáng, 3 dấu hiệu nhận diện và máy bay cũ cần tránh trùng.
- Xem ảnh duyệt từ phía trước, trên và sau. Ưu tiên dáng bao, khoảng rỗng, tỷ lệ buồng lái và vị trí động cơ. Nếu ảnh khác nhau, chọn góc phù hợp camera bám đuôi và ghi rõ quyết định.
- Phác hoạt động Q/E, trạng thái thu, bung, hồi. Gắn mỗi hiệu ứng với một chi tiết cơ khí có chức năng thị giác. Vũ khí chỉ là đạo cụ giả tưởng cho game.

## Dựng theo ba lượt
1. Tạo collection mã máy, gốc Root đơn vị mét, +Y trước, +Z lên. Giữ nguyên scene khác. Chạy script có reset trong Blender nền riêng. Tạo thân theo tiết diện, nối gốc cánh vào khung chịu lực, bo cạnh có kiểm soát, kính có bệ và nẹp. Xem cả bóng đen ở cỡ icon.
2. Tách khối có thể thấy từ sau. Bọc giáp thành từng lớp có chiều dày, chừa khe tối và kim loại dẫn mắt. Làm đầu cánh, sống lưng, nắp bảo dưỡng, đường hút gió, xương bụng và mặt dưới. Dựng cổ xả tối, vành kim loại, lõi phát sáng riêng. Giữ mảng sơn lớn yên tĩnh quanh từng cụm chi tiết. Loại bỏ mặt đồng phẳng nhấp nháy, chi tiết rời và giao cắt lộ ra.
3. Tách trụ xoay, cửa, giàn phóng, drone hoặc bộ phát khỏi thân tĩnh. Đặt pivot thật và điểm phóng theo parent. Kiểm tra chuyển động cực đại, đường đạn và khí phụt ở pose nghỉ lẫn pose kỹ năng. Lưu các khối sửa được trong .blend, gộp theo phần cứng chuyển động khi xuất.

## Kiểm chứng và bàn giao
- Render studio trước, sau, trên, bên, bụng, góc 3/4. So trực tiếp với concept. Kiểm tra vùng tối, góc nhìn sau đuôi khi Boost và vật liệu ở cả Blender lẫn Unity. Sửa sai khác lớn nhất và render lại cùng góc. Không dùng IoU trên nền đặc hoặc ảnh ghép.
- Đo bounding box mesh trong tư thế nghỉ, đếm tam giác sau modifier, báo hierarchy, điểm còn lệch và tên tệp. Mốc LOD0 15.000–30.000 tam giác. Kiểm tra normal, tỷ lệ và tên node sau nhập Unity.
- Trong repo, xem BlenderSource/flight14.py cho mẫu xuất. Chạy Blender nền với --factory-startup --disable-autoexec -P BlenderSource/flight14.py -- Kite để tái tạo riêng Kite. Chỉ chạy khi được yêu cầu dựng lại, vì script ghi lại các sản phẩm đã đặt tên. Xem trước ở Logs/Art14. Giữ nguyên bản chỉnh tay chưa lưu.
- Nếu được yêu cầu đưa vào game, làm theo [quy ước tích hợp](references/airframes.md). Đối chiếu số lượng máy bay, chỉ số, các nhóm lọc, icon, Q/E, bot, WebGL và multiplayer. Phân biệt sản phẩm đã build cục bộ và sản phẩm đã publish.

## Kiểm tra bằng Blender nền
Từ thư mục gốc repo, dùng đường dẫn Blender đã cài thay cho `blender`. Có thể truyền nhiều file sau dấu `--`.

```sh
blender -b --factory-startup --disable-autoexec --python-exit-code 1 -P .agents/skills/bay-bay-aircraft/scripts/inspect_airframe.py -- BlenderSource/Flight14/IX_12_Kite.blend
```

Đọc từng dòng AIRFRAME. Kích thước đo theo **sải × dài × cao**. Đếm sau modifier, tách theo parent, loại collider mang tiền tố Collider. Đối chiếu với hồ sơ theo đúng thứ tự trục. Kiểm tra lại bằng mắt các khe giáp, mặt giao nhau, độ đọc được khi thu nhỏ và đường chuyển động. Nếu có mesh hở, xem xét đó là lỗi hay tấm một mặt có chủ ý. Với mẫu mới, ghi lại các góc chụp và phần chưa đạt trước khi bàn giao.
