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
| C + A/D/W/S hoặc phím mũi tên | né trái, phải, tiến, hãm. Thiết Giáp, Cá Mập, Anvil và Inferno dựng giáp trái, phải, trước, sau |
| Alt | nhìn tự do |
| Q / chuột phải | kỹ năng theo hệ |
| E | kỹ năng riêng |
| Space | tuyệt kỹ khi đủ 100% năng lượng |
| Esc | tạm dừng |

Trên web, chuột được giữ trong vùng chơi khi bay. Nếu game yêu cầu, nhấp vào vùng chơi một lần để khóa chuột. Nhấn **Esc** để thả chuột và mở menu, chọn **Tiếp tục** để khóa lại. Khi đổi tab, trận chơi với bot tạm dừng, còn trận mạng vẫn tiếp diễn.

Hết 5 phút thì so máu căn cứ, rồi so số lần hạ. Bắn vỡ thùng tiếp tế để hồi máu, bay vào mây để ẩn mình.

## Bản đồ hẻm núi

Arena dài 960 m theo trục X và rộng 320 m theo trục Z. Hai căn cứ cách nhau 864 m. Mỗi đội xuất phát trước căn cứ 50 m. Lưới tìm đường gồm 60 × 20 ô, mỗi ô 16 m. Trong `ProjectBuilder.cs`, mảng `Map` mô tả 30 × 10 ô ở góc trên bên trái rồi phản chiếu theo hai trục.

![Sơ đồ Arena 960 × 320 m](Arena-960.png)

## Chọn theo vai trò

Trong màn chọn máy bay, chọn một trong sáu vai trò để xem các phi cơ tương ứng. Mỗi số đếm bao gồm cả phi cơ chưa mở. Bạn có thể xem trước mẫu 3D và thông số của chúng. Chọn **Tất cả** để quay lại toàn bộ danh sách. Phím C và bộ kỹ năng hiện có được giữ nguyên khi phân loại.

## Bộ kỹ năng không chiến

| ID | Phi cơ | Vai trò | Cấp sức mạnh | Nội tại | C | Q | E | Space |
|---|---|---|---|---|---|---|---|---|
| 0 | Xích Ưng | Chiến Binh | Tiêu chuẩn | Bản năng săn mồi | Lộn né 5s | Tên lửa truy kích 7s | Ưng kích 11s | Huyết Ưng |
| 1 | Sao Băng | Pháo kích | Tiêu chuẩn | Gia tốc | Lộn né 6s | Mưa rocket 8s | Quá tải 12s | Thiên thạch |
| 2 | Thiết Giáp | Đỡ đòn | Tiêu chuẩn | Giáp composite | Giáp hướng 8s | Khiên năng lượng 13s | Rải bom 10s | Bất khuất |
| 3 | Ưng Nhãn | Xạ thủ | Tiêu chuẩn | Thiện xạ | Lộn né 7s | Pháo ray 8s | Tầm nhìn 12s | Phán quyết |
| 4 | Ong Thợ | Hỗ trợ | Tiêu chuẩn | Sửa chữa | Lộn né 7s | Hồi phục 10s | Xung EMP 10s | Tổ ong |
| 5 | Bọ Ngựa | Sát thủ | Tiêu chuẩn | Cuồng sát | Lộn kép 6s | Song đao 5s | Xung EMP 11s | Tử thần |
| 6 | Cú Đêm | Sát thủ | Tiêu chuẩn | Đánh lén | Lộn né 6s | Mìn truy đuổi 7s | Tàng hình 11s | Màn đêm |
| 7 | Cá Mập | Đỡ đòn | Tiêu chuẩn | Đánh hơi máu | Giáp hướng 8s | Giáp hấp thụ 12s | Hàm cá mập 10s | Cuồng nộ |
| 8 | Phantom X | Sát thủ | Huyền thoại | Sát thủ không gian | Lộn né 5s | Xung hư không 6s | Ẩn pha 12s | Hư không |
| 9 | Seraph | Hỗ trợ | Huyền thoại | Thiên ân | Lộn né 7s | Repair Beam 8s | Liên kết 12s | Sanctuary |
| 10 | Inferno | Pháo kích | Huyền thoại | Lò phản ứng | Giáp hướng 8s | Giáp địa ngục 14s | Hỏa tiễn 12s | Apocalypse |
| 11 | Kite | Chiến Binh | Cao cấp | Dòng khí | Lộn né 5s | Phi đao plasma 6s | Đảo cánh 10s | Lưới tử thần |
| 12 | Anvil | Đỡ đòn | Cao cấp | Khối lượng lớn | Giáp hướng 8s | Giáp cộng hưởng 12s | Song chấn 10s | Điểm kỳ dị |
| 13 | Mirage | Hỗ trợ | Cao cấp | Khúc xạ | Lộn né 7s | Khiên ánh sáng 9s | Phân thân 12s | Mê cung |

