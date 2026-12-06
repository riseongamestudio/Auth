# Analyzer cho dev bảo trì

Dev sửa AuthAnalyzer.cs và chạy `./tools/build-analyzer.ps1` từ gốc repo với SDK .NET 9.0.321. Dev chạy lại với `-Check` để so sánh DLL đã commit và chạy `dotnet run --project Generator~/Tests/AnalyzerChecks.csproj -c Release` để kiểm ROAU001 (session) và ROAU002 (managed player). Script cập nhật Analyzer/RiseOnAuthGenerator.dll; dev giữ label RoslynAnalyzer và tắt mọi platform import trong .meta. Người dùng package không cần cài analyzer riêng.

Dev kiểm ROAU001/ROAU002 theo symbol/assembly thật, reference Auth, alias, method group, pragma và API nghiệp vụ không bị cấm. Auth tái dùng generator metadata của Bootstrapper/Debug; Auth không có catalog key do dev đặt tên hoặc CodeRename player ID.

[README chính](../README.md).
