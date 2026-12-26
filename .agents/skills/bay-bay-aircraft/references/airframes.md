# Hồ sơ máy bay và xuất game

## Mẫu chuẩn BM-05 Inferno
Máy bay ném bom hạng nặng kiểm soát khu vực, 18 × 20 × 4,5 m. Thân dày, cockpit gia cường, gốc cánh hòa vào thân, cánh lớn quét sau và đuôi góc cạnh. Phân biệt với dáng pháo đài VTOL chữ nhật. Cụm tải trọng và ba khoang động cơ là hai trọng tâm. Hai ống phóng, cửa tên lửa cánh và hai nửa cửa khoang bụng có thể cùng mở khi Tận Thế. Màu #E85D17, #282A30, #FFCC40, #777D85.

Hierarchy mẫu dưới collection BM_05_Inferno và Root gồm Body, Cockpit, Wing_Left/Right, Engine_Left/Center/Right, Rocket_Cannon_Left/Right, Missile_Pod_Left/Right, Missile_Door_Left/Right, Ventral_Bomb_Bay, Bomb_Door_Left/Right, Deployable_Weapon_Modules, VFX_Points, Camera_Target, Colliders. Thay module theo vai trò từng máy. Lưu BM_05_Inferno.blend và FBX khi hỗ trợ.

## Các thiết kế đã duyệt
- IX-12 Kite · 11 × 13 × 3,8 m. Thân kim, 4 cánh chữ X, khớp tròn lộ cơ cấu, đầu vàng, mặt ngọc #32D7C5, đường kẻ trắng, kính hổ phách. Cửa xả hình thoi nhìn rõ từ sau. Foil_Fore/Aft_L/R mang điểm Blade và Wing_Trail. Q đảo chiều và E bốn lưỡi hội tụ.
- HF-13 Anvil · 17 × 16 × 5 m. Dáng đầu búa chữ T, hai má cộng hưởng vuông lồng lớp, đuôi đôi, cobalt #2444AD và đồng #CB723E. Tách Resonator_L/R có điểm Muzzle đi cùng, nhấn hai khe xả xanh mỗi vai. Q đẩy lùi và E hút trọng lực.
- SP-14 Mirage · 12 × 14 × 3,5 m. Cánh vòng rỗng, thân ngọc, kính xanh dầu, giáp #EE2573 và vàng #F0BC79. Orbit xoay, Prism_L/R bay nổi. Hai ảo ảnh và ba cổng sáng. Đảm bảo vòng không che thân từ sau.

## Unity
- Blender +Y trước, +Z lên. Theo bộ xuất hiện có, tọa độ FBX trước khi Unity đọc là (-x,z,y), FBX_SCALE_ALL, use_space_transform=False. Kiểm chứng trong prefab Muzzle nằm phía +Z, Engine_Exhaust phía -Z, kính ở +Y, marker trái/phải không đảo. Tách lớp phát sáng với màu sơn.
- FBX vào Assets/_Game/Models/Plane_<id>.fbx, icon RGBA vào Assets/_Game/Icons/<id>.png. Material key trùng ProjectBuilder.Materials. Hạn chế draw call qua chia sẻ vật liệu và gộp mesh tĩnh của từng khớp.
- Dùng BayBay/Import flight 12-14 cho ba mẫu trên. Không dựng lại scene để nhập một mẫu. Collider thực dùng SphereCollider của prefab. Giữ nguyên thứ tự máy cũ, thêm mã SkillId vào cuối. Cập nhật PlaneController, SpecialistRig, BotBrain, RaceSkills, RaceManager, HUD và SoundBank. Kiểm tra cả chủ phòng và khách, cùng phiên bản. Giữ gameplay tách khỏi mật độ VFX.

## Tái kiểm tra trong dự án
- Dùng `BlenderSource/flight14_studio.py` trong Blender nền để render cả đội hình từ các file đã lưu. Kiểm tra vị trí tương đối và tỷ lệ, không dùng ảnh dựng làm bằng chứng hiệu ứng trong game.
- Sau khi nhập model, build bản Development bằng `BayBay.EditorTools.ProjectBuilder.BuildTest`. Chạy từng chỉ số 11, 12 và 13 với thư mục ảnh đã tạo sẵn. Đổi tên log theo mẫu, dùng đường dẫn tuyệt đối cho thư mục ảnh.
  - `BayBay.exe -batchmode -autotest <thư-mục> -plane 11 -flightcheck 1` kiểm tra kỹ năng với mục tiêu đứng yên. Tìm FLIGHTCHECK ok=True trong log. Các giá trị chuẩn lần lượt là 260 cho Kite E, 210 và 200 cho Anvil Q/E, hai lần đánh chặn và tăng 30% tốc độ cho Mirage.
  - `BayBay.exe -batchmode -autotest <thư-mục> -plane 11 -skills 1 -camera 1` chụp camera game. Với model mới, thêm test phù hợp thông số đã duyệt trước khi dùng flightcheck.
- Kiểm tra các chế độ 0, 1 và 2 tương ứng không chiến, đua tốc độ và đua vật phẩm. Dùng bản Windows thật khi đánh giá âm thanh, độ rõ của icon và giao diện. Chỉ công bố khi có yêu cầu.
