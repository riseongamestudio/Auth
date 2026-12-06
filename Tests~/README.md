# Kiểm adapter cho người bảo trì

Người bảo trì chạy các kiểm dưới đây ngoài Unity. AndroidAdapter compile trực tiếp AndroidAuth và AuthSession của package với JNI/Unity/vendor được mô hình hóa; cache vendor luôn giữ A trong khi native có thể mất auth hoặc đổi B. AndroidBridge compile trực tiếp AuthBridge.java với Task/PlayGames được mô hình hóa. Các kiểm này không chứng nhận tài khoản/native trên thiết bị.

```powershell
dotnet run --project Tests~/AndroidAdapter/AndroidAdapterChecks.csproj -c Release
python -I Tests~/AndroidBridge/run.py '<Unity AndroidPlayer/OpenJDK>' '<thư mục output riêng>'
```

Người bảo trì kiểm thêm bằng Unity batchmode EditMode/PlayMode trong project Windows không cài Apple SDK; PlayMode thử cả hai profile Android/iOS. Người bảo trì chạy AuthEvidence.Compile trong project có hai SDK Apple đã pin để compile cả Player Android/iOS và kiểm có assembly GameKit. Dev trên Mac kiểm thêm validation Apple và native iOS bằng artifact có provenance; không dùng mock/Player compile thay runtime.


Người kiểm chạy contract checks bằng .NET SDK 9.0.321 từ repo Auth: `dotnet run --project Tests~/ActionContracts/ActionContractChecks.csproj -c Release -- <Auth> <Friends> <Leaderboard>`. Roslyn kiểm nguồn tên thao tác trên toàn source C# và tài liệu; mutation checks đưa lỗi vào file mới để kiểm bộ chặn. Người bảo trì sửa tên trong AuthActions và cập nhật tài liệu cùng lượt.
