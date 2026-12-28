# Bay Bay Server (Go + MongoDB)

API server viết bằng Go (`1.25`) cho hệ thống tài khoản, phiên đăng nhập và hồ sơ/Gacha của **Bay Bay**.

## Cấu hình `.env`

Sao chép `.env.example` thành `.env` (file `.env` đã nằm trong `.gitignore`):

```env
BAYBAY_PORT=8080
BAYBAY_DATA_DIR=data
MONGODB_URI=mongodb+srv://<username>:<password>@<cluster>.mongodb.net
MONGODB_DB=baybay
```

- Khi có `MONGODB_URI`, server kết nối thẳng **MongoDB** (database `baybay`, collection `users` với unique index trên `id`, `emailLower`, `displayNameLower`).
- Khi để trống `MONGODB_URI`, server tự fallback về file JSON cục bộ `data/users.json` (dùng cho test offline).

## Chạy & kiểm thử

```powershell
cd server
go test -v ./...
go build -o baybay-server.exe ./cmd/server
.\baybay-server.exe
```

## Endpoints

| Method | Path | Mô tả |
|---|---|---|
| `GET` | `/api/health` | Kiểm tra server & backend DB (`mongodb` / `json`) |
| `POST` | `/api/auth/register` | Đăng ký tài khoản + tạo `profile` mặc định |
| `POST` | `/api/auth/login` | Đăng nhập bằng email hoặc tên phi công |
| `GET` | `/api/auth/me` | Kiểm tra token & trả `user` + `profile` |
| `POST` | `/api/auth/logout` | Đăng xuất |
| `GET` | `/api/bootstrap` | Hồ sơ, kho, phi cơ, banner, bảo hiểm và 12 nhóm quay gần nhất |
| `GET` | `/api/aircraft-roles` | Trả danh mục `aircraftRoles` theo thứ tự hiển thị |
| `GET` | `/api/aircrafts` | Danh mục phi cơ và vai trò. Có thể lọc bằng `?roleId=3` hoặc kết hợp với `rank` |
| `POST` | `/api/aircrafts/{id}/equip?room=1234` | Xác nhận sở hữu và cấp mã trang bị cho phòng |
| `POST` | `/api/aircrafts/{id}/verify` | Chủ phòng kiểm tra mã trang bị qua hai trường `room` và `proof` |
| `POST` | `/api/gacha/target` | Chọn mục tiêu hợp lệ của banner |
| `POST` | `/api/gacha/pull` | Quay một hoặc mười lượt |
| `GET` | `/api/gacha/history` | Lịch sử theo tài khoản và banner |

## Chạy trên Windows

- `Builds/BayBay-Playtest.exe` mở server JSON cục bộ trên cổng 18766, sau đó mở game. Tài khoản thử và tiến trình nằm trong `server/data/playtest`. Bản này bỏ qua tập tin .env.
- `Builds/BayBay-Launcher.exe` dùng API đã cấu hình qua biến môi trường `BAYBAY_API_URL`. Khi chưa đặt biến, launcher chạy `server/baybay-server.exe` với cấu hình ở `server/.env` trên cổng mặc định 8080. Đặt địa chỉ API từ xa bằng HTTPS, không thêm /api ở cuối.
- Trên hgkhanhvy.github.io, WebGL kết nối https://baybay-34-57-251-132.sslip.io. Trên host khác, WebGL dùng cùng origin. Tệp Resources/Data/api_endpoint.txt nếu có sẽ ghi đè cấu hình mặc định.
- Khi chạy nhiều máy, dùng chung dịch vụ API hoặc kho MongoDB cho xác nhận phi cơ. Phi cơ khởi đầu được phép vào phòng khách. Mã trang bị hết hạn sau hai giờ và bị thay thế mỗi lần trang bị. Giao thức phòng phiên bản 29.
- MongoDB cần replica set hoặc sharded cluster có hỗ trợ transaction. Bản JSON phù hợp với một tiến trình. Đừng công khai `.env`, `data/`, token hay các bản sao lưu.

## Giao dịch và cấu hình

