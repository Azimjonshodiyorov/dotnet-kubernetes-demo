# Docker va Compose

[← Mundarija](../README.md)

## Nega kerak?
Build va runtime muhitini standartlashtiradi.

## Vizual ishlash prinsipi
```mermaid
flowchart TD
 Source --> SDKBuild --> RuntimeImage --> Container
```

## Qanday ishlaydi?
Multi-stage build, nonroot, .dockerignore, immutable tag, env secrets. Compose local dependencies, healthcheck va volume. depends_on har doim readiness emas.

## Yangi loyihada qanday qo'llanadi?
docker compose config -q; up --build -d; ps; logs; down volumes saqlaydi. Image digest, SBOM, vulnerability scan productionda.

## Qanday tekshiriladi?
Fresh build, restart, volume persistence, health failure.

## Repositorydagi amaliy manba
[Manbani ochish](../../../docker-compose.yml). Bu fayl namuna yoki amaldagi kod bo'lishi mumkin; [holat jadvali](../STATUS.md) orqali farqlang.
