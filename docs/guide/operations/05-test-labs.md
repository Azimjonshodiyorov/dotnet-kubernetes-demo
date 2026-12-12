# Testcontainers va WireMock

Integration test PostgreSQL container yaratadi va SQL SELECT 1 bajaradi. WireMock 503 external endpointni simulyatsiya qiladi. Bu hali to'liq repository transaction yoki resilience policy test emas. Docker daemon talab etiladi.

dotnet test tests/Demo.IntegrationTests -c Release

Grafana API RED dashboard: request rate, errors, p95 latency, scrape health. Prometheus rule files ikki alert beradi. Metric names va job labelni real scrape natijasidan tekshiring. Alertmanager notification routing hali sozlanmagan.
