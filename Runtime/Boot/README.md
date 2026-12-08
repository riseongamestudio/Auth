# Boot cho dev tích hợp

Dev dùng bước Auth đã đăng ký trong boot plan; consumer khai Requires(AuthSdk.Boot) để phụ thuộc đúng singleton. Boot tự kết nối; SignedIn là Succeeded, LocalOnly là Degraded với postcondition đúng, lỗi setup/linkage là Failed. Dev sửa cấu hình bước ở trang Bootstrapper qua Open boot plan; Auth không lưu asset lịch riêng; dev chọn profile Bootstrapper khi cấu hình lịch.

Game không gọi getter để init, không thêm đăng xuất giả hoặc retry timer. Game chỉ gọi ConnectAsync từ thao tác thử lại của mình. Caller hủy waiter không hủy native operation.

[README chính](../../README.md).
