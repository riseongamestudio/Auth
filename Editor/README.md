# Thiết lập cho dev

Dev mở RiseOn/Auth/Settings. Issues đứng đầu trang và có nút tới tool sửa. Google setup sở hữu AppId/WebClientId; Dev iOS cài Apple GameKit/Core trên Mac trước khi cấu hình; Apple Build Settings sở hữu entitlement Game Center. Project Windows không cần Apple SDK cho hai profile mô phỏng. Thiếu/sai SDK iOS là issue chặn build kèm nút mở hướng dẫn cài. Auth không giữ bản sao các giá trị đó và không quản lý iCloud.

Dev bấm Apply suppression để thay metadata SUPPRESS_GAME_PROFILE_CREATION trong manifest Google. Import/open/build chỉ đọc; manifest lỗi hoặc thiếu phải sửa từ tool vendor. Suppression chỉ hoãn tạo profile; người chơi vẫn có thể thấy auto sign-in/welcome và lịch sử nền tảng.

Dev thử success/cancel/InternalError/no callback/native busy/configuration ở Editor simulation; callback pending, account switch/lost và duplicate event có nút trên overlay. Fixture chỉ nằm trong Library, không vào build. Dev không dùng simulation làm bằng chứng tài khoản/console/native usable.

[README chính](../README.md).
