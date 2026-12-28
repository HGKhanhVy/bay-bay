# Bay Bay trên kiot-fe

Client chạy ở https://hgkhanhvy.github.io/bay-bay/ và API ở https://baybay-34-57-251-132.sslip.io/api/health. Đây là tên DNS theo IP. Nếu đổi IP, cập nhật DNS, chứng chỉ, cấu hình Nginx, AuthClient và máy đích của workflow. Windows giữ mặc định server cục bộ.

## Khi push main

- GitHub Actions kiểm thử rồi biên dịch API Linux amd64. Khóa BAYBAY_DEPLOY_KEY chỉ được dùng bởi job server. Máy chủ ghim lệnh deploy cho khóa này và chỉ cho phép khởi động lại baybay.service. Server kiểm tra checksum và HEAD của main, chuyển bản chạy, xác minh MongoDB cùng revision và tự quay về bản trước nếu thất bại.
- Nếu repo có đủ UNITY_EMAIL, UNITY_PASSWORD và UNITY_LICENSE, GitHub dùng Unity Builder. Trên máy đã cài hook, dùng `git config --local baybay.cloudBuild true` khi cấu hình đủ cả ba secret.
- Khi chưa có đủ secret Unity, máy Windows có Unity Hub và WebGL Support tự build trước khi push main. Trên bản clone mới, kiểm tra không có hook khác và chạy `Copy-Item -LiteralPath tools/webgl-pre-push -Destination .git/hooks/pre-push` ở thư mục gốc. Dùng Git for Windows, đóng Unity trước khi push và commit hết thay đổi trong Assets, Packages, ProjectSettings. Hook dùng editor theo ProjectVersion.txt, chỉ build khi ba thư mục này thay đổi, rồi gửi tệp WebGL sang nhánh webgl-staging. Nhật ký nằm ở Logs/WebGL-push.log.
- Nếu đẩy mã Unity từ máy chưa có hook hoặc sửa trực tiếp trên GitHub khi thiếu secret Unity, job build sẽ từ chối bản cũ. Đồng bộ main trên máy build, chạy hook với dòng đầu vào như sau trong Git Bash rồi chạy lại workflow trên GitHub.

```bash
printf 'refs/heads/main %s refs/heads/main %s\n' "$(git rev-parse main)" "$(git rev-parse origin/main)" | bash tools/webgl-pre-push origin "$(git remote get-url origin)"
```

- Job publish cập nhật gh-pages, giữ lại tệp riêng của trang và chờ Pages báo thành công. So sánh release.txt với revision của API và SHA trên main. Khi triển khai lỗi, xem job bị lỗi trước khi chạy lại workflow trên main.

## Vận hành máy chủ

- Cấu hình máy chủ và bí mật MongoDB, JWT chỉ nằm trong /etc/baybay/server.env của root. Biến BAYBAY_BIND là 127.0.0.1, BAYBAY_PORT là 18080, BAYBAY_ORIGIN là https://hgkhanhvy.github.io. Cho phép đúng IP nguồn của kiot-fe trong Atlas. Không commit tệp .env.
- Dịch vụ systemd dùng /etc/systemd/system/baybay.service. Mã triển khai nằm ở /usr/local/bin/baybay-deploy. Bản đang chạy được trỏ từ /opt/baybay/releases/live. Đọc trạng thái bằng `systemctl status baybay.service`. Không công khai nhật ký chứa thông tin kết nối.
- Nginx dùng site zz-baybay, Certbot dùng webroot /var/www/baybay-acme và hook gia hạn baybay-reload. Các thay đổi hạ tầng trong thư mục này được áp dụng riêng trên máy chủ. Workflow chỉ cập nhật chương trình Go. Luôn kiểm tra `sudo nginx -t` trước khi reload Nginx.
