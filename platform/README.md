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


## Adaptive Project Builder v2 — first implementation

24 capability definitions, six project presets (erp, messenger, ai, saas, ecommerce, iot), three architecture profiles (starter, enterprise, hyperscale). Dependency closure is automatic; exclusions of required dependencies fail. Existing local Keycloak and MinIO overlays are selected from verified repository paths. All other baseline services remain in the generated solution. Planned chat/media/AI/billing/IoT implementations are NOT installed or runnable by selecting a plan.

~~~powershell
python platform/cli.py blueprint --name Atlas --kind erp --profile enterprise --include storage --out atlas-v2.json
python platform/cli.py build --plan atlas-v2.json --out ../Atlas
python -m unittest discover -s platform/tests -v
~~~

The generated directory contains enterprise-blueprint.json and BLUEPRINT.md with exact Compose flags. Set local secrets before running. Existing schema-1 plan/new and module commands remain available. Use --no-preset with --include to choose capabilities explicitly; use --exclude to remove optional requests (dependency conflicts are rejected). A planned capability blocks generation by default; --allow-planned explicitly produces only a baseline scaffold and retains the gaps. No cloud resources or new packages are automatically provisioned. Template install uses the local dotnet template registry. Build/restore/Compose tests and release gates remain mandatory.
