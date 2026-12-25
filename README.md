# Bay Bay

Không chiến 3 đấu 3 trong hẻm núi, camera bám sau đuôi, thắng bằng cách phá căn cứ địch. Unity 6000.3.27f1, URP, Input System.
Bản góc nhìn 2.5D cũ nằm trong `Backup_2.5D`.

## Chơi
Mở `Assets/_Game/Scenes/Arena.unity`, bấm Play.

| Phím | Tác dụng |
|---|---|
| Chuột | lái và ngắm (lệch khỏi tâm càng xa, quay càng gắt) |
| Chuột trái | bắn |
| W / Shift | tăng tốc (tốn năng lượng) |
| S | phanh, quay đầu gắt hơn |
| A D | lướt ngang |
| Q / chuột phải | kỹ năng 1 |
| E / Space | kỹ năng 2 |
| Esc | tạm dừng |

Trên web, chuột được giữ trong vùng chơi khi bay. Nếu game yêu cầu, nhấp vào vùng chơi một lần để khóa chuột. Nhấn **Esc** để thả chuột và mở menu, chọn **Tiếp tục** để khóa lại. Khi đổi tab, trận chơi với bot tạm dừng, còn trận mạng vẫn tiếp diễn.

Hết 5 phút thì so máu căn cứ, rồi so số lần hạ. Bắn vỡ thùng tiếp tế để hồi máu, bay vào mây để ẩn mình.

## Bản đồ hẻm núi

Arena dài 960 m theo trục X và rộng 320 m theo trục Z. Hai căn cứ cách nhau 864 m. Mỗi đội xuất phát trước căn cứ 50 m. Lưới tìm đường gồm 60 × 20 ô, mỗi ô 16 m. Trong `ProjectBuilder.cs`, mảng `Map` mô tả 30 × 10 ô ở góc trên bên trái rồi phản chiếu theo hai trục.

![Sơ đồ Arena 960 × 320 m](Arena-960.png)

## Ba máy bay mới

| Chỉ số `-plane` | Máy bay | Q / chuột phải | E / Space |
|---|---|---|---|
| 8 | ST-03 Phantom X | Ẩn pha · 9 giây | Phá sóng · 10 giây |
| 9 | SP-06 Seraph | Tiếp sức · 10 giây | Thánh vực · 15 giây |
| 10 | BM-05 Inferno | Hỏa tiễn · 9 giây | Tận thế · 16 giây |

Thời gian trong bảng là thời gian hồi chiêu. Phantom X có thể quét máy bay đang ẩn trong hình nón phía trước. Seraph ưu tiên đồng đội còn ít phần trăm máu nhất mỗi nhịp, tự hồi nếu không có đồng đội bị thương trong tầm. Inferno thu cánh khi tăng tốc, bung hết cánh và mở khoang bụng khi dùng Tận thế.

Chơi mạng cần tất cả người chơi dùng giao thức 3 để cùng bố cục Arena và thứ tự thùng tiếp tế. Trạng thái phát hiện mục tiêu được đồng bộ cùng máu, khiên, làm chậm và tàng hình.

## Chơi chung
Một người bấm **TẠO PHÒNG** và gửi mã 4 số, người khác nhập mã rồi bấm **VÀO** (hoặc mở link web có đuôi `?phong=1234`). Tối đa 6 người, chỗ trống do bot bay. Chủ phòng thoát thì phòng đóng.

- `Scripts/Net/RoomService.cs`: đổi mã 4 số thành kết nối (Unity Lobby + Relay). Project phải được liên kết Unity Cloud: Edit > Project Settings > Services.
- `Scripts/Net/NetLink.cs`: gửi nhận gói tin (Unity Transport).
- `Scripts/Net/NetGame.cs`: phòng chờ và đồng bộ trận. Đổi nội dung gói tin thì tăng `Version`.
- Chủ phòng quyết định máu và thắng thua; mỗi khách tự tính đường bay của mình.
- Kiểm thử trong một máy, không cần dịch vụ: `BayBay.exe -autotest <thư mục ảnh> -net host -humans 2` và `-net join -plane 2`; thêm `-lag 75 -loss 3` để giả lập mạng xấu.

## Chế độ đua
Chọn **ĐUA TỐC ĐỘ** hoặc **ĐUA ĐẠO CỤ** ở đầu màn chọn máy bay (trong phòng thì chủ phòng chọn). 6 tay đua, 2 vòng; người đầu tiên về đích thì những người còn lại có 10 giây.

