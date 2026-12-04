# Analyzer cho dev bảo trì

Dev sửa AuthAnalyzer.cs, chạy dotnet build RiseOn.Auth.Generator.csproj -c Release và dotnet run --project Tests/AnalyzerChecks.csproj -c Release. Dev chép DLL Release netstandard2.0 thành Analyzer/RiseOnAuthGenerator.dll, giữ label RoslynAnalyzer và tắt mọi platform import trong .meta. Người dùng package không cần cài analyzer riêng.

Dev kiểm ROAU001 theo symbol/assembly thật, reference Auth, alias, method group, pragma và API nghiệp vụ không bị cấm. Auth tái dùng generator metadata của Bootstrapper/Debug; Auth không có catalog key do dev đặt tên hoặc CodeRename player ID.

[README chính](../README.md).