Tuyệt kỹ hồi tối thiểu 30 giây. Tấn công, đỡ đòn, hỗ trợ hạ gục và chữa máu cho đồng đội đều tích năng lượng. Khi bị hạ giữ 70%. Giáp định hướng che 120° trong 1,5 giây. Đỡ đúng 0,25 giây đầu chặn trọn đòn đầu. Đảo cánh của Kite dùng lại E trong 2 giây. Phantom X đánh dấu địch từ ẩn thân rồi nhấn Space lần hai để lao tới.

Cấp sức mạnh độc lập với độ hiếm trong nhà máy. Chỉnh thông số và bộ kỹ năng trong `Assets/_Game/Data/*.asset`. DPS tính theo số nòng cùng khai hỏa.

<details>
<summary>So sánh thông số gốc của 14 phi cơ trong không chiến</summary>

| Phi cơ | Máu | Tốc độ | Xoay (°/s) | Tầm bắn | DPS súng | Nội tại |
|---|---:|---:|---:|---:|---:|---|
| Xích Ưng | 950 | 52 | 105 | 230 | 270 | +12% sát thương khi đánh sau lưng |
| Sao Băng | 1050 | 48 | 100 | 245 | 265 | Bay liên tục tăng tốc tới 10% |
| Thiết Giáp | 1600 | 36 | 70 | 205 | 220 | Giảm 10% sát thương nhận vào |
| Ưng Nhãn | 800 | 44 | 85 | 360 | 225 | Tăng đến 25% sát thương theo tầm |
| Ong Thợ | 1050 | 45 | 108 | 210 | 195 | Hồi máu gần ngoài giao tranh |
| Bọ Ngựa | 900 | 49 | 120 | 175 | 315 | +18% sát thương trong 55m |
| Cú Đêm | 900 | 47 | 102 | 235 | 260 | Loạt đầu sau ẩn thân +65% sát thương |
| Cá Mập | 1400 | 43 | 88 | 220 | 245 | Tăng tốc khi đuổi địch dưới 40% máu |
| Phantom X | 1050 | 58 | 118 | 245 | 315 | Đạn phục kích +45%, đánh dấu 6s |
| Seraph | 1250 | 48 | 110 | 240 | 225 | Hồi thêm 40% cho mục tiêu dưới 40% |
| Inferno | 1900 | 40 | 76 | 245 | 270 | Chịu đòn tích nhiệt, tăng hỏa lực |
| Kite | 1000 | 56 | 125 | 225 | 295 | Đảo hướng tăng 18% nhịp bắn |
| Anvil | 1800 | 39 | 78 | 250 | 235 | Giảm 30% lực đẩy và làm chậm |
| Mirage | 1150 | 49 | 115 | 235 | 215 | Qua ảnh ảo được tăng tốc |

DPS là sát thương lý thuyết mỗi giây khi mọi viên đạn trúng mục tiêu, trước khi tính nội tại, kỹ năng, giáp và khoảng cách.

</details>

Chơi mạng cần tất cả người chơi dùng cùng bản Arena 960 m và kỹ năng khi đua (giao thức 29).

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
| C / V | né hoặc đỡ / tuyệt kỹ từ giây 30 |
| Q / E | hai kỹ năng riêng của máy bay (tác dụng khi đua ở `Scripts/Race/RaceSkills.cs`) |
| F | đổi chỗ hai đạo cụ |
| R | quay về giữa đường |

Code nằm trong `Scripts/Race`: `RaceTrack` (hình dạng đường), `Racer` (cách bay, chỉ số), `RaceManager` (luật, đạo cụ, bot), `RaceHUD`, `RaceParts` (chỗ nối với game chính). Mỗi máy tự quyết định máy bay của mình có trúng đòn hay không. Kiểm thử: thêm `-mode 1` hoặc `-mode 2`.

## Ải viễn chinh
Chế độ PvE chơi một mình theo `Docs/Expedition.md`. Vào từ nút **Ải viễn chinh** ở màn chọn chế độ, cổng cùng tên trên đảo nổi, hoặc link `?vienchinh` (`?vienchinh=mo` mở sẵn mọi ải để xem thử).

