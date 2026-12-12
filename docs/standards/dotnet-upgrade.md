# .NET 10 LTS migration gate
As of 2026-12-12 .NET 8 support ended 2026-11-10. .NET 10 LTS is supported into November 2028.
Do not blindly replace target framework without validating packages.
1. Install supported .NET 10 SDK; update global.json and Directory.Build.props plus explicit csproj targets.
2. Update SDK/runtime Docker base images and GitHub Actions SDK.
3. Review ASP.NET breaking changes, Npgsql, Redis, RabbitMQ, OpenTelemetry, FluentValidation and xUnit compatibility.
4. Update package pins based on official compatibility and security advisories.
5. Restore, format, build, unit/integration tests, Compose smoke and K8s staging rollout.
6. Record evidence and rollback plan. Keep old image only for controlled rollback, not long-term unsupported runtime.
Current code remains .NET 8 until this migration is implemented and verified.
Source: https://dotnet.microsoft.com/en-us/platform/support/policy/dotnet-core