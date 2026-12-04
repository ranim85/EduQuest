# ADR 0010 — OpenTelemetry with the Aspire dashboard

**Status:** Accepted

## Decision
The Application layer emits vendor-neutral signals with `System.Diagnostics` only (`ActivitySource` and `Meter`
named `EduQuest`: challenges started/completed, answers, hints by source, purchases, live events). The API adds
OpenTelemetry (ASP.NET Core, HttpClient, runtime instrumentation, logs) and exports over OTLP when
`OTEL_EXPORTER_OTLP_ENDPOINT` is set. docker-compose ships the .NET Aspire dashboard as the receiver.
Health endpoints: `/health/live` (process) and `/health` (database).

## Consequences
+ No OpenTelemetry dependency in the inner layers; any backend (Grafana, Jaeger, Azure Monitor) by configuration.
+ Product metrics (e.g. hint usage, accuracy) come from the same pipeline as technical metrics.