| Phím | Tác dụng |
|---|---|
| W / S | ga / phanh |
| A D | bẻ lái |
| Shift hoặc K + hướng | drift, nạp N2O (đua tốc độ) |
| Space | xả N2O, hoặc dùng đạo cụ |
| Q | đổi chỗ hai đạo cụ |
| R | quay về giữa đường |

Code nằm trong `Scripts/Race`: `RaceTrack` (hình dạng đường), `Racer` (cách bay, chỉ số), `RaceManager` (luật, đạo cụ, bot), `RaceHUD`, `RaceParts` (chỗ nối với game chính). Mỗi máy tự quyết định máy bay của mình có trúng đòn hay không. Kiểm thử: thêm `-mode 1` hoặc `-mode 2`.

## Chỉnh ở đâu
- `Assets/_Game/Data/*.asset`: chỉ số từng máy bay, luật trận (`GameConfig`).
- `Assets/_Game/Prefabs`: máy bay, đá, thùng, mây, căn cứ.
- Scene `Arena`: kéo thả vật cản tùy ý, lưới tìm đường của bot tự quét lại khi chạy.
- Bản đồ: mảng `Map` trong `ProjectBuilder.cs`. Màu trời, nắng, sương: `Shaders/Canyon.hlsl`.
- Cảm giác camera: component `CameraRig` trên Main Camera.
- Model, lệnh chạy ghi ở đầu mỗi file trong `BlenderSource`:
  - `build_fleet.py`: 8 máy bay và ảnh biểu tượng (file .blend từng chiếc ở `Fleet/`).
  - `export_specialists.py` đọc ba file Blender của Phantom X, Seraph và Inferno Compact trong `Fleet/`. Từ thư mục gốc, chạy `blender -b --factory-startup --disable-autoexec -P BlenderSource/export_specialists.py` để xuất lại các FBX và ảnh chọn máy bay. `SpecialistRig.cs` điều khiển các bộ phận chuyển động trong game.
  - `build_world.py`: vách đá, vòm đá, căn cứ.
  - `build_models.py`: thùng, mây, tên lửa, bộ sửa chữa.
  - `sky_kit.py`: bộ hàm dựng hình dùng chung.

Menu **BayBay > Rebuild prefabs + scene** dựng lại từ đầu: chỉ số trong `Data` được giữ, còn chỉnh sửa tay trong prefab và scene sẽ mất.

## Thêm máy bay mới
1. Viết thêm một hàm trong `build_fleet.py` (mũi +Y) và thêm vào danh sách cuối file. Tên object có ý nghĩa: `Wing_Left/Right` cụp khi tăng tốc, `Barrels_*` quay khi bắn, `PropY_*` quay liên tục, các điểm `Muzzle_*`, `Engine_Exhaust_*`, `Wing_Trail_*`. Vật liệu `Team` và `Glow` đổi theo màu phe.
2. Trong `ProjectBuilder.cs`: thêm màu sơn ở `Materials()` và một dòng `Plane(...)` ở `Data()`.
3. Kỹ năng mới: thêm vào enum `SkillId` và `PlaneController.UseSkill`; thêm điều kiện dùng trong `BotBrain.Skills`.

## Kiểm thử tự động
Gọi `ProjectBuilder.BuildTest`, sau đó chạy `BayBay.exe -autotest <thư mục ảnh> -plane 0`.
Bot tự chơi hết trận, chụp ảnh và ghi thống kê vào log. Thêm `-fast 1` để bỏ qua chụp ảnh.

## Bản web
Menu **BayBay > Build Web** xuất ra `Builds/Web` (khoảng 14 MB). Đây là web tĩnh, tải nguyên thư mục lên GitHub Pages, itch.io, Netlify... đều chạy, không cần cấu hình thêm.
Không mở trực tiếp `index.html` bằng cách bấm đúp được, phải chạy qua máy chủ web, ví dụ `npx serve Builds/Web`.
Trang tải game nằm ở `Assets/WebGLTemplates/BayBay/index.html`.

Font: Be Vietnam Pro (OFL, giấy phép ở `Assets/_Game/Fonts/OFL.txt`).

Chơi ngay: https://hgkhanhvy.github.io/bay-bay/ . Nhánh `main` là mã nguồn, nhánh `gh-pages` là nội dung `Builds/Web` đang chạy trên link đó.
