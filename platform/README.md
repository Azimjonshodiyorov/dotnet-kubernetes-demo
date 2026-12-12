# Enterprise Platform — boshqaruv markazi

Python 3.10+ bilan repository rootdan:

```powershell
python -m http.server 8090 --bind 127.0.0.1
```

Brauzer: http://127.0.0.1:8090/platform/

Portal texnologiyalar katalogi, filter, tanlov, capacity kalkulyatori va JSON reja eksportini beradi. Serverga deploy, credential kiritish yoki shell buyruqlarni brauzerdan bajarish yo'q. Katalogdagi **sample** — yangi konfiguratsiya/mashq mavjud, runtime sinovi hali yo'q; **existing-sample** — oldingi repository namunasi bor; **planned** — kelajak integratsiyasi, hozir ishlamaydi.

```powershell
python platform/cli.py list --group database
python platform/cli.py capacity --users 100000000 --dau 20 --requests 30 --peak 8 --pod-rps 250 --utilization 65
python platform/cli.py plan --name Atlas --features CloudNativePG,k6,OpenFGA --out atlas-plan.json
python platform/cli.py new --plan atlas-plan.json --out ../Atlas
python -m unittest discover -s platform/tests -v
```

new mavjud school-cloud .NET template'ni lokal install qilib, yangi solution yaratadi va tanlangan komponentlar rejasini saqlaydi. Tanlov hali paketlar va klasterlarni avtomatik o'rnatmaydi. Generated solution build/test talab qiladi. Cloud resurslari avtomatik yaratilmaydi. Portalni internetga chiqarmang.

[Capacity va architecture](../docs/enterprise/scale-100m.md) · [Laboratoriyalar](../labs/README.md) · [Adoption matrix](../docs/enterprise/technology-adoption.md)

## Golden reference module scaffold

`python platform/cli.py module --entity Course --plural Courses` prints a dry-run with four files copied from the actual School reference pattern. Add `--apply` to write new files; existing files are never overwritten. Use `--project ../Atlas` for a generated starter. The scaffold intentionally only creates domain, command, validator and unit tests; customize fields and implement repository/SQL/API according to verified business requirements. This is not a full CRUD generator.
