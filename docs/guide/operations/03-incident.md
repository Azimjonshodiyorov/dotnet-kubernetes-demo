# Runbook, incident, SLO va disaster recovery

[← Mundarija](../README.md)

## Nega kerak?
Nosozlikda tartibli tiklanish.

## Vizual ishlash prinsipi
```mermaid
flowchart TD
 Alert --> Triage --> Mitigate --> Verify --> Review
```

## Qanday ishlaydi?
Severity, owner, communication, timeline; SLI measurable, SLO target, error budget; RTO recovery time, RPO data loss. Backup restore drill.

## Yangi loyihada qanday qo'llanadi?
API errors: trace/log/metrics, deployment diff, dependency health. DB locks: blocker owner and impact, do not blindly kill. Rollback schema compatibility. Postmortem action owner.

## Qanday tekshiriladi?
Tabletop drill, staging rollback, restore test, alert owner confirmation.

## Repositorydagi amaliy manba
[Manbani ochish](../../../docs/runbooks/api-errors.md). Bu fayl namuna yoki amaldagi kod bo'lishi mumkin; [holat jadvali](../STATUS.md) orqali farqlang.
