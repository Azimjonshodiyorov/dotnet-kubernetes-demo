# Architecture review
C4 context/container/component diagrams, ERD and ADR before major decisions.
1. Requirements: data sensitivity, actors, business invariants, throughput, SLA/SLO, RPO/RTO.
2. Choose modular monolith by default; services only if deployment/scale/team independence warrants it.
3. Domain owns invariants; Application owns use cases and ports; adapters depend inward; WebAPI/Worker composition roots.
4. Database constraints defend integrity; explicit transaction boundary; migrations reviewed for locking.
5. Optional components must have a use case, owner, failure mode, monitoring and removal plan.
6. Twelve-factor principles: external configuration, stateless process, backing services, disposable instances and logs as event streams.
7. Record alternatives, consequences, test evidence and rollout/rollback in ADR.
Source: https://c4model.com/