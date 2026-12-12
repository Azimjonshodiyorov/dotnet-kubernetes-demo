# .NET 10 yangilash tartibi

[global.json](../../global.json) SDK 10.0.100 va latestFeature tanlovini, [Directory.Build.props](../../Directory.Build.props) net10.0 ni belgilaydi. [NuGet versiyalari](../../Directory.Packages.props) markazda boshqariladi. Docker va CI ham .NET 10 ishlatadi.

1. Keyingi versiyaga o‘tishda SDK, TargetFramework, Dockerfile va workflowlarni birga moslang.
2. Npgsql, EF Core, Redis, RabbitMQ, OpenTelemetry, JWT, OpenAPI va test paketlarini tekshiring.
3. `dotnet restore Demo.sln`, `dotnet list Demo.sln package --vulnerable --include-transitive` hamda [build va testlar](../guide/operations/05-test-labs.md)ni bajaring.
4. Staging’da migratsiya, health, login va rollbackni tekshiring. [Qo‘llab-quvvatlash siyosati](https://dotnet.microsoft.com/en-us/platform/support/policy/dotnet-core).
