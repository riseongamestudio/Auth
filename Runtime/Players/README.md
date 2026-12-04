# Người chơi cho game và dev adapter

Game dùng ID opaque đúng nền tảng/game, DisplayName nullable và LoadPhotoAsync. Kết quả ảnh thành công null nghĩa là không có ảnh. Game sở hữu texture mình tạo từ PNG managed và huỷ nó khi không dùng nữa.

Dev adapter chỉ tạo AuthPlayer.FromPlatformId từ player thật của native SDK trong generation hiện tại; không dựng ID từ tên/rank. Với GameKit player khác self, adapter cung cấp loader managed, giữ native handle đến hết await rồi release trong finally. Game không dispose singleton vendor hoặc lưu danh tính/ảnh dài hạn qua session.

[README chính](../../README.md).

Dev Android nhận nguồn ảnh từ native PlayersClient theo ID được yêu cầu; Auth không đọc ảnh của cached self PGS và từ chối player trả về có ID khác.
