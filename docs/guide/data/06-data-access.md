# Npgsql, Dapper va EF Core

```mermaid
flowchart LR
 API --> Application
 Application --> Port[Read/write ports]
 Port --> Npgsql[Transactional SQL]
 Port --> Dapper[Read projection]
 Port -. optional .-> EF[EF Core context]
 Npgsql --> PostgreSQL
 Dapper --> PostgreSQL
 EF --> PostgreSQL
```

Npgsql: aniq transaction, parameterized SQL va outbox. Dapper: query projection va pagination. EF Core: change tracking va relational mapping; context DI orqali mavjud, hozir write use case Npgsql ishlatadi. Bir featureda uch ORMni majburiy ishlatmang. SQL migrations schema owner, EF EnsureCreated/Migrate bilan aralashtirmang.

GET /api/v1/schools?search=school&page=1&pageSize=25&descending=false — Dapper pagination. Deep offset qimmatlashadi; katta jadvallar uchun keyset pagination qo'shing. Legacy /api/schools saqlangan.
