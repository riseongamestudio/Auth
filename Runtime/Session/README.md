# Session cho game và dev adapter

Game dispose ObserveState subscription theo vòng đời đối tượng. Observer nhận snapshot hiện tại và mỗi version mới trên Unity main thread; không nhận lịch sử.

Dev adapter await ValidateSessionAsync với generation đã chụp ngay trước operation. Auth đọc native state không mở sign-in UI; đổi/mất account làm player cũ hết hiệu lực. Dev kiểm lại generation sau await nếu native operation của adapter có thể kéo dài. Guard không chứng minh iCloud/Drive có thể dùng hoặc phát hiện mọi bypass cùng account.

[README chính](../../README.md).
