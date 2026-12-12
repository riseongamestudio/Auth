# Analyzer maintenance

Maintainers edit AuthAnalyzer.cs and run `./tools/build-analyzer.ps1` from the repository root with .NET SDK 9.0.321. Run again with `-Check` to compare the committed DLL, and run `dotnet run --project Generator~/Tests/AnalyzerChecks.csproj -c Release` for ROAU001 (sessions) and ROAU002 (managed players). The script updates Analyzer/RiseOnAuthGenerator.dll; preserve its RoslynAnalyzer label and disable platform imports in its .meta. Package users need no separate analyzer installation.

Tests resolve real symbols/assemblies and cover Auth references, aliases, method groups, pragmas, and unrelated service APIs. Auth reuses Bootstrapper/Debug generator metadata; it has no developer-named key catalog or CodeRename support for player IDs.

See the [main README](../README.md).
