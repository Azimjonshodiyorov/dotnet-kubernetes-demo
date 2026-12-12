# C# code style

- Har faylda bitta asosiy public type.
- 4 space, Allman braces, file-scoped namespace.
- Constructor injection; private readonly field.
- CancellationToken uchun to'liq nom.
- SQL raw string literal; parametrlar orqali qiymatlar.
- Program.cs composition root; DI va health check alohida fayllarda.
- Izohlar kod nima qilayotganini takrorlamaydi, nima sababdan shunday qaror qilinganini aytadi.

```bash
dotnet restore Demo.sln
dotnet format Demo.sln
dotnet build Demo.sln -c Release
dotnet test tests/Demo.UnitTests
```

Formatting o'zgarishi runtime tekshiruvi o'rnini bosmaydi.
