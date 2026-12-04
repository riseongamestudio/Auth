# Lịch sử thay đổi

Dev dùng package đọc tài liệu này theo [Keep a Changelog](https://keepachangelog.com/vi/1.1.0/) và Semantic Versioning.

## [Unreleased]

### Thêm

- Game dùng AuthSdk.Boot/State/ObserveState/ConnectAsync để tự kết nối PGS v2/Game Center, giữ LocalOnly và nhận sticky snapshot trên main thread.
- Dev adapter dùng ValidateSessionAsync và generation để kiểm native identity trước operation; game dùng AuthPlayer và ảnh PNG managed.
- Dev cấu hình ở Project Settings > RiseOn > Auth, áp dụng suppression có chủ đích, kiểm target trước build và chạy fixture Editor có nhãn riêng.
- Dev dùng Debug Status/Connect và diagnostic semantic ROAU001 để tránh bypass auth/player API đã bọc.
- Người bảo trì dùng test session, lifecycle, manifest và analyzer để kiểm callback muộn, hủy waiter, đổi account, null photo và phạm vi analyzer.


### Sửa

- Game retry Android sau mất auth chỉ nhận danh tính native hiện thời; cache PGS của tài khoản cũ không thể khôi phục SignedIn. Android lấy ảnh theo ID native đã yêu cầu và giữ lỗi native.
- Dev Windows cài Auth không kéo Apple SDK và không chạy hook Apple-only khi Play; mô phỏng cả Android/iOS vẫn dùng chung session và UIDocument.
- Người bảo trì dùng field internal lowerCamelCase và static local helper với context tường minh.

### Thay đổi cách cài

- Dev iOS cài thêm GameKit 4.1.0 và Core 3.3.0 trên Mac theo README; Auth tách assembly GameKit tùy sự hiện diện của SDK và chặn build iOS nếu thiếu/sai version. Dev Windows tiếp tục project cũ bỏ hai entry Apple trực tiếp khỏi manifest project Windows. API public của Auth giữ nguyên; version package chưa đổi trước phát hành.
