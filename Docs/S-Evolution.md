# Hình thái hạng S

Trong **Xưởng chế tạo → Ghép phi cơ** hoặc **Phi cơ của tôi**, chọn bậc I–IV rồi bấm **Triển khai** để thử chuyển động. Xem trước không tiêu nguyên liệu và không thay đổi bậc vào trận. Bậc I giữ mẫu gốc. Các bậc II, III, IV lần lượt bắt đầu ở cấp 11, 21, 31 sau đột phá. Unity lấy trường `star` của phi cơ trong hồ sơ. Khi không có bậc hợp lệ, game dùng bậc I.

| Phi cơ | II | III | IV và chuyển động |
| --- | --- | --- | --- |
| Xích Ưng | Giáp cửa hút | Hai lưỡi cánh mỗi bên | Ba phiến mỗi bên khép về đuôi khi dùng Huyết Ưng |
| Sao Băng | Đai động cơ và giáp | Sáu ô phóng | Cánh lưỡi liềm và tám lá tản nhiệt mở khi Quá tải hoặc Thiên thạch |
| Thiết Giáp | Giáp mũi | Lõi lục giác và gia cố đầu cánh | Giáp hướng điều khiển từng bên, Bất khuất triển khai cả hai khiên |
| Mirage | Cặp lăng kính | Cung đồng tâm | Mê Cung nâng cặp cung ngoài thành ba quỹ đạo |

Các mẫu thay phần hiển thị, giữ thông số, hitbox và kỹ năng của prefab. Mỗi tệp trong `BlenderSource/Evolution` có tư thế bay ở frame 1, triển khai ở 32–72 và thu lại ở 104. Trong Unity, `SpecialistRig` điều khiển khớp theo trạng thái kỹ năng.

## Tạo lại và kiểm tra

Chạy ở thư mục dự án với Blender 5.3. Lệnh đầu ghi lại 12 tệp Blender và FBX hạng S. Lệnh sau xuất tám góc xem mỗi mẫu vào `Logs/Evolution`.

```powershell
blender -b --factory-startup --disable-autoexec --python-exit-code 1 -P BlenderSource/evolution_s.py
blender -b --factory-startup --disable-autoexec --python-exit-code 1 -P BlenderSource/evolution_studio.py -- all XichUng SaoBang ThietGiap Mirage
```

Trong Unity, chạy **BayBay → Validate aircraft evolution** để kiểm tra cả S và SSR. Dùng `BayBay.EditorTools.EvolutionCheck.BuildTest` để kiểm tra và build Windows Development. Các lệnh sau dùng thư mục ảnh đã tạo, khi chưa đăng nhập và chơi ngoại tuyến. Chỉ số 0, 1, 2, 13 tương ứng bốn phi cơ theo thứ tự trong bảng.

```powershell
Builds/Test/BayBay.exe -batchmode -summonTest Logs/S_QA -evolutionTest
Builds/Test/BayBay.exe -batchmode -autotest Logs/S_QA -plane 0 -form 4 -camera 1 -kitdemo 1 -mode 0
```