Đã có chương 1 đến 5 của ba nhánh Thường, Tinh anh và Đua xe, tổng 105 ải, mỗi ải ba mức sao. Boss là Goliath, vũ khí tăng dần từ MK-I đến Overlord. Tinh anh thêm bão điện từ, giáp phản lực, thiên thạch, nhiễu radar, tiếp viện, cuồng nộ và vùng cấm bay.

- Bảng ải, độ khó, lực chiến đề xuất: `Scripts/Expedition/ExpeditionData.cs`
- Luật nhiệm vụ: `ExpeditionRun.cs` (bay chiến đấu), `ExpeditionRace.cs` (đua). Tàu mẹ: `BossController.cs`
- Sao chỉ lưu trên máy theo tài khoản. Chưa phát thưởng, vì server chưa xác minh được kết quả trận.
- Chưa làm: đội 3 người, rương và phần thưởng, năng lượng, càn quét, chương 6 đến 70.
- Kiểm thử: `BayBay.exe -autotest <thư mục> -exp NORMAL_01_07,RACE_02_03 -stars 1 [-shots 1]` để máy tự lái và ghi kết quả.

## Bộ sưu tập boss
14 tàu mẹ của ải viễn chinh, xem được không cần tài khoản: nút **Bộ sưu tập boss** ở màn đăng nhập, đảo nổi và màn chọn chế độ, hoặc mở link web có đuôi `?boss` (`?boss=Kraken` để vào thẳng một con). Boss có chuyển động chờ (`Scripts/BossMotion.cs`, theo tên khớp). Kéo để xoay, lăn chuột để phóng to, phím ← → để đổi boss. Goliath đã vào trận ở Ải viễn chinh; 13 boss còn lại mới chỉ để xem.

- `Scripts/BossGallery.cs`: màn hình, danh sách và phòng trưng bày. `Editor/BossImport.cs`: nhập mô hình, ghép prefab và đóng gói.
- Mỗi boss là một gói riêng trong `StreamingAssets/Bosses`, được tạo khi build và chỉ tải lúc mở xem.
- Mô hình dựng bằng `BlenderSource/fleet_bosses.py`, xem cả 14 con trong `BlenderSource/Motherships/Expedition_Bosses.blend`. Sửa xong thì chạy menu **BayBay > Import 14 boss**.

## Âm thanh và hiệu ứng

Trong Hub, mở **Cài đặt** để chỉnh nhạc nền, động cơ và gió, hiệu ứng, giao diện và cảnh báo. Mỗi lần bấm tăng hoặc giảm 10%. Nút **Tắt âm** giữ nguyên mức của từng nhóm. Các lựa chọn được lưu bằng PlayerPrefs trên thiết bị. Chọn VFX **Thấp** để giảm tia lửa và vệt tốc độ. WebGL mặc định **Vừa**, Windows mặc định **Cao**.

### Chỉnh âm thanh

- Các bản thu gốc được tạo riêng cho Bay Bay bằng Sound, sau đó cắt, phối lớp, cân mức và tạo đoạn lặp. Các clip dùng trong Unity ở `Assets/_Game/Resources/Sound`. SFX mono, nhạc stereo, WAV PCM 16 bit 32 kHz. `Editor/SoundImport.cs` cấu hình nén khi nhập.
- Giữ tên và file `.meta` khi thay âm thanh. Khi thêm âm thanh mới, kéo clip vào danh sách **Clips** trong `Resources/FlightBank.asset`. Dùng cùng tên cơ sở kèm hậu tố `_1` và `_2` cho bộ ba biến thể. Gọi `Sfx.Play("Rocket", position, .5f)` trong thế giới hoặc `Sfx.PlayUI("Pickup")` cho người chơi hiện tại.
- `Scripts/Sfx.cs` dành 14 nguồn cho âm thanh trong thế giới, 4 cho giao diện, 6 lớp động cơ và 2 nguồn chuyển nhạc. Các mức âm lượng áp dụng ngay tại nguồn để hỗ trợ WebGL. Windows định tuyến thêm qua `Resources/Flight.mixer`.
- Các bản nhạc lặp gồm Hub, Hangar, Battle, Race, Party và Sprint. Win và Lose là đoạn kết ngắn. Nhạc tự giảm khi có cảnh báo tên lửa hoặc thông báo quan trọng.
- Trên trình duyệt, bấm vào game để kích hoạt âm thanh nếu trình duyệt chặn tự phát.

