# Quy ước sản xuất tàu mẹ

## Đầu vào và đầu ra

Chạy các lệnh từ gốc repo `bay-bay`. Thay `blender` bằng đường dẫn Blender cài tại máy nếu chưa có trong PATH. Dữ liệu gốc của phi cơ người chơi ở `BlenderSource/Fleet` và `BlenderSource/Flight14`. Dùng để so tỷ lệ, màu vật liệu và ngôn ngữ giáp. Giữ nguyên bản gốc.

Trình dựng riêng ở [BlenderSource/motherships.py](../../../../BlenderSource/motherships.py). Xem danh sách `DESIGNS` đã đăng ký trước khi chọn chỉ số. Đối số số là thứ tự trong hồ sơ, t1–t5 là hình thái. Chỉ chạy với đúng phạm vi được giao. Lệnh sau ghi lại một mẫu, gồm cả các tệp trùng tên. Kiểm tra thay đổi của người dùng và dùng bản sao khi nguồn có chỉnh sửa tay.

```powershell
blender -b --factory-startup --disable-autoexec --python-exit-code 1 -P BlenderSource/motherships.py -- 1 t1
```

Đầu ra mặc định ở `BlenderSource/Motherships/<dòng>/`. Giữ file Blender chỉnh sửa được, PNG dựng thật, JSON mô tả các khớp và FBX theo từng LOD. Cờ `draft` chỉ phù hợp thử riêng trong bản sao vì sẽ ghi đè JSON bằng số liệu một mức. Khi cần giữ phiên bản cũ, tạo bản thay thế trong thư mục riêng.

## Kết cấu và trục

- Collection `BOSS_<số>_<dòng>_<đời>` chứa `Root/Hull`. Đặt tháp chỉ huy, lõi `Core`, giáp rời, cửa, động cơ và tháp pháo dưới thân hoặc cụm chịu lực tương ứng. Radar thuộc tháp. Nòng thuộc bệ. Cửa thuộc khoang. Tránh mã trùng, kể cả khi có hai cầu chỉ huy. Giữ nguyên tên giữa các LOD của một hình thái.
- Đơn vị mét. Blender +Y trước, +Z lên, trái là −X. JSON dùng vị trí Blender cục bộ và góc Euler theo độ, kích thước rộng X × dài Y × cao Z. Nếu cấu hình đặt kích thước theo trục dài nhất, ghi rõ thay vì gọi nó là chiều dài Y.
- Tách vị trí bản lề và tâm điểm yếu. `Weak_<tên>` con trực tiếp của khối nhận sát thương. Dời điểm ngắm ra phần thân nhìn thấy nếu pivot nằm sâu trong cơ cấu. `Muzzle_*` theo nòng, `Launch_*` theo khoang, `Exhaust_*` theo động cơ, `FX_*` theo nguồn. `Camera_Target` định tâm và `Forward` kiểm tra hướng.
- Chuyển động mẫu của trình dựng dùng frame 1 nghỉ, 32 triển khai, 64 giữ, 96 hồi. Tự xem frame giữa, đặc biệt cửa khoang, tay máy, vành và laser. Lưu pose nghỉ trước khi xuất. Với file khác dùng frame thực tế và tham số `--attack`.
- Nếu có trạng thái phá hủy, gắn mesh hỏng và các điểm phát khói theo cùng parent. Khi chưa làm, báo rõ chỉ có khớp tách và điểm yếu. Dữ liệu `collider` trong JSON là tâm và kích thước hộp cục bộ tham khảo. Dùng collider ghép cho vành, khoang và khe hở. Không chặn đường bay bằng một hộp bao cả lỗ.
- Đối chiếu [bộ xuất phi cơ](../../../../BlenderSource/export_specialists.py). Với dữ liệu ở tư thế nghỉ chỉ có tịnh tiến, chuyển vị trí sang FBX bằng `(-x,z,y)`, `use_space_transform=False` và `FBX_SCALE_ALL` đúng một lần. Với khớp có xoay sẵn, đổi toàn bộ cơ sở biến đổi. FBX trong pipeline này xuất tư thế nghỉ. Chuyển động mẫu lưu trong .blend. Không suy ra rằng animation clip đã nhập vào Unity.
- LOD0 giữ giáp, khe, lòng động cơ và bộ phận lớn. LOD1 giảm cạnh bo, vòng nhỏ, số mặt tròn. LOD2 bỏ chi tiết nhỏ và giữ hình bao, đèn, điểm yếu, pivot. Không dùng giảm lưới toàn cục làm hỏng khớp. Kiểm tra từng mức đều ít tam giác hơn mức trước.

## Kiểm tra không ghi ngược file Blender

```powershell
blender -b --factory-startup --disable-autoexec --python-exit-code 1 -P .agents/skills/bay-bay-mothership/scripts/inspect_mothership.py -- --lods --views Logs/ShipAudit BlenderSource/Motherships/Goliath/01_Goliath_MK1.blend
blender -b --factory-startup --disable-autoexec --python-exit-code 1 -P .agents/skills/bay-bay-mothership/scripts/inspect_mothership.py -- --lods BlenderSource/Motherships/Goliath
```

Lệnh nhận một hay nhiều đường dẫn file hoặc thư mục. Mỗi dòng `MOTHERSHIP` có JSON kích thước, số tam giác mesh đã áp modifier, số mesh, socket, khớp chuyển động và lỗi. Kiểm tra đơn vị, tên, khớp, parent, vật liệu, cạnh hở, đỉnh rời, tư thế hồi và đối chiếu manifest nếu có. `--lods` kiểm tra manifest giảm dần và sự hiện diện các FBX. `--views` dùng camera, ánh sáng có sẵn để ghi sáu PNG vào thư mục chỉ định. Tránh trùng thư mục ảnh khi so hai phiên bản cùng tên.

Lệnh không phát hiện tất cả giao cắt và không chứng minh Unity đã nhập đúng. Nếu triển khai game, kiểm tra prefab với camera người chơi, kích thước thật, +Z trước, +Y lên, trái/phải, lớp phát sáng, điểm VFX, từng khớp và chuyển LOD. Đo lại chi phí khi có ba người chơi và nhiều tàu con.

## Nhập ngược FBX trong Blender 5.3

Chạy [check_fbx.py](../scripts/check_fbx.py) trong phiên nền riêng sau khi xuất. Lệnh nhận thư mục chỉ chứa các manifest của tàu hoặc danh sách tệp JSON. Kiểm tra số tam giác thực, parent, vị trí khớp, hướng Forward trong hệ trục FBX và vị trí socket giữa ba LOD. Các phép so sánh dùng hệ trục của Root. Script tạo scene rỗng mỗi lần nhập và không lưu thay đổi.

```powershell
blender -b --factory-startup --disable-autoexec --python-exit-code 1 -P .agents/skills/bay-bay-mothership/scripts/check_fbx.py -- BlenderSource/Motherships/Goliath
```
