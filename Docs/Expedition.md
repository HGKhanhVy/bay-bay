# SKY BANG — Đặc tả Ải viễn chinh

**Phiên bản 0.1 · Tài liệu thiết kế để duyệt**

Ải viễn chinh là chiến dịch PvE cho phi công chơi một mình hoặc phối hợp cùng đồng đội. Người chơi vượt ải, chinh phục tàu mẹ, kiếm nguyên liệu và mảnh phi cơ để phát triển đội hình trong Xưởng chế tạo.

## Cách đọc tài liệu

- **Yêu cầu đã chốt** nằm ở mục 1. Các tổng số trong bảng được tính từ quy mô đã chốt.
- **Đề xuất thiết kế** nằm ở các mục tiếp theo. Các tên Boss, con số cân bằng, tỷ lệ thưởng, chi phí, giao diện, công nghệ và thứ tự phát hành đều có thể điều chỉnh sau khi duyệt và chơi thử.
- **Hiện trạng** là những gì đã quan sát trong mã nguồn lúc phân tích. Tài liệu này chưa xác nhận bất kỳ phần nào của Viễn chinh đã được triển khai.
- **Thuật ngữ** dùng trong tài liệu gồm *sao ải* để đánh giá độ khó đã vượt, *bậc phi cơ* để chỉ tiến hóa trong Xưởng và *cấp nguyên liệu* để chỉ cấp I–V. Ba giá trị này được lưu riêng.

## Mục lục