Client gửi `bannerId`, `count`, `requestId` và `targetAircraftId`. Mỗi lần bấm mới có một mã riêng. Nếu gặp lỗi mạng, thử lại đúng banner và số lượt để nhận kết quả đã lưu. Máy chủ ghi phí, phần thưởng, bảo hiểm, sổ cái và lịch sử trong một giao dịch. Hồ sơ cũ dạng mảng tài khoản được đọc và lưu lại theo định dạng có kho đồ. Dữ liệu từng chỉ nằm trong bộ nhớ của phiên bản cũ không thể khôi phục sau khi tắt.

`internal/store/banners.json` là cấu hình mặc định. Khi chỉnh, đồng bộ bản sao `Assets/_Game/Resources/Data/banners.json` dành cho chế độ cục bộ rồi chạy `go test ./...`. Banner đã có trong DB giữ nguyên mốc kết thúc sau mỗi lần khởi động. Để mở mùa mới, quản trị viên cần đặt lại lịch thực tế trong DB. Ngày hết hạn được kiểm tra tại server. Tỷ lệ UP là xác suất có điều kiện sau khi đã trúng đúng bậc.

Bộ kiểm thử MongoDB tùy chọn chạy khi đặt `BAYBAY_TEMP_REPLICA=1` và có `mongod` trong PATH. Nó tự tạo replica tạm trên loopback, dùng thư mục tạm và không đọc cấu hình MongoDB của trò chơi.

### Kiểm tra độ trễ Gacha

Unity gọi `POST /api/gacha/pull?compact=1`. Lượt mới trả kết quả và thời gian ghi để Unity cập nhật lịch sử tại chỗ. Khi xác nhận lại, server trả cả lịch sử mới nhất để đồng bộ. Client cũ vẫn có thể gọi API không kèm tham số. Server dùng lại danh mục phi cơ tối đa 15 giây và kiểm tra banner đang hoạt động ngay trong giao dịch. Log `gacha count=` ghi thời gian xác thực, đọc, trừ phí, ghi thưởng, lấy trạng thái và tổng thời gian xử lý đến khi hoàn tất giao dịch. Log Unity `Gacha ×` đo từ lúc bấm đến phản hồi và thời gian cập nhật giao diện.

Để thử mất phản hồi, chạy server với `BAYBAY_PLAYTEST_ONLY=1`, `BAYBAY_BIND=127.0.0.1`, `BAYBAY_PORT=18764` và `BAYBAY_DATA_DIR` trỏ tới thư mục tạm. Chạy `go run ./internal/httpapi/testdata/delay_proxy.go` mỗi lần thử. Chạy bản Windows Development với `BAYBAY_API_URL=http://127.0.0.1:18765` và tham số `-batchmode -force-d3d11 -summonTest <thư_mục_ảnh> -factoryApiTest -delayTest`. Proxy thay phản hồi đầu tiên bằng lỗi 504 sau khi server đã ghi. Kết quả mong đợi là `DRAW complete ok=True` với đúng hai giao dịch đã lưu.

## Vai trò phi cơ

Danh mục phiên bản 3 dùng `aircrafts.roleId` tham chiếu đến `aircraft_roles._id` dạng số. API trả khóa của vai trò dưới tên `id` trong `aircraftRoles`. Các phản hồi bootstrap và danh sách phi cơ có đủ danh mục cho giao diện Unity. `airRole` vẫn quyết định cơ chế chiến đấu cũ. `role` là mô tả chuyên môn. Khi khởi động, máy chủ chỉ thêm bản ghi thiếu và bổ sung liên kết chưa có để giữ nguyên dữ liệu đang vận hành.

Từ thư mục server, chạy `go run ./cmd/roles` để kiểm tra liên kết mà không ghi. Cờ `-apply` dành cho đợt chuyển đổi 14 phi cơ và 6 vai trò đã duyệt, dùng transaction MongoDB, từ chối dữ liệu xung đột. Bản mặc định phía server và Unity nằm trong hai tập tin `aircrafts_catalog.json` và được đối chiếu trong kiểm thử Go.
