# Lịch sử thay đổi

Dev dùng package đọc tài liệu này theo [Keep a Changelog](https://keepachangelog.com/vi/1.1.0/) và Semantic Versioning.

## [Unreleased]

## [3.0.1] - 2026-12-09

- Dev dùng theme control chung của Utils cho toàn bộ control con trong view giả lập, kể cả thanh cuộn khi nội dung tràn.

## [3.0.0] - 2026-12-08


### Thay đổi

- Dev cấu hình lịch boot theo profile của Bootstrapper 4.0.0; pack khai mặc định qua `CreateDefaults()` và giữ cấu hình nghiệp vụ riêng.
- Consumer nhận lỗi rõ khi chờ trước kích hoạt hoặc khi profile tắt step; dependency RiseOn khớp các version đã kiểm trong sandbox local.

## [2.0.1] - 2026-12-07

### Thay đổi

- Dev xem tên settings asset có dấu lược khi trang hẹp, giữ tooltip đầy đủ và thao tác click ping/double-click mở asset.

- Dev tích hợp cài `com.riseon.utils` tối thiểu 5.1.3 theo bản registry đã served.

- Dev tích hợp cài `com.riseon.bootstrapper` 3.0.1 theo bảng dependency trong README.

## [2.0.0] - 2026-12-06

Người nâng từ 1.0.0 đổi tên public result theo hướng dẫn bên dưới (major 2.0.0).

### Thay đổi

- Người bảo trì dùng AuthActions làm nguồn tên thao tác cho nút, dialog, Undo và chỉ dẫn; người kiểm chạy contract checks để bắt tên rời rạc trên source và tài liệu toàn pack.

- Người kiểm chạy contract checks trên tài liệu hiện hành, gồm `[Unreleased]` của mọi CHANGELOG; các mục đã phát hành giữ nguyên tên thao tác lịch sử. Người kiểm dùng mutation và kiểm ranh giới mục với LF/CRLF để xác nhận phạm vi này.

- Dev bấm Bring controls forward để giữ dock ở order 32767 qua đổi tab, mở thêm controls và đóng tab đang chọn; trạng thái nâng chỉ hết khi dock đóng.

- Dev build IL2CPP/iOS giữ đăng ký adapter GameKit khi scene chỉ gọi AuthSdk; game khởi động qua Boot với adapter native.
- Game đổi `Result<T>` thành `AuthResult<T>`.
- Game dùng `Succeeded`, `Value`, `Error` cho kết quả và `VendorDomain`/`VendorCode` cho metadata lỗi native; game có thể using cả ba namespace social mà không cần alias.
- Dev chọn tab trong dock mô phỏng chung, cuộn vùng điều khiển khi hẹp và bấm Bring controls forward để nâng dock; dev vẫn cấu hình Overlay order của pack.
- Dev chạy startup qua BootStep; API trước startup trả lỗi rõ. Game trên desktop/WebGL nhận Unsupported, Boot báo NotApplicable và không gọi SDK native.
- Dev cài Bootstrapper 3.0.0, Debug 3.0.0 và Utils 5.1.1.
- Dev dùng ROAU001 cho session và ROAU002 cho managed player; dev tách pragma/severity cho từng ID. Game chỉ dùng ConnectAsync để retry sau AuthSdk.Boot.
- Dev chuyển `Assets/Resources/RiseOnAuthSettings.asset` sang `Assets/RiseOn/Auth/Resources/RiseOnAuthSettings.asset` bằng Project window và giữ `.meta`; tool không tự chuyển asset.

## [1.0.0] - 2026-12-05

### Phát hành

- Dev cài dependency RiseOn exact từ registry: Bootstrapper 1.0.0, Debug 1.0.0 và Utils 4.1.0; Play Games 2.3.0 dùng mirror đã kiểm nguồn chính chủ.
- Người bảo trì kiểm analyzer với SDK .NET 9.0.321 cố định và CI so sánh DLL từ source.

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

- Dev iOS cài thêm GameKit 4.1.0 và Core 3.3.0 trên Mac theo README; Auth tách assembly GameKit tùy sự hiện diện của SDK và chặn build iOS nếu thiếu/sai version. Dev Windows tiếp tục project cũ bỏ hai entry Apple trực tiếp khỏi manifest project Windows. API public của Auth giữ nguyên trong bản phát hành đầu tiên 1.0.0.