- [01. Phạm vi và quy mô](#01) · [02. Luồng và giao diện](#02) · [03. Độ khó, sao và mở khóa](#03)
- [04. Ải thường](#04) · [05. Ải tinh anh](#05) · [06. Ải đua xe](#06)
- [07. Dòng tàu mẹ](#07) · [08. Bộ phận và Blender](#08) · [09. Kỹ năng Boss](#09) · [10. Trận mẫu Goliath](#10)
- [11. Chơi đội](#11) · [12. Vai trò phi cơ](#12) · [13. Lực chiến](#13)
- [14. Phần thưởng](#14) · [15. Thể lực và càn quét](#15) · [16. Bản đồ](#16)
- [17. Server và dữ liệu](#17) · [18. Unity](#18) · [19. Asset và hiệu năng](#19)
- [20. Lộ trình](#20) · [21. Bản chơi thử](#21) · [22. Ảnh concept](#22)
- [23. Kiểm thử nghiệm thu](#23) · [24. Quyết định còn mở](#24)

<a id="01"></a>
## 1. Phạm vi và quy mô đã chốt

1. Có đúng ba loại ải gồm **Ải thường**, **Ải tinh anh** và **Ải đua xe**.
2. Mỗi loại có **70 chương**, mỗi chương có **7 ải**. Các ải 1–6 là nhiệm vụ thông thường trong loại ải đó. Ải 7 luôn là trận Boss, kể cả ở nhánh đua.
3. Boss là **tàu mẹ khổng lồ dựng bằng Blender**, có kỹ năng chủ động như bắn đạn thường, laser, tên lửa và thả tàu con. Có thể bổ sung các cơ chế khác phù hợp từng Boss.
4. Mỗi ải cho người chơi chọn **Dễ, Trung bình hoặc Khó**, tương ứng **1, 2 hoặc 3 sao**.
5. Người chơi có thể ghép đội cùng vượt phó bản với **tối đa 3 người**, tính cả chủ phòng.

| Chỉ tiêu | Thường | Tinh anh | Đua xe | Tổng |
|---|---:|---:|---:|---:|
| Chương | 70 | 70 | 70 | 210 |
| Ải mỗi chương | 7 | 7 | 7 | 7 mỗi chương |
| Ải 1–6 | 420 | 420 | 420 | 1.260 |
| Ải Boss | 70 | 70 | 70 | 210 |
| Tổng số ải | 490 | 490 | 490 | **1.470** |
| Sao tối đa | 1.470 | 1.470 | 1.470 | **4.410** |
| Tổ hợp ải và độ khó | 1.470 | 1.470 | 1.470 | **4.410** |

Một chương tối đa 21 sao. Một ải có ba lựa chọn độ khó nhưng chỉ đóng góp tối đa ba sao. Có 210 lần gặp Boss theo vị trí trên bản đồ. Số mẫu Boss độc lập được đề xuất ở mục 7.

<a id="02"></a>
## 2. Luồng và giao diện

### 2.1. Hành trình người chơi

```text
Sảnh chính
└── Ải viễn chinh
    ├── Ải thường
    ├── Ải tinh anh
    └── Ải đua xe
        ↓ Áp dụng cho cả ba loại
        Chọn chương → Chọn ải → Xem mục tiêu, địch, Boss và thưởng
        → Chọn độ khó → Đơn đấu / Tạo phòng / Nhập mã / Ghép nhanh
        → Chọn phi cơ → Sẵn sàng → Vào trận → Kết quả
        → Chơi lại / Ải tiếp theo / Trở về bản đồ
```

Khi nhập mã, dùng cấu hình ải, chương và độ khó của phòng. Thành viên xem lại thông tin trước khi xác nhận sẵn sàng.

### 2.2. Chọn loại ải

Ba thẻ lớn có hình minh họa riêng, tên, tiến độ chương, tổng sao và nút **Tiếp tục**. Các số dưới đây chỉ minh họa giao diện. Khi triển khai phải lấy dữ liệu thật theo tài khoản.

| | Ải thường | Ải tinh anh | Ải đua xe |
|---|---|---|---|
| Màu nhận diện | Xanh dương | Đỏ cam | Tím neon |
| Hình chính | Phi đội chiến đấu | Tàu mẹ khổng lồ | Đường đua trên không |
| Chương | 12/70 | 5/70 | 8/70 |
| Sao | 215/1.470 | 82/1.470 | 135/1.470 |

### 2.3. Bản đồ chương

Mỗi chương có một bản đồ minh họa. Đường bay nối các nút theo thứ tự 1 → 7. Dùng hình riêng cho Boss và hiển thị rương sao bên dưới.

```text
       CHƯƠNG 01 — QUẦN ĐẢO BẦU TRỜI

    ① ──── ②                       ⑥
   ★★★    ★★★                     🔒
            ╲                    ╱  │
             ③ ──── ④ ─────── ⑤   ⑦ TÀU MẸ
            ★★☆    ★☆☆       ☆☆☆    🔒

            Tiến độ chương  9/21 ★
     [Rương 7 ★]  [Rương 14 ★]  [Rương 21 ★]
```

- Ải đã vượt hiển thị sao cao nhất và cho chơi lại.
- Ải mới mở phát sáng. Ải chưa đủ điều kiện hiện khóa và lý do.
- Phân biệt rương chưa đủ sao, đã có thể nhận và đã nhận.
- Chuyển chương bằng nút trái, phải hoặc danh sách. Có nút trở lại chương đang chơi dở.
- Nút ở sảnh hiển thị loại ải, chương và tiến độ thật trên **7 ải**, thay cho chuỗi mẫu 4/8.

### 2.4. Chi tiết ải

Hiển thị mã ải, tên, mục tiêu, điều kiện thắng và thua, thời gian, số người, loại kẻ địch, hiệu ứng môi trường, mức khó, lực chiến, phần thưởng và chi phí nếu dùng thể lực. Cho xoay xem mô hình Boss 3D bằng thao tác quen thuộc trong Nhà máy Gacha và Xưởng chế tạo.

```text
          ẢI 1-7 — PHÁO ĐÀI TRÊN KHÔNG
                 [Boss 3D xoay được]
                    GOLIATH MK-I
           Tàu mẹ hạng nặng • 05:00 • 1–3 người

          [★ Dễ]  [★★ Trung bình]  [★★★ Khó]
          Lực chiến đề xuất       1.200
          Lực chiến hiện tại      1.480
          [Vàng] [Đá] [Linh kiện] [Mảnh]

  [Đơn đấu] [Tạo phòng] [Nhập mã] [Ghép nhanh]
```

Đổi độ khó cập nhật ngay số sao có thể đạt, lực chiến đề xuất, đặc tính kẻ địch và phần thưởng tương ứng. Màn hình kết quả hiển thị sao cũ, sao mới, phần thưởng từng người và MVP nếu có.

<a id="03"></a>
## 3. Độ khó, sao và mở khóa

Đề xuất mở đồng thời ba độ khó ngay khi người chơi mở một ải. Các hệ số là giá trị ban đầu để chơi thử, tính trên cấu hình cơ sở của từng ải.

| Thông số | ★ Dễ | ★★ Trung bình | ★★★ Khó |
|---|---:|---:|---:|
| Máu kẻ địch | 100% | 135% | 180% |
| Sát thương | 100% | 120% | 145% |
| Tần suất kỹ năng | 100% | 115% | 130% |
| AI | Cơ bản | Phối hợp vừa | Nâng cao |
| Thưởng lặp lại | ×1 | ×1,5 | ×2 |
| Sao khi thắng | 1 | 2 | 3 |

Với ải đua không có mục tiêu gây sát thương, điều chỉnh thời gian giới hạn, độ khó AI, số cổng và chướng ngại theo từng mức. Không áp hệ số máu máy móc cho mọi nhiệm vụ đua.

### 3.1. Quy tắc sao

- Có thể thắng thẳng mức Khó để lấy đủ ba sao. Không buộc chơi Dễ và Trung bình trước.
- Lưu `bestStars = max(bestStars cũ, sao vừa đạt)` riêng cho từng tài khoản và từng ải. Thua hoặc chơi lại mức thấp hơn không làm mất sao.
- Phần cộng vào tiến độ là `bestStars mới − bestStars cũ`. Từ 1 lên 3 chỉ cộng 2. Từ 2 chơi lại mức Dễ cộng 0.
- Thưởng mốc sao từng ải chỉ nhận một lần. Nếu thắng thẳng mức Khó, cấp đủ các mốc chưa nhận theo bảng thưởng đã duyệt.
- Đạt ít nhất một sao mở ải tiếp theo. Vượt ải 7 mở chương kế tiếp của cùng loại, trừ chương 70.
- Đề xuất hoàn thành chương Thường tương ứng để mở chương Tinh anh. Cần chốt thêm điều kiện tuần tự của nhánh Tinh anh và cổng mở nhánh Đua xe.

### 3.2. Rương thành tích chương

| Mốc | Thưởng dự kiến |
|---|---|
| 7 sao | Vàng và nguyên liệu nâng cấp |
| 14 sao | Đá cường hóa và mảnh phi cơ |
| 21 sao | Ngọc, hòm nguyên liệu cao cấp và vé Gacha |

Ba rương mỗi chương tương ứng **630 rương** cho 210 chương. Mỗi mốc chỉ được nhận một lần cho mỗi tài khoản, loại ải và chương.

<a id="04"></a>
## 4. Ải thường — Chiến dịch không chiến

Mục tiêu là giúp người chơi luyện điều khiển, hiểu bộ kỹ năng và kiếm nguyên liệu. Mỗi chương phối hợp nhiều loại nhiệm vụ để 420 ải 1–6 có nhịp chơi khác nhau.

| Nhiệm vụ | Mục tiêu |
|---|---|
| Tiêu diệt | Hạ toàn bộ phi đội địch |
| Sinh tồn | Sống sót hết thời gian quy định |
| Hộ tống | Đưa tàu vận tải đến đích an toàn |
| Phòng thủ | Giữ căn cứ trước nhiều đợt tấn công |
| Phá hủy | Phá radar, ụ pháo hoặc trạm năng lượng |
| Truy kích | Hạ mục tiêu trước khi nó trốn thoát |
| Giải cứu | Phá vòng vây và bảo vệ đồng minh |
| Chiếm cứ điểm | Kiểm soát vùng trời đủ thời gian |
| Đánh chặn | Chặn đoàn tàu trước khi chúng vượt phòng tuyến |
| Mini Boss | Hạ chiến hạm cỡ trung, có thể dùng ở ải 6 |

Mini Boss là mục tiêu phụ của ải thường trong chương. Tàu mẹ vẫn là Boss chính tại ải 7.

### Ví dụ chương 01 — Quần đảo bầu trời

| Ải | Tên | Điều kiện thắng |
|---|---|---|
| 1-1 | Xuất kích | Tiêu diệt 8 phi cơ |
| 1-2 | Đội hình đột kích | Tiêu diệt 3 đợt quân |
| 1-3 | Chuyến hàng cuối | Hộ tống tàu vận tải |
| 1-4 | Vùng trời đỏ | Phá hủy 4 trạm radar |
| 1-5 | Phòng tuyến cuối | Bảo vệ căn cứ 120 giây |
| 1-6 | Đội trưởng tiên phong | Tiêu diệt Mini Boss |
| 1-7 | Pháo đài trên không | Hạ tàu mẹ Goliath MK-I |

Thời lượng mục tiêu là 2–5 phút cho ải thường và 4–8 phút cho trận Boss. Mỗi nhiệm vụ phải ghi rõ điều kiện thất bại, chẳng hạn hết giờ, mất mục tiêu hộ tống, căn cứ bị phá hoặc toàn đội hết khả năng hồi sinh.

<a id="05"></a>
## 5. Ải tinh anh — Thử thách chiến thuật

Tinh anh là một nhánh chiến dịch riêng, vẫn có đủ ba độ khó. Đội hình, vai trò phi cơ, khả năng phối hợp và cách xử lý cơ chế cần có giá trị thực tế.

| Đặc điểm | Thường | Tinh anh |
|---|---|---|
| Địch | Phi cơ phổ thông | Phi cơ nâng cấp |
| AI | Đơn giản | Phối hợp đội hình |
| Kỹ năng | Cơ bản | Dùng combo |
| Boss | 2–3 giai đoạn | 3–4 giai đoạn |
| Môi trường | Ít hiệu ứng | Nhiều hiệu ứng |
| Hồi sinh | Dễ tiếp cận | Giới hạn |
| Thưởng | Vật liệu cơ bản | Đá vai trò, mảnh cao cấp |

Mỗi ải tinh anh có thể kết hợp 1–3 điều kiện. Giao diện cần báo trước để người chơi có cơ hội đổi đội hình.

| Điều kiện | Tác động |
|---|---|
| Bão điện từ | Các vùng sét gây nhiễu kỹ năng |
| Sương mù | Giảm khoảng cách phát hiện |
| Giáp phản lực | Địch có khiên tái tạo |
| Vùng cấm bay | Thu hẹp một phần vùng chiến đấu |
| Mưa thiên thạch | Phải né các vật thể rơi |
| Quá tải năng lượng | Hai phe giảm thời gian hồi chiêu |
| Nhiễu radar | Tạm mất khóa mục tiêu |
| Tiếp viện | Địch nhận thêm quân theo đợt |
| Liên kết sinh mệnh | Ưu tiên phá thiết bị hồi máu |
| Cuồng nộ | Địch mạnh dần khi gần hết máu |

<a id="06"></a>
## 6. Ải đua xe — Viễn chinh tốc độ

Giữ tên **Ải đua xe** trên giao diện. Tận dụng điều khiển phi cơ, Drift, tăng tốc, Đua tốc độ và Đua đạo cụ hiện có. Bổ sung đường đua, mục tiêu PvE và thử thách tàu mẹ.

| Nhiệm vụ | Điều kiện thắng |
|---|---|
| Đua tốc độ | Về đích trước AI |
| Đua thời gian | Về đích trước hạn |
| Đua đạo cụ | Dùng vật phẩm để vượt đối thủ |
| Vượt chướng ngại | Né cổng laser và vật cản |
| Thử thách Drift | Đạt số lần Drift thành công |
| Thu thập năng lượng | Thu đủ năng lượng dọc đường |
| Đua sinh tồn | Tránh bị loại tại checkpoint |
| Truy đuổi | Bắt kịp mục tiêu |
| Tiếp sức | Phối hợp hoàn thành các chặng |
| Thoát hiểm | Thoát khỏi vùng trời đang sụp đổ |

### Boss đua mẫu — Chronos, Kẻ săn tốc độ

Tàu mẹ di chuyển phía trước đoàn đua, phóng tên lửa truy đuổi, thả drone chắn đường, tạo cổng laser di động và vùng làm chậm. Boss có thể phá một phần đường đua và làm lộ điểm yếu để người chơi dùng năng lượng thu thập được vô hiệu hóa động cơ.

Mỗi ải chọn một điều kiện thắng chính và hiển thị rõ trước khi xuất phát.

1. Vượt tàu mẹ trước khi hết giờ.
2. Phá các lõi động cơ rồi bắt kịp tàu mẹ.
3. Sống sót và thoát khỏi cuộc truy đuổi.

Trong chế độ đội, tắt tác động bất lợi của đạo cụ lên đồng đội. Kết quả tính theo mục tiêu chung của cả đội. Mỗi nhiệm vụ cần định nghĩa cụ thể cách cộng tiến độ, điều kiện về đích, thời hạn và cách xử lý thành viên mất kết nối.

<a id="07"></a>
## 7. Hệ thống Boss tàu mẹ

### 7.1. Phân bổ theo chương

Đề xuất 14 dòng tàu mẹ nguyên bản, mỗi dòng có 5 hình thái theo 5 chương liên tiếp. Tổng cộng có **70 hình thái**, tính cả mẫu đầu của mỗi dòng. Mỗi hình thái có biến thể hành vi cho Thường, Tinh anh và Đua xe, tương ứng 210 trận Boss. Có thể dùng chung khung Blender giữa ba biến thể, thay bộ phận, kỹ năng và luật thắng theo loại ải.

| Chương | Dòng Boss | Dấu hiệu nhận diện |
|---|---|---|
| 1–5 | Goliath | Pháo đài bọc thép |
| 6–10 | Leviathan | Tàu mẹ dáng cá voi cơ khí |
| 11–15 | Hydra | Nhiều đầu pháo độc lập |
| 16–20 | Tempest | Điều khiển sấm sét |
| 21–25 | Aegis | Khiên năng lượng |
| 26–30 | Hive Queen | Điều khiển đàn drone |
| 31–35 | Kraken | Cánh tay cơ khí khổng lồ |
| 36–40 | Eclipse | Tàng hình và phân thân |
| 41–45 | Chronos | Biến đổi tốc độ |
| 46–50 | Ragnarok | Hỏa lực diện rộng |
| 51–55 | Archangel | Hồi phục và năng lượng |
| 56–60 | Abyss | Hố xoáy trọng lực |
| 61–65 | Oblivion | Pháo hủy diệt |
| 66–70 | Omega | Boss cuối kết hợp nhiều cơ chế |

### 7.2. Kích thước dự kiến

Phi cơ người chơi hiện dài khoảng 10–18 m. Khu vực đánh Boss cần đủ không gian để bay xung quanh, trên và dưới tàu, né đòn và tiếp cận từng điểm yếu.

| Loại | Chiều dài |
|---|---:|
| Mini Boss | 25–45 m |
| Tàu mẹ nhỏ | 70–100 m |
| Tàu mẹ trung bình | 100–150 m |
| Tàu mẹ lớn | 150–200 m |
| Boss cuối | 200–300 m |

Kiểm tra tỷ lệ thật với camera bám đuôi, tốc độ bay, tầm khóa mục tiêu và giới hạn bản đồ trước khi chốt kích thước từng dòng.

<a id="08"></a>
## 8. Phá hủy theo bộ phận và yêu cầu Blender

### 8.1. Bộ phận có máu độc lập

Mỗi bộ phận có mã mục tiêu, máu, trạng thái hoạt động, điểm ngắm và phản hồi khi trúng đòn. Người chơi tự chọn thứ tự vô hiệu hóa các mối đe dọa.

| Bộ phận | Hệ quả khi phá hủy |
|---|---|
| Radar | Giảm khả năng khóa mục tiêu của Boss |
| Pháo trái | Ngừng bắn ở phía trái |
| Pháo phải | Ngừng bắn ở phía phải |
| Động cơ | Giảm tốc độ di chuyển |
| Máy tạo khiên | Mất khả năng tái tạo khiên theo cấu hình |
| Khoang drone | Ngừng thả tàu con từ khoang đó |
| Pháo laser | Vô hiệu hóa đòn laser tương ứng |
| Giáp ngoài | Tăng sát thương nhận vào hoặc mở điểm yếu |
| Lõi chính | Điểm yếu nhận sát thương lớn khi lộ ra |

Cần định nghĩa quy tắc chuyển sát thương từ bộ phận sang thân chính, lúc lõi có thể bị đánh và cách xử lý đòn đang tích năng lượng khi bộ phận bị phá. Không được tạo tình huống mất mục tiêu bắt buộc khiến trận không thể kết thúc.

### 8.2. Phân cấp Blender mẫu

```text
BOSS_01_Goliath
└── Root
    ├── Hull
    ├── Bridge
    ├── Armor_Panels
    ├── Core
    ├── Core_Shield
    ├── Engine_Left
    ├── Engine_Right
    ├── Engine_Center
    ├── Turret_Left
    ├── Turret_Right
    ├── Laser_Cannon
    ├── Missile_Bays
    ├── Drone_Hangar
    ├── Drone_Doors
    ├── Shield_Generators
    ├── Radar
    ├── Destroyed_Parts
    ├── VFX_Points
    ├── Weak_Points
    └── Colliders
```

- Dựng từng hình thái bằng thay đổi hình học thật. Bảo toàn các dấu hiệu nhận diện của dòng tàu mẹ qua năm hình thái.
- Tách tháp pháo, cửa khoang, giáp, động cơ, lõi và các bộ phận có thể bị phá. Đặt pivot theo trục mở, xoay hoặc trượt.
- Điểm phát đạn, laser, drone, khí phụt và hiệu ứng hư hỏng đi theo bộ phận tương ứng. Tách collider, điểm yếu và phần hiển thị.
- Dùng hệ mét và quy ước phi cơ hiện có. Blender hướng trước +Y, hướng lên +Z. Kiểm tra sau khi nhập Unity với +Z trước, +Y lên.
- Lưu nguồn Blender, xuất FBX, tạo prefab Unity, vật liệu và mức chi tiết phù hợp. Kiểm tra trạng thái nghỉ, triển khai, thu lại, hư hỏng và phá hủy. Duyệt mặt trên, dưới, trước, sau và góc nhìn thực tế khi bay gần Boss.

<a id="09"></a>
## 9. Kỹ năng Boss, cảnh báo và phản ứng

Mỗi Boss dự kiến kết hợp 4–7 kỹ năng dùng chung với 1–2 kỹ năng đặc trưng. Gắn từng kỹ năng với bộ phận phát chiêu, giai đoạn, mục tiêu, thời gian báo trước, thời lượng tác động, hồi chiêu, VFX, âm thanh và điều kiện vô hiệu hóa.

| Kỹ năng | Hành vi |
|---|---|
| Pháo liên thanh | Bắn đạn thường theo loạt |
| Đạn tỏa tròn | Phóng vòng đạn năng lượng có khoảng trống để né |
| Laser quét | Quét một vùng chiến trường |
| Laser hội tụ | Khóa mục tiêu rồi phóng tia lớn |
| Tên lửa truy đuổi | Bám theo người chơi |
| Mưa tên lửa | Đánh dấu và tấn công nhiều vùng |
| Triệu hồi tàu con | Thả phi đội chiến đấu từ khoang |
| Drone sửa chữa | Hồi máu cho tàu mẹ |
| Khiên năng lượng | Bảo vệ lõi và bộ phận |
| Sóng xung kích | Đẩy lùi các phi cơ gần Boss |
| Bom điện từ | Gây nhiễu kỹ năng |
| Lực hút trọng trường | Kéo phi cơ về một vị trí |
| Bãi mìn không gian | Tạo vùng nguy hiểm tạm thời |
| Dịch chuyển | Đổi vị trí giao chiến |
| Cuồng nộ | Tăng tốc độ tấn công |
| Pháo tận diệt | Chiêu cuối sát thương rất lớn |

### Cảnh báo trước đòn đánh

- Laser hiện đường cảnh báo đỏ theo hướng bắn hoặc vùng quét.
- Tên lửa có âm thanh và biểu tượng khóa mục tiêu.
- Đòn diện rộng hiển thị vùng nguy hiểm trong không gian 3D, nhìn được từ camera sau phi cơ.
- Pháo lớn tích tụ năng lượng. Chiêu cuối có cảnh báo trên HUD và âm thanh riêng.
- Mọi đòn nguy hiểm phải có phương án phản ứng. Phi công có thể nhào lộn bằng **C + hướng**, dùng kỹ năng phòng thủ tương ứng của hệ Đỡ đòn, khiên hoặc tăng tốc.
- Kiểm tra tổ hợp đòn để không bịt hết đường thoát, nhất là khi chơi một mình. Cảnh báo, thời điểm gây sát thương và trạng thái hủy chiêu phải đồng bộ giữa các máy.

<a id="10"></a>
## 10. Trận Boss mẫu — Goliath, Pháo Đài Trên Không

Goliath là tàu mẹ giáp xám đen, năng lượng cam đỏ, hai khoang chứa phi cơ và ba động cơ lớn. Kịch bản sau mô tả bộ cơ chế đầy đủ. Mỗi hình thái chỉ dùng các bộ phận và kỹ năng đã mở ở chương đó.

### 10.1. Giai đoạn trận đấu

| Máu thân | Hành vi | Mục tiêu cho người chơi |
|---|---|---|
| 100% đến trên 70% | Bay chậm theo quỹ đạo, pháo liên thanh, tên lửa, triệu hồi hai tàu con nếu có khoang | Né đạn, phá hai ụ súng, dọn tàu con |
| Từ 70% đến trên 35% | Mở giáp hông, quét laser, thả drone sửa chữa, bật hai máy tạo khiên nếu có | Ưu tiên drone và máy tạo khiên để tiếp tục gây sát thương |
| Từ 35% trở xuống | Giáp vỡ, lộ lõi, động cơ đỏ, tăng nhịp bắn, mưa tên lửa và pháo tận diệt nếu đã mở | Né chiêu lớn và tập trung vào lõi |

Mỗi mốc chỉ kích hoạt một lần. Bộ phận đã bị phá sẽ không tự hoạt động lại khi chuyển giai đoạn, trừ khi cơ chế sửa chữa được báo rõ. Mẫu đầu chưa có máy tạo khiên không được yêu cầu phá khiên.

### 10.2. Kết thúc trận

Các ụ pháo nổ lần lượt → động cơ tắt → tàu nghiêng và rơi → lõi phát nổ → camera điện ảnh ngắn → kết quả và thưởng. Chốt thắng thua một lần để việc bỏ qua cảnh hoặc kết nối lại không làm phát thưởng trùng.

### 10.3. Năm hình thái

| Chương | Hình thái | Bổ sung |
|---|---|---|
| 1 | Goliath MK-I | Pháo cơ bản và tên lửa |
| 2 | Goliath MK-II | Ụ laser |
| 3 | Goliath MK-III | Khoang drone và tàu con |
| 4 | Goliath MK-IV | Giáp mở rộng và máy tạo khiên |
| 5 | Goliath Overlord | Lõi năng lượng lớn và pháo tận diệt |

<a id="11"></a>
## 11. Chơi đội tối đa ba người

### 11.1. Cách tham gia

| Hình thức | Hành vi |
|---|---|
| Đơn đấu | Một người tự vượt ải |
| Tạo phòng | Tạo mã phòng mời bạn bè |
| Nhập mã | Tham gia phòng đã có |
| Ghép nhanh | Tự tìm người cùng loại ải, chương, ải và độ khó phù hợp |

Cho bắt đầu khi có 1, 2 hoặc 3 người. Không tự lấp chỗ trống bằng bot đồng minh trong bản đầu. Có thể bổ sung tùy chọn bot hỗ trợ sau. Giao diện phòng hiển thị ba vị trí, phi cơ 3D, vai trò, lực chiến, trạng thái sẵn sàng và mục tiêu chung.

### 11.2. Hệ số theo số người

| Thông số | 1 người | 2 người | 3 người |
|---|---:|---:|---:|
| Máu Boss | ×1 | ×1,70 | ×2,35 |
| Sát thương Boss | ×1 | ×1,05 | ×1,10 |
| Số quân | ×1 | ×1,4 | ×1,8 |
| Thưởng lặp lại cá nhân | 100% | 110% | 120% |

Khóa số người dùng để tính độ khó khi bắt đầu trận. Không thay đổi máu Boss khi một người thoát. Mục tiêu là để đội phối hợp tốt có lợi thế. Cần thử nghiệm cách kết hợp các hệ số với độ khó, giới hạn số địch đồng thời và cách làm tròn.

### 11.3. Hồi sinh

- Phi công bị hạ chờ cứu 15 giây. Đồng đội đến gần và thực hiện cứu trong 3 giây.
- Phi cơ Hỗ trợ cứu nhanh hơn. Khi hồi sinh, nhận lại 40% máu và miễn sát thương ngắn.
- Solo có số lượt tự hồi sinh giới hạn. Tinh anh hạn chế hồi sinh hơn Thường.
- Phải chốt bán kính cứu, điều kiện hủy cứu, số lượt tự hồi sinh và quy tắc thua khi toàn đội bị hạ.
- Nhiệm vụ đua dùng quy tắc trở về checkpoint hoặc bị loại theo loại thử thách.

### 11.4. Luật phòng và tiến độ

- Chỉ chủ phòng đổi ải và độ khó. Thay đổi cấu hình yêu cầu thành viên xác nhận lại.
- Mỗi người chọn phi cơ mình sở hữu. Server kiểm tra quyền sử dụng và tình trạng mở ải.
- Người chưa mở ải không được nhận tiến độ vượt trước. Người đã vượt được quay lại giúp bạn bè.
- Thành tích, mốc sao và thưởng tính riêng cho từng tài khoản. Không chia nhỏ phần thưởng của một người cho cả đội.
- Cho phép nối lại trong thời gian giới hạn. Khi nối lại, đồng bộ vị trí, máu, mục tiêu, đợt quân, thời gian và trạng thái từng bộ phận Boss.
- Chốt thêm cách xử lý chủ phòng rời, người không tham gia chiến đấu, người rời sớm và quyền nhận thưởng trong các trường hợp này.

<a id="12"></a>
## 12. Sáu vai trò phi cơ

Dùng vai trò hiện có từ `roleId`. Đội hình là gợi ý. Người mới chưa có đủ vai trò vẫn được chơi.

| Vai trò | Nhiệm vụ trong Viễn chinh |
|---|---|
| Chiến Binh | Gây sát thương liên tục, tiêu diệt phi đội |
| Đỡ đòn | Thu hút hỏa lực và che chắn đồng đội |
| Sát thủ | Tiếp cận điểm yếu và phá radar |
| Hỗ trợ | Hồi máu, tạo khiên và cứu đồng đội |
| Xạ thủ | Phá bộ phận từ xa |
| Pháo kích | Dọn quân và gây sát thương diện rộng |

| Đội hình tham khảo | Phù hợp |
|---|---|
| Đỡ đòn + Hỗ trợ + Xạ thủ | Đánh Boss an toàn |
| Chiến Binh + Sát thủ + Pháo kích | Dồn sát thương nhanh |
| Đỡ đòn + Hỗ trợ + Pháo kích | Phòng thủ và sinh tồn |
| Chiến Binh + Chiến Binh + Hỗ trợ | Linh hoạt nhiều nhiệm vụ |

<a id="13"></a>
## 13. Lực chiến và tăng trưởng PvE

Đề xuất hiển thị **lực chiến (CP)** để ước lượng độ phù hợp của phi cơ với ải. Tính từ chỉ số thực, nâng cấp Động cơ, Giáp, Vũ khí, bậc tiến hóa và giá trị kỹ năng theo vai trò. Cần phản ánh cả hồi phục, tạo khiên, khả năng bảo vệ và cơ động. Với ải đua cần đánh giá riêng tốc độ và điều khiển.

| Hạng | Cấp | CP minh họa |
|---|---:|---:|
| A | 1 | 1.000 |
| A | 30 | 4.500 |
| S | 1 | 1.500 |
| S | 40 | 8.000 |
| SSR | 1 | 2.200 |
| SSR | 50 | 13.000 |

Các giá trị này chỉ để minh họa giao diện. Chưa có công thức CP chính thức. Màu xanh khi đạt hoặc vượt đề xuất, vàng khi thiếu nhẹ đến khoảng 20%, đỏ khi thiếu nhiều hơn. Kèm số và chữ để người chơi hiểu mà không phụ thuộc vào màu. **Không khóa quyền vào ải chỉ vì thiếu CP.**

Mức tăng chỉ số trong `WorkshopStats.cs` hiện khá nhẹ so với hành trình 70 chương. Cần mô phỏng tiến trình của người chơi mới, người chơi không có SSR và đội hình tối đa. Nếu cần, dùng hệ số riêng cho PvE để giữ cân bằng PvP. Độ khó nên tăng thêm qua mục tiêu, AI và cơ chế mới thay vì chỉ tăng máu.

<a id="14"></a>
## 14. Phần thưởng và kinh tế game

### 14.1. Nguồn nhận

Tận dụng kho nguyên liệu và mảnh phi cơ hiện có trong Xưởng. “Ưu tiên” là nguồn có lợi thế tương đối, chưa xác định xác suất cụ thể.

| Vật phẩm | Thường | Tinh anh | Đua xe |
|---|---|---|---|
| Vàng | Có | Có | Có |
| Ngọc | Mốc sao | Mốc sao | Mốc sao |
| Lõi động cơ | Có | Có | Ưu tiên |
| Hợp kim giáp | Có | Ưu tiên | Có |
| Chip hỏa lực | Có | Ưu tiên | Có |
| Đá cường hóa vai trò | Ít | Ưu tiên | Ít |
| Mảnh phi cơ A | Có | Có | Có |
| Mảnh phi cơ S | Boss | Có | Boss |
| Mảnh phi cơ SSR | Hiếm | Boss | Hiếm |
| Vé Gacha | Rương | Rương | Rương |

Đá vai trò dùng sáu loại hiện có gồm Đá Cuồng Phong, Đá Thiết Thành, Đá Hư Ảnh, Đá Sinh Mệnh, Đá Ưng Nhãn và Đá Hủy Diệt. Khi hiển thị thưởng phải dùng đúng hình vật liệu, cấp và biểu tượng mảnh tương ứng.

### 14.2. Cấp nguyên liệu theo tiến độ

| Chương | Chủ yếu | Thưởng đặc biệt |
|---|---|---|
| 1–10 | I | Nguyên liệu II |
| 11–20 | I, II | Đá vai trò II |
| 21–30 | II | Nguyên liệu III |
| 31–40 | II, III | Mảnh phi cơ S |
| 41–50 | III | Đá vai trò III |
| 51–60 | III | Nguyên liệu IV từ rương |
| 61–70 | III, IV | Nguyên liệu V từ mốc thành tích |

Giữ quy tắc Gacha rơi nguyên liệu I–III. Cấp IV–V chủ yếu đến từ ghép 3 nguyên liệu cùng loại, cùng cấp thành 1 cấp kế tiếp và phần thưởng Viễn chinh giới hạn. Cần chốt tỷ lệ cấp IV ở chương cuối để tránh làm mất giá trị ghép.

### 14.3. Phân loại thưởng

| Nguồn | Quy tắc dự kiến |
|---|---|
| Vượt lần đầu | Thưởng lớn, một lần cho mỗi ải |
| Vượt lại | Vàng và vật liệu thông thường |
| Đạt thêm sao | Cấp phần chênh lệch mốc sao chưa nhận, một lần |
| Hạ Boss | Hòm Boss theo cấu hình lượt nhận |
| Đủ sao chương | Nhận rương tại 7, 14 và 21 sao |

Chỉ áp hệ số độ khó và đội lên nhóm phần thưởng được định nghĩa rõ. Không tự động nhân ngọc, mốc sao, rương hoặc thưởng lần đầu. Cần tính số lượt chơi và thời gian để nâng đủ ba nhánh, đột phá và ghép phi cơ từng hạng trước khi chốt lượng rơi. Đối chiếu với Gacha và tiếp tế hằng ngày để tránh cấp trùng hoặc làm mất giá trị nguồn khác.

<a id="15"></a>
## 15. Thể lực, càn quét và liên kết Xưởng

Hai cơ chế này đang được đề xuất để điều tiết số lượt nhận thưởng. Có thể ra mắt sau khi thử nghiệm vòng chơi chính.

### 15.1. Thể lực

| Nội dung | Giá trị thử nghiệm |
|---|---:|
| Thể lực tối đa | 180 |
| Hồi 1 thể lực | 5 phút |
| Ải thường | 5 |
| Boss thường | 8 |
| Ải tinh anh | 10 |
| Boss tinh anh | 15 |
| Ải đua | 5 |
| Boss đua | 8 |

Nếu hết thể lực, đề xuất cho luyện tập và hiện rõ không nhận thưởng lặp lại. Cần quyết định thời điểm trừ, hoàn khi lỗi, tiêu hao khi thất bại, quyền nhận sao khi luyện tập và cách xử lý từng thành viên thiếu thể lực. Server tính hồi thể lực theo thời gian máy chủ.

### 15.2. Càn quét

- Mở càn quét sau khi đạt ba sao ở ải tương ứng.
- Có lựa chọn 1, 5, 10 hoặc tối đa theo thể lực và giới hạn lượt.
- Trước khi xác nhận, hiển thị ải, số lượt, tổng chi phí, thể lực còn lại và nhóm thưởng có thể nhận.
- Server kiểm tra số sao, chi phí, giới hạn và quyền sở hữu. Chỉ cấp thưởng hợp lệ cho lượt lặp lại. Không cấp lại thưởng lần đầu, rương sao hay thưởng đội khi không tham gia đội.
- Trả một bảng tổng kết và cập nhật kho nguyên liệu ngay.

### 15.3. Nguồn nhận trong Xưởng

Khi thiếu nguyên liệu, bấm **Nguồn nhận** để xem các ải có thể kiếm vật liệu, trạng thái mở khóa và lối tắt tới ghép nguyên liệu hoặc Gacha. Ví dụ minh họa:

```text
HỢP KIM GIÁP III         Đang có 12/30

Ải thường 32-4           [Đến ngay]
Ải tinh anh 28-6         [Đến ngay]
Ghép nguyên liệu         [Ghép]
Nhà máy Gacha            [Gacha]
```

Danh sách phải sinh từ bảng thưởng thật và tiến độ của tài khoản. Giữ lựa chọn phi cơ và nhánh nâng cấp khi người chơi quay lại Xưởng.

<a id="16"></a>
## 16. Bản đồ và môi trường

Đề xuất 14 vùng, mỗi vùng 5 chương. Dùng bộ asset chung của vùng rồi thay bố cục, ánh sáng, đường bay, vị trí mục tiêu, đợt quân và chướng ngại. Mỗi vùng cần không gian cho nhiệm vụ thường, đấu tàu mẹ và đường đua.

| Chương | Vùng | Đặc trưng |
|---|---|---|
| 1–5 | Quần đảo bầu trời | Đảo bay và thác nước |
| 6–10 | Đại dương vô tận | Biển và chiến hạm |
| 11–15 | Sa mạc đỏ | Hẻm núi và bão cát |
| 16–20 | Vùng trời giông bão | Sét và mây đen |
| 21–25 | Thành phố tương lai | Cao ốc và cầu năng lượng |
| 26–30 | Rừng nguyên sinh | Cây khổng lồ và thác nước |
| 31–35 | Bắc cực | Núi băng và bão tuyết |
| 36–40 | Thành phố hoang tàn | Công trình đổ nát |
| 41–45 | Vùng không gian méo | Cổng dịch chuyển |
| 46–50 | Núi lửa | Dung nham và tro bụi |
| 51–55 | Thánh địa trên không | Kiến trúc trắng vàng |
| 56–60 | Vực thẳm | Đảo đá đen và trọng lực |
| 61–65 | Pháo đài vũ trụ | Trạm không gian |
| 66–70 | Trung tâm tận thế | Hạm đội Boss cuối |

<a id="17"></a>
## 17. Hiện trạng, server Go và cơ sở dữ liệu

### 17.1. Đối chiếu với dự án

| Hệ thống | Hiện trạng đã quan sát | Phần cần làm |
|---|---|---|
| [Sảnh](../Assets/_Game/Scripts/LobbyScreen.cs) | Có nút và nội dung mẫu “Chương 2 • 4/8” | Mở chiến dịch, thay bằng tiến độ thật |
| [Điều phối trận](../Assets/_Game/Scripts/MatchManager.cs) | Trận chiến hai đội, sinh phi cơ, căn cứ và bot | Thêm luật PvE, đợt quân, mục tiêu và kết quả riêng |
| [AI](../Assets/_Game/Scripts/BotBrain.cs) | Đã có bot chiến đấu | Bổ sung AI tàu con, đội hình, hộ tống và Boss |
| [Sát thương](../Assets/_Game/Scripts/Damageable.cs) | Mô hình máu dùng chung, máy khách chờ kết quả sát thương | Máu bộ phận, giáp, điểm yếu và trạng thái phá hủy |
| [Phòng](../Assets/_Game/Scripts/Net/NetGame.cs) và [kết nối](../Assets/_Game/Scripts/Net/RoomService.cs) | 6 chỗ chia 2 đội, mã 4 số, Unity Lobby và Relay, có cơ chế nối lại | Phòng PvE tối đa 3 người cùng phe và hàng chờ ghép nhanh |
| [Đua](../Assets/_Game/Scripts/Race/RaceManager.cs) và [đường đua](../Assets/_Game/Scripts/Race/RaceTrack.cs) | Đua tốc độ, đạo cụ, đường khép kín dựng từ điểm uốn | Thêm đường đua theo vùng, mục tiêu đội và Boss đua |
| Boss | Chưa có hệ thống tàu mẹ hoàn chỉnh | Điều khiển, giai đoạn, bộ phận, kỹ năng và đồng bộ |
| [Xưởng](../Assets/_Game/Scripts/WorkshopStats.cs) và [vật liệu](../server/internal/store/workshop.go) | Đã có nâng cấp, kho và tiếp tế ngày | Nguồn nhận, thưởng PvE và CP |
| [API Go](../server/internal/httpapi/api.go) và [MongoDB](../server/internal/store/mongo_game.go) | Có tài khoản, phi cơ, Gacha và Xưởng | API lượt chơi, tiến độ, sao, thưởng và dữ liệu chiến dịch |

### 17.2. Mô hình dữ liệu đề xuất

Dùng cấu hình theo dữ liệu để quản lý 1.470 ải. Mỗi ải có một bản ghi và ba cấu hình độ khó. Tách danh mục dùng chung, dữ liệu cá nhân và lịch sử giao dịch.

| Collection dự kiến | Chức năng và khóa chính về nghiệp vụ |
|---|---|
| `expedition_regions` | 14 vùng, mã vùng, môi trường và bộ đường đua |
| `expedition_chapters` | 210 chương, loại + số chương, vùng, cổng mở và rương |
| `expedition_stages` | 1.470 mã ải, nhiệm vụ, độ khó, đợt quân, Boss, bảng thưởng |
| `expedition_bosses` | Dòng và hình thái, prefab, bộ phận, giai đoạn, kỹ năng, biến thể theo nhánh |
| `expedition_rewards` | Bảng thưởng có phiên bản, nhóm vật phẩm, tỷ lệ, số lượng và giới hạn |
| `player_expeditions` | Tiến độ từng tài khoản theo ải, sao cao nhất, lần đầu thắng và vị trí tiếp tục |
| `expedition_runs` | Mã lượt, tổ đội, cấu hình đã chốt, thời điểm, trạng thái và kết quả |
| `expedition_claims` | Biên nhận thưởng theo tài khoản, loại thưởng, đối tượng và mốc hoặc lượt |
| `player_energy` | Thể lực từng tài khoản và mốc thời gian hồi gần nhất nếu áp dụng |

Dùng khóa duy nhất cho mã ải và cặp tài khoản–ải. Mỗi rương chương phải có khóa duy nhất theo tài khoản, loại, chương, mốc. Mỗi biên nhận kết quả có khóa theo lượt và người chơi. Tránh dùng trường `star` của phi cơ để lưu sao Viễn chinh.

### 17.3. Ví dụ cấu hình ải

```json
{
  "stageId": "NORMAL_01_07",
  "type": "normal",
  "chapter": 1,
  "stage": 7,
  "name": "Pháo đài trên không",
  "regionId": "sky_islands",
  "isBoss": true,
  "bossId": "GOLIATH_MK1",
  "maxPlayers": 3,
  "timeLimit": 300,
  "energyCost": 8,
  "difficulties": [
    { "stars": 1, "recommendedPower": 1200 },
    { "stars": 2, "recommendedPower": 1800 },
    { "stars": 3, "recommendedPower": 2500 }
  ]
}
```

Thời gian trong ví dụ tính bằng giây. Khi triển khai bổ sung khóa phiên bản, trạng thái phát hành, điều kiện mở, tham chiếu nhiệm vụ, đường đua, đợt quân, bảng thưởng và điều kiện kết thúc. Trình kiểm tra dữ liệu phải phát hiện ải trùng, thiếu độ khó, ải 7 thiếu Boss hoặc tài nguyên tham chiếu không tồn tại.

### 17.4. API dự kiến

| Phương thức | Đường dẫn | Mục đích |
|---|---|---|
| GET | `/api/expedition` | Tổng quan ba nhánh và điểm tiếp tục |
| GET | `/api/expedition/chapters` | Danh sách chương, sao, khóa và trạng thái rương |
| GET | `/api/expedition/stages/{id}` | Chi tiết ải và độ khó |
| POST | `/api/expedition/start` | Kiểm tra điều kiện và tạo lượt chơi |
| POST | `/api/expedition/finish` | Xác minh kết quả, lưu tiến độ, trả biên nhận |
| POST | `/api/expedition/claim` | Nhận rương đủ điều kiện |
| POST | `/api/expedition/sweep` | Càn quét và trả tổng thưởng |
| POST | `/api/expedition/matchmaking` | Đăng ký tìm đội phù hợp |
| GET | `/api/expedition/energy` | Trạng thái thể lực và thời gian hồi |

Chốt thêm cơ chế kiểm tra trạng thái, hủy ghép, tiếp tục lượt và lấy lại biên nhận khi mất mạng. API dùng xác thực tài khoản đang có. Không lấy danh tính người nhận từ tham số tự khai của máy khách.

### 17.5. Xác minh kết quả và cấp thưởng

Hiện chủ phòng Unity quyết định máu, đòn trúng và thắng thua. Relay vận chuyển dữ liệu giữa các máy. Với phần thưởng có giá trị lâu dài, cần thiết kế khả năng xác minh kết quả của server trước khi phát hành.

1. Server xác nhận tài khoản, quyền mở ải, phi cơ sở hữu, đội 1–3 người, độ khó, thể lực và giới hạn lượt.
2. Cấp mã lượt duy nhất, ghi lại thành viên, cấu hình, phiên bản thưởng và thời điểm bắt đầu. Ngăn tạo trùng khi gửi lại yêu cầu.
3. Xác thực diễn biến có liên quan đến điều kiện thắng. Với thưởng giá trị cao, cần chọn phương án mô phỏng hoặc xác minh trận phía server. Chỉ kiểm tra thời gian và lời xác nhận của chủ phòng là chưa đủ.
4. Server tự suy ra sao từ độ khó đã chốt và kết quả hợp lệ, tự tính vàng, ngọc, mảnh, vật liệu và mốc thưởng. Máy khách không được tự quyết định số lượng.
5. Cập nhật tiến độ, tồn kho, thể lực và biên nhận cùng một giao dịch hoặc cơ chế nhất quán tương đương. Khi nhận lại cùng yêu cầu, trả biên nhận cũ và không cộng thêm vật phẩm.
6. Mỗi tài khoản nhận phần hợp lệ của mình. Kiểm tra va chạm với nâng cấp, ghép vật phẩm, Gacha và tiếp tế đang diễn ra đồng thời.
7. Lưu vết lượt bỏ dở, kết nối lại, hết hạn, phần thưởng đã cấp và lỗi để có thể đối soát. Chưa cấp thưởng thật cho luồng chưa xác minh được kết quả.

<a id="18"></a>
## 18. Kiến trúc Unity đề xuất

Tách Viễn chinh thành module riêng. Dùng lại phi cơ, điều khiển, kỹ năng, bộ nhận sát thương, lớp mạng và giao diện có thể dùng chung. Các đường dẫn sau là cấu trúc dự kiến, chưa tạo file triển khai.

```text
Assets/_Game/
├── Scripts/
│   └── Expedition/
│       ├── ExpeditionManager.cs
│       ├── ExpeditionScreen.cs
│       ├── ExpeditionMap.cs
│       ├── ExpeditionStage.cs
│       ├── ExpeditionRoom.cs
│       ├── ExpeditionNetwork.cs
│       ├── ExpeditionAPI.cs
│       ├── ExpeditionRewards.cs
│       ├── ExpeditionHUD.cs
│       ├── WaveManager.cs
│       ├── MissionManager.cs
│       ├── EnemyAI.cs
│       ├── Boss/
│       │   ├── BossController.cs
│       │   ├── BossBrain.cs
│       │   ├── BossPhase.cs
│       │   ├── BossPart.cs
│       │   ├── BossSkills.cs
│       │   └── BossEffects.cs
│       └── Race/
│           ├── ExpeditionRace.cs
│           └── RaceBoss.cs
├── Models/
│   ├── Bosses/
│   ├── Enemies/
│   └── Environment/
└── Resources/
    └── Expedition/
```

### Các điểm tích hợp cần kiểm tra trước

- [RaceParts.cs](../Assets/_Game/Scripts/Race/RaceParts.cs) hiện có `Battle`, `RaceSpeed`, `RaceItem`. Một số nhánh trong `MatchManager` và `HUD` coi mọi chế độ khác `Battle` là đua. Tách điều kiện chọn luật trận, điều khiển, HUD và màn hình kết quả trước khi thêm PvE.
- Giữ phòng PvP sáu chỗ. Tạo cấu hình phòng PvE 1–3 người cùng phe. Địch, Boss và drone dùng danh sách thực thể riêng, không chiếm chỗ người chơi.
- Cách đánh số hiện tại dành mã cho phi cơ, căn cứ và thùng. Cần định danh riêng cho từng địch, bộ phận Boss, mục tiêu nhiệm vụ và vật thể tạm thời. Đồng bộ cả trạng thái hiện tại khi có người nối lại.
- HUD hiển thị mục tiêu, đợt quân, thời gian, máu và giai đoạn Boss, điểm yếu đang ngắm, cảnh báo, trạng thái đồng đội và cứu hộ. Trong đua ưu tiên checkpoint, thời gian và mục tiêu chung.
- Không sửa chỉ số PvP để cân bằng PvE. Kiểm tra đủ loại phi cơ, các hình thái S/SSR, điều khiển đua, phím C theo vai trò, kỹ năng và khóa chuột trên Windows và WebGL.

<a id="19"></a>
## 19. Asset và hiệu năng

| Hạng mục | Khối lượng ước tính |
|---|---:|
| Dòng Boss nguyên bản | 14 |
| Hình thái Boss gồm cả mẫu gốc | 70 |
| Mini Boss | 7–14 |
| Phi cơ địch | 8–12 |
| Drone địch | 5–8 |
| Tàu vận tải và hỗ trợ | 3–5 |
| Công trình chiến đấu | 10–15 |
| Bộ môi trường | 14 |
| Bộ đường đua | 14 |
| Kỹ năng Boss dùng chung | 16 |
| Kỹ năng Boss đặc trưng | 14–28 |
| Hình nền vùng chiến dịch | 14 |
| Biểu tượng nhiệm vụ | 15–20 |
| Bộ rương thưởng | 3–5 |
| VFX và âm thanh | Phân biệt từng dòng Boss |

### Yêu cầu tối ưu Windows và WebGL

- Tạo LOD0, LOD1, LOD2 cho Boss. Kiểm tra khả năng nhìn thấy điểm yếu, cảnh báo và hướng tấn công ở mọi mức chi tiết.
- Chỉ tải Boss, địch, môi trường và đường đua của nội dung cần chơi. Chia gói theo vùng, giải phóng tài nguyên cũ khi rời trận. Tránh nạp trước cả 70 hình thái.
- Dùng chung hình học, vật liệu và bộ phận phù hợp. Tái sử dụng đối tượng cho đạn, tên lửa, drone, VFX và âm thanh ngắn. Giới hạn số lượng hoạt động đồng thời.
- Kiểm tra thời gian tải, bộ nhớ, tốc độ khung hình và lưu lượng mạng trong tình huống ba người cùng đánh Boss có nhiều tàu con. Đo thực tế trên bản EXE và WebGL trước khi chốt ngân sách.
- Với bản web trên GitHub Pages, cần kiểm tra đường dẫn gói nội dung, phiên bản bộ nhớ đệm và hành vi khi tải vùng thất bại. Server Go tiếp tục là dịch vụ riêng.

<a id="20"></a>
## 20. Lộ trình triển khai đề xuất

| Giai đoạn | Công việc | Kết quả cần kiểm tra |
|---|---|---|
| 1 | Thiết kế UI và concept | Duyệt luồng, bản đồ, tám bộ ảnh và nhận diện Boss |
| 2 | Dữ liệu và server Go | Cấu hình đủ 1.470 vị trí ải, lưu sao, mở khóa và hợp đồng API |
| 3 | Giao diện Unity | Chọn loại, chương, ải, độ khó và phi cơ |
| 4 | Chiến đấu PvE | Đợt quân, AI, nhiệm vụ, thắng thua và HUD |
| 5 | Hệ thống Boss | Bộ phận, khóa mục tiêu, giai đoạn, kỹ năng và cảnh báo |
| 6 | Blender, VFX và âm thanh | Năm hình thái Goliath hoạt động trong game |
| 7 | Multiplayer | Phòng 1–3 người, ghép nhanh, cứu hộ và nối lại |
| 8 | Tinh anh và đua | Điều kiện đặc biệt, nhiệm vụ đua phối hợp và Boss đua |
| 9 | Kinh tế game | Thưởng, rương, thể lực, càn quét và nguồn nhận trong Xưởng |
| 10 | Mở rộng nội dung | Hoàn thiện 70 chương mỗi loại, 14 dòng Boss và kiểm thử toàn bộ |

Phân biệt dữ liệu vị trí ải với nội dung chơi được. Chỉ mở những ải đã có nhiệm vụ, tài nguyên, Boss, phần thưởng và kiểm thử tương ứng. Kiểm tra phương án xác minh trận ngay ở giai đoạn 2 để tránh phải thay kiến trúc sau khi làm multiplayer.

<a id="21"></a>
## 21. Phạm vi bản chơi thử đầu tiên

Đề xuất hoàn thiện một vùng để đánh giá trải nghiệm trước khi nhân rộng. Mục tiêu cuối vẫn là 70 chương cho mỗi loại.

| Hạng mục | Bản chơi thử |
|---|---|
| Ải thường | 5 chương × 7 ải |
| Ải tinh anh | 5 chương × 7 ải |
| Ải đua xe | 5 chương × 7 ải |
| Tổng | **15 chương, 105 ải**, gồm 90 nhiệm vụ và 15 trận Boss |
| Tổng số sao | **315** |
| Boss | Goliath với 5 hình thái và biến thể theo từng nhánh |
| Khu vực | Quần đảo bầu trời |
| Quy mô đội | Solo, 2 người, 3 người |

Hệ thống dữ liệu hỗ trợ đủ 70 chương mỗi loại ngay từ đầu. Những chương chưa có nội dung hoàn chỉnh được khóa và hiện **Đang phát triển**. Không tính nhầm là ải đã có thể chơi. Bản chơi thử dùng Goliath cho cả nhánh đua. Chronos ở mục 6 là ví dụ cho vùng 41–45.

<a id="22"></a>
## 22. Danh sách concept cần duyệt trước khi dựng

| Bộ ảnh | Nội dung cần thể hiện |
|---:|---|
| 1 | Màn chọn ba loại ải, thẻ minh họa, chương, sao và nút tiếp tục |
| 2 | Bản đồ bảy nút, trạng thái khóa, đường kết nối, tàu mẹ và rương sao |
| 3 | Chi tiết ải, độ khó, lực chiến, mục tiêu, thưởng và model Boss |
| 4 | Phòng ba người, ba phi cơ, vai trò, mã phòng và trạng thái sẵn sàng |
| 5 | Goliath MK-I đến Overlord, so sánh hình dáng và bộ phận theo từng hình thái |
| 6 | Trận đánh Boss từ camera người chơi, thanh máu, điểm yếu, cảnh báo laser |
| 7 | Đường đua với tàu mẹ, luồng bay, cổng laser, checkpoint và mục tiêu đội |
| 8 | Màn chiến thắng, sao tăng thêm, thưởng cá nhân, MVP và lựa chọn tiếp theo |

Đối chiếu phong cách với sảnh, Nhà máy Gacha, Xưởng chế tạo và camera trong trận hiện tại. Chốt hình dáng tàu mẹ và tỷ lệ với phi cơ người chơi trước khi dựng hàng loạt biến thể.

<a id="23"></a>
## 23. Danh sách kiểm thử nghiệm thu đề xuất

### Tiến độ và giao diện

- [ ] Ba nhánh độc lập, mỗi nhánh có 70 chương, mọi chương đủ 7 vị trí. Các ải 1–6 là nhiệm vụ và ải 7 là tàu mẹ ở cả ba nhánh.
- [ ] Mọi ải đã phát hành có đủ Dễ, Trung bình, Khó. Không thể vào ải chưa phát hành bằng cách tạo phòng hoặc ghép nhanh.
- [ ] Thắng thẳng Khó được 3 sao. Từ 1 lên 3 cộng 2 sao. Chơi Dễ sau khi đạt 2 hoặc 3 sao không làm giảm tiến độ.
- [ ] Vượt Boss mở đúng chương sau. Kết thúc chương 70 không sinh chương 71. Chương tối đa 21 sao, mỗi loại 1.470 sao, toàn chiến dịch 4.410 sao.
- [ ] Sảnh và bản đồ khôi phục đúng tiến độ sau khi đăng nhập lại, đổi thiết bị hoặc đổi tài khoản.
- [ ] Rương 7, 14, 21 sao chỉ nhận được một lần. Kiểm tra trường hợp mở nhiều mốc trong cùng một lượt.

### Gameplay và mỹ thuật

- [ ] Mọi nhiệm vụ có thể thắng và thua đúng điều kiện. Đảm bảo người chơi solo có cách xử lý các cơ chế bắt buộc.
- [ ] Đòn Boss có cảnh báo nhìn và nghe được. Phá bộ phận làm ngừng đúng kỹ năng. Không tạo giai đoạn bất tử hoặc mất mục tiêu.
- [ ] Camera, mô hình, collider và điểm yếu khớp khi bay quanh, trên và dưới tàu mẹ. Thử đủ năm hình thái Goliath.
- [ ] Chế độ đua giữ đúng điều khiển Drift và tăng tốc, không gây hại đồng đội, kết quả theo mục tiêu chung.
- [ ] Thử các vai trò, cấp nâng, bậc tiến hóa, tổ đội khác nhau và kiểm tra lại PvP, đua cũ, Gacha, Xưởng.

### Chơi đội, server và hiệu năng

- [ ] Chơi được với 1, 2, 3 người. Từ chối người thứ tư ngay cả khi hai người cùng vào chỗ cuối.
- [ ] Đổi ải hoặc độ khó đặt lại sẵn sàng. Hỗ trợ người đã vượt giúp người mới mà không cấp tiến độ vượt trước.
- [ ] Các máy thấy đúng đợt quân, mốc chuyển giai đoạn, bộ phận Boss, thời gian, cứu hộ và kết quả. Kiểm tra mất mạng, nối lại và chủ phòng rời.
- [ ] Gửi lại kết quả, nhận rương và càn quét sau mất mạng không nhân đôi phần thưởng hoặc trừ thể lực hai lần.
- [ ] Kiểm tra lượt không hợp lệ, tài khoản ngoài đội, phi cơ chưa sở hữu, khác phiên bản ải và thiếu thể lực.
- [ ] Thử càn quét 1, 5, 10, tối đa. Đối chiếu biên nhận với kho thật và số vật liệu trong Xưởng.
- [ ] Kiểm tra Windows và WebGL trong trận đông quân, chuyển vùng nhiều lần và tải lại sau lỗi mạng.

<a id="24"></a>
## 24. Những quyết định còn cần duyệt

| Nhóm | Nội dung cần chốt trước khi triển khai tương ứng |
|---|---|
| Phạm vi | Có phát hành thử 5 chương mỗi loại trước hay mở theo lịch khác? |
| Mở khóa | Tinh anh có yêu cầu cả chương Tinh anh trước và chương Thường tương ứng? Khi nào mở Đua xe? |
| Boss và mỹ thuật | Duyệt 14 dòng, 5 hình thái mỗi dòng, kích thước, biến thể ba nhánh, 14 vùng và tám bộ concept. |
| Nhiệm vụ | Điều kiện thắng đua theo đội, bộ nhiệm vụ từng chương, giới hạn thời gian, quy tắc Mini Boss và độ khó. |
| Phòng | Cho phép người chưa mở ải tham gia giúp ở mức nào? Khi nào hủy ghép, thay chủ phòng hoặc dừng trận? Có bot hỗ trợ không? |
| Hồi sinh | Số lượt, thời gian, bán kính cứu, quy tắc team bị hạ và ngoại lệ cho Hỗ trợ. |
| Cân bằng | Công thức CP từng vai trò, đường tăng trưởng PvE, hệ số độ khó và số người, tỷ lệ thưởng lặp lại. |
| Kinh tế | Số lượng vật liệu, mảnh, vé Gacha, giới hạn hòm Boss, nguồn cấp IV–V và cách tính tiếp tế ngày. |
| Thể lực | Có áp dụng ngay không? Trừ khi nào, hoàn khi nào, luyện tập có sao không, càn quét có hạn mức nào? |
| Server | Mức xác minh kết quả, thẩm quyền mô phỏng trận, đồng bộ khi nối lại và cách cấp thưởng nhất quán. |
| Hiệu năng | Thiết bị mục tiêu, ngân sách LOD, bộ nhớ, thời gian tải, tốc độ khung hình và lưu lượng mạng. |

**Trạng thái hiện tại:** tài liệu yêu cầu và đề xuất thiết kế. Chưa tạo ảnh concept, dựng Boss, thay đổi mã nguồn, ghi DB, build hay triển khai Viễn chinh.