### Chỉnh hiệu ứng

- `Scripts/FlightEffects.cs` chứa cấu hình động cơ, màu phụt, vệt cánh và phản hồi kỹ năng và tuyệt kỹ. Hai chế độ đua và không chiến đều gọi `SkillFeedback` khi thực hiện kỹ năng. Các hiệu ứng chạy tại máy chơi, không cần thêm gói tin mạng.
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

## Xưởng chế tạo

Đăng nhập, mở **Đảo nổi → Xưởng chế tạo**. Hai tab phi cơ dùng chung mô hình 3D với Nhà máy Gacha. Kéo để xoay và bấm để bay một vòng. Luyện tập có kho quay thử tách riêng trên thiết bị. Giao dịch Xưởng và tiếp tế cần tài khoản kết nối server.

- **Phi cơ của tôi** cho phép nâng riêng Động cơ, Giáp và Vũ khí. Cấp phi cơ bằng cấp thấp nhất của ba nhánh. Tăng bậc khi cả ba đạt 10, 20, 30 hoặc 40, tiêu thụ linh kiện, đá đúng vai trò và lần lượt 1, 2, 3 hoặc 4 bản phụ cùng mẫu. Trần cấp A / S / SSR là 30 / 40 / 50. Nâng cấp áp dụng cho phi cơ của người chơi khi đấu bot. Phòng chơi mạng giữ chỉ số gốc.
- **Ghép phi cơ** dùng 30 / 50 / 80 mảnh theo hạng A / S / SSR. Mảnh cũ lưu trên phi cơ được cộng vào số dư. Phi cơ đã mở khóa sẽ nhận bản phụ khi ghép hoặc quay trùng.
- **Ghép nguyên liệu** dùng 3 món cùng loại, cùng cấp để tạo 1 món cấp kế tiếp. Kho gồm ba loại linh kiện và sáu đá vai trò. Gacha chỉ rơi cấp I–III. Sau 9 lượt liên tiếp chỉ có nguyên liệu, lượt tiếp theo nhận mảnh hoặc phi cơ. Chỉ nguyên chiếc hạng cao nhất của bể đặt lại bảo hiểm lớn.
- **Tiếp tế** tính ba trận hoàn thành đầu tiên mỗi ngày theo giờ Việt Nam, với phiên từ 45 giây đến hai giờ. Nhận 4 lõi, sau đó 4 giáp và 4 chip, cuối cùng là hòm tùy chọn. Chọn phi cơ trong Xưởng rồi mở hòm để nhận 4 mảnh và 2 đá vai trò cấp I. Mỗi 7 ngày đủ ba trận được thêm 12 mảnh trong hòm. Unity báo kết thúc trận, server kiểm tra mã phiên, thời gian và hạn mức. Đây chưa phải xác minh kết quả trận độc lập.

**Server** dùng POST `/api/workshop` với token đăng nhập. Gửi `preview=true` để xem báo giá, xác nhận bằng cùng thông tin và `version` của hồ sơ. API dùng giao dịch MongoDB (cần replica set) hoặc bản sao JSON, từ chối phiên bản đã cũ. Cần cập nhật đồng thời client và server cấu hình v4. Mở `Builds/BayBay-Playtest.exe` để thử với máy chủ JSON cục bộ riêng ở cổng 18766.

## Bản web
Menu **BayBay > Build Web** xuất ra `Builds/Web`. Đây là web tĩnh, tải nguyên thư mục lên GitHub Pages, itch.io, Netlify... đều chạy, không cần cấu hình thêm.
Không mở trực tiếp `index.html` bằng cách bấm đúp được, phải chạy qua máy chủ web, ví dụ `npx serve Builds/Web`.
Trang tải game nằm ở `Assets/WebGLTemplates/BayBay/index.html`.

Font: Be Vietnam Pro (OFL, giấy phép ở `Assets/_Game/Fonts/OFL.txt`).

Chơi ngay: https://hgkhanhvy.github.io/bay-bay/ . Nhánh `main` là mã nguồn, nhánh `gh-pages` là nội dung `Builds/Web` đang chạy trên link đó.

## Phát hành từ main

GitHub Actions kiểm thử Go, cập nhật riêng API trên kiot-fe và kiểm tra phiên bản qua HTTPS. Pages chỉ phát hành khi API và WebGL cùng hợp lệ. Xem [hướng dẫn triển khai](server/deploy/README.md) để cài hook trên máy Windows mới hoặc cấu hình Unity trên GitHub.
