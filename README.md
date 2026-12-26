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

Chơi mạng cần tất cả người chơi dùng cùng bản Arena 960 m và kỹ năng khi đua (giao thức 27).

## Chơi chung
Đặt tên ở ô **Tên của bạn** góc trên bên phải, đổi được cả khi đã vào phòng. Một người bấm **TẠO PHÒNG** và gửi mã 4 số, người khác nhập mã rồi bấm **VÀO** (hoặc mở link web có đuôi `?phong=1234`). Tối đa 6 người, chỗ trống do bot bay. Khách chọn máy bay xong thì bấm **SẴN SÀNG**; mọi khách sẵn sàng rồi chủ phòng mới bấm **BẮT ĐẦU** được. Chủ phòng thoát thì phòng đóng.

- `Scripts/Net/RoomService.cs`: đổi mã 4 số thành kết nối (Unity Lobby + Relay). Project phải được liên kết Unity Cloud: Edit > Project Settings > Services.
- `Scripts/Net/NetLink.cs`: gửi nhận gói tin (Unity Transport).
- `Scripts/Net/NetGame.cs`: phòng chờ và đồng bộ trận. Đổi nội dung gói tin thì tăng `Version`.
- Chủ phòng quyết định máu và thắng thua; mỗi khách tự tính đường bay của mình.
- Kiểm thử trong một máy, không cần dịch vụ: `BayBay.exe -autotest <thư mục ảnh> -net host -humans 2` và `-net join -plane 2`; thêm `-lag 75 -loss 3` để giả lập mạng xấu.

## Chế độ đua
Chọn **ĐUA TỐC ĐỘ** hoặc **ĐUA ĐẠO CỤ** ở đầu màn chọn máy bay (trong phòng thì chủ phòng chọn). Đua cá nhân: ai cũng là đối thủ, kể cả trong phòng. 6 tay đua, 2 vòng; người đầu tiên về đích thì những người còn lại có 10 giây.

| Phím | Tác dụng |
|---|---|
| W | ga |
| S / ↓ | phanh |
| A D | bẻ lái |
| Shift trái/phải, K hoặc chuột phải | giữ khi bẻ lái để drift và nạp N2O (đua tốc độ) |
| W hoặc Space | nhấn đúng lúc BAY! hoặc trong 0,7 giây sau khi thả drift dài hơn 0,4 giây để tăng tốc miễn phí |
| Space | ngoài hai thời điểm trên, xả bình N2O hoặc dùng đạo cụ |
| Q / E | hai kỹ năng riêng của máy bay (tác dụng khi đua ở `Scripts/Race/RaceSkills.cs`) |
| F | đổi chỗ hai đạo cụ |
| R | quay về giữa đường |

Code nằm trong `Scripts/Race`: `RaceTrack` (hình dạng đường), `Racer` (cách bay, chỉ số), `RaceManager` (luật, đạo cụ, bot), `RaceHUD`, `RaceParts` (chỗ nối với game chính). Mỗi máy tự quyết định máy bay của mình có trúng đòn hay không. Kiểm thử: thêm `-mode 1` hoặc `-mode 2`.

## Âm thanh và hiệu ứng

Trong Hub, mở **Cài đặt** để chỉnh nhạc nền, động cơ và gió, hiệu ứng, giao diện và cảnh báo. Mỗi lần bấm tăng hoặc giảm 10%. Nút **Tắt âm** giữ nguyên mức của từng nhóm. Các lựa chọn được lưu bằng PlayerPrefs trên thiết bị. Chọn VFX **Thấp** để giảm tia lửa và vệt tốc độ. WebGL mặc định **Vừa**, Windows mặc định **Cao**.

### Chỉnh âm thanh

