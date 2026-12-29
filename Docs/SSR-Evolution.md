# Hình thái SSR trong Bay Bay

Chọn **Xưởng chế tạo → Ghép phi cơ** hoặc **Phi cơ của tôi**. Với Phantom X, Seraph hoặc Inferno, thanh I–V xem thử hình thái và nút Triển khai / Thu gọn thử các khớp. Lựa chọn này chỉ thay đổi mẫu trưng bày. Nâng cấp, ghép, chi phí và điều kiện đột phá vẫn lấy theo hồ sơ thật.

Bậc I dùng prefab có sẵn. Bậc II–V được mở khi server xác nhận đột phá, tương ứng các cấp 11, 21, 31, 41. Unity lấy `PlayerAircraftDTO.star` của phi cơ đang sở hữu. Bản xem trước, cấp một nhánh, số bản phụ và số mảnh đều không quyết định hình thái vào trận. Gacha vẫn trả mẫu gốc. Ảnh thẻ tĩnh và mảnh giữ biểu tượng theo loại máy.

## Nguồn và khớp

Tệp gốc nằm trong `BlenderSource/Fleet`. Trong `BlenderSource/Evolution`, mỗi file có nhóm `Root/Evolution_Tn` cùng các khớp gốc. Frame 1 là bay thường, 32–72 là tư thế triển khai, 104 thu lại. Đây là hoạt cảnh duyệt cơ khí. Game áp dụng thời lượng từng kỹ năng qua `SpecialistRig`.

| Phi cơ | II | III | IV | V |
| --- | --- | --- | --- | --- |
| ST-03 Phantom X | Giáp vai và tinh thể | Cánh móc | EclipseArc, hai lưỡi trượt | EclipseFore/Aft, bốn lưỡi và lõi hình thoi |
| SP-06 Seraph | Vành kép, ụ drone | ChoirTail, vòng nâng drone | AegisDisc, 3 phiến mỗi bên | AegisHalo, 5 phiến mỗi bên |
| BM-05 Inferno Compact | Giáp vai, lưới nhiệt | CinderHatch, hai khoang tổ ong | CinderLever/Rack, bốn giàn nâng | Furnace, lõi nhiệt và giàn phát xung |

Inferno dùng thân Compact như bậc I. Cả năm bậc giữ hai đèn mũi, bốn cụm quạt tròn và sáu tấm cánh thu dưới bụng. Kích thước khi thu cánh là 9,471 × 18 × 4,5 m (rộng × dài × cao). Lệnh `blender -b --factory-startup --disable-autoexec --python-exit-code 1 -P BlenderSource/evolution.py -- Inferno` tạo lại riêng bốn bậc II–V.

Đơn vị mét. Blender +Y trước, +Z lên. Bộ xuất dùng cùng hệ trục và bảng vật liệu với export_specialists.py. Mesh tĩnh gộp vào Hull, các phần còn lại theo trục quay. Phần chuyển động dùng chung vật liệu Toon. Unity giữ transform gốc Model, hitbox và bộ điều khiển của prefab. Máy khách gửi thêm bậc hiển thị ở cuối bản tin Ready, chủ phòng chuyển tiếp ở cuối Room/Start/Back. Đây là dữ liệu mỹ thuật do client báo, chỉ chấp nhận bậc 1–5 của ba mã SSR và 1–4 của [bốn mã S](S-Evolution.md). Bản tin cũ thiếu dữ liệu sẽ dùng bậc I. Kiểm tra quyền sử dụng phi cơ và cách tính chỉ số giữ nguyên.

## Dựng và kiểm tra

Chạy từ gốc repo trong Blender nền. Lệnh dựng ghi lại các biến thể được chọn và các FBX tương ứng. Bỏ danh sách cuối để dựng đủ 12 biến thể. Lệnh render dưới đây tạo tám góc cho mỗi biến thể trong Logs/Evolution.

```powershell
blender -b --factory-startup --disable-autoexec --python-exit-code 1 -P BlenderSource/evolution.py -- PhantomX5 Seraph5 Inferno5
blender -b --factory-startup --disable-autoexec --python-exit-code 1 -P BlenderSource/evolution_studio.py -- all T2 T3 T4 T5
```

Trong Unity, chạy **BayBay → Validate aircraft evolution**. Kiểm tra cả 31 mẫu S và SSR, chiều trục, vật liệu, pháp tuyến, điểm VFX, số tam giác, chuyển động và tư thế thu lại. Có thể dùng `-executeMethod BayBay.EditorTools.EvolutionCheck.BuildTest` để kiểm tra rồi build Windows Development. Các lệnh thử dưới đây dùng bản Development và thư mục ảnh có sẵn.

```powershell
BayBay.exe -batchmode -summonTest C:/Temp/SSR -evolutionTest
BayBay.exe -batchmode -autotest C:/Temp/SSR -plane 9 -form 5 -camera 1 -kitdemo 1 -mode 0
```

Đổi chỉ số phi cơ thành 8, 9 hoặc 10 và chế độ thành 0, 1 hoặc 2. Tùy chọn thử hình thái chỉ hoạt động trong AutoTest khi chưa đăng nhập và chơi ngoại tuyến.