- Các bản thu gốc được tạo riêng cho Bay Bay bằng Sound, sau đó cắt, phối lớp, cân mức và tạo đoạn lặp. Các clip dùng trong Unity ở `Assets/_Game/Resources/Sound`. SFX mono, nhạc stereo, WAV PCM 16 bit 32 kHz. `Editor/SoundImport.cs` cấu hình nén khi nhập.
- Giữ tên và file `.meta` khi thay âm thanh. Khi thêm âm thanh mới, kéo clip vào danh sách **Clips** trong `Resources/FlightBank.asset`. Dùng cùng tên cơ sở kèm hậu tố `_1` và `_2` cho bộ ba biến thể. Gọi `Sfx.Play("Rocket", position, .5f)` trong thế giới hoặc `Sfx.PlayUI("Pickup")` cho người chơi hiện tại.
- `Scripts/Sfx.cs` dành 14 nguồn cho âm thanh trong thế giới, 4 cho giao diện, 6 lớp động cơ và 2 nguồn chuyển nhạc. Các mức âm lượng áp dụng ngay tại nguồn để hỗ trợ WebGL. Windows định tuyến thêm qua `Resources/Flight.mixer`.
- Các bản nhạc lặp gồm Hub, Hangar, Battle, Race, Party và Sprint. Win và Lose là đoạn kết ngắn. Nhạc tự giảm khi có cảnh báo tên lửa hoặc thông báo quan trọng.
- Trên trình duyệt, bấm vào game để kích hoạt âm thanh nếu trình duyệt chặn tự phát.

### Chỉnh hiệu ứng

- `Scripts/FlightEffects.cs` chứa cấu hình động cơ, màu phụt, vệt cánh và phản hồi 16 loại kỹ năng. Hai chế độ đua và không chiến đều gọi `SkillFeedback` khi thực hiện kỹ năng. Các hiệu ứng chạy tại máy chơi, không cần thêm gói tin mạng.
- `Scripts/Fx.cs` và `Scripts/FxPool.cs` dùng Particle System chung và tái sử dụng các vòng, tia, cầu xung kích, cảnh báo và hào quang. Tối đa 72 đối tượng trong nhóm tái sử dụng. `Resources/BlastAtlas.png` chứa 16 khung cầu lửa theo thứ tự hàng ngang.
- `Shaders/Glow.shader` vẽ khiên, vệt sáng và các vòng năng lượng. `Shaders/Toon.shader` nhận tham số `_Phase` để hiện trạng thái tàng hình. `Scripts/FlightOverlay.cs` vẽ vệt tốc độ và dấu báo bắn trúng.
- Sau khi chạy BuildTest, thử `Builds/Test/BayBay.exe -autotest C:/Temp/BayQA -plane 10 -skills 1` với thư mục ảnh đã tạo. Dùng chỉ số 0–10 cho từng máy bay. Thay `-skills 1` bằng `-mode 1` hoặc `-mode 2` để chạy đua.

## Chỉnh ở đâu
- `Assets/_Game/Data/*.asset`: chỉ số từng máy bay, luật trận (`GameConfig`).
- `Assets/_Game/Prefabs`: máy bay, đá, thùng, mây, căn cứ.
- Scene `Arena`: kéo thả vật cản tùy ý, lưới tìm đường của bot tự quét lại khi chạy.
- Bản đồ: mảng `Map` trong `ProjectBuilder.cs`. Màu trời, nắng, sương: `Shaders/Canyon.hlsl`.
- Cảm giác camera: component `CameraRig` trên Main Camera.
- Model, lệnh chạy ghi ở đầu mỗi file trong `BlenderSource`:
  - `build_fleet.py`: 8 máy bay và ảnh biểu tượng (file .blend từng chiếc ở `Fleet/`).
- Phantom X, Seraph và Inferno do QuangHuy0310 làm. Model, màu, chỉ số được lấy lại từ bản web (`Models/Plane_*.prefab`), mã 6 kỹ năng viết lại theo mô tả; bộ phận chuyển động ở `Scripts/SpecialistRig.cs`.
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
Menu **BayBay > Build Web** xuất ra `Builds/Web`. Đây là web tĩnh, tải nguyên thư mục lên GitHub Pages, itch.io, Netlify... đều chạy, không cần cấu hình thêm.
Không mở trực tiếp `index.html` bằng cách bấm đúp được, phải chạy qua máy chủ web, ví dụ `npx serve Builds/Web`.
Trang tải game nằm ở `Assets/WebGLTemplates/BayBay/index.html`.

Font: Be Vietnam Pro (OFL, giấy phép ở `Assets/_Game/Fonts/OFL.txt`).

Chơi ngay: https://hgkhanhvy.github.io/bay-bay/ . Nhánh `main` là mã nguồn, nhánh `gh-pages` là nội dung `Builds/Web` đang chạy trên link đó.
