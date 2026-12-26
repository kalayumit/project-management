# M0 engineering foundation

## Run locally

Install Docker with Compose v2, Bash, curl and grep. Free port 8080. From the repository root run the following on first use.

```sh
cp .env.example .env
bash scripts/smoke.sh
```

Open http://127.0.0.1:8080 and verify that the connection check succeeds. The script builds both applications, runs EF migrations and checks the HTML, liveness and database readiness before and after restarting the application. It leaves the local stack running. Use `docker compose logs app` for diagnostics and `docker compose down` to stop while retaining data. CI runs with a disposable volume.

## PM-02 · Architecture decision

Use one ASP.NET Core 10 deployment serving Angular 22 and a same-origin API. A modular monolith keeps work item and history writes in one PostgreSQL 17 transaction. Separate modules for access, product catalog, work items and reporting as they arrive. Use EF Core migrations. Workspace and domain models use EF Core with explicit SQL migrations. Test both fresh and upgraded databases.

For PM-04, use Keycloak via OpenID Connect with server-managed sessions. Confirm the internal issuer and client registration with IT before enabling login. Map issuer and subject to local membership. Enforce scoped permissions on the server. The implementation includes OIDC and SignalR inbox updates with periodic workspace polling. Real identity-provider acceptance remains open.

The default Compose file is for local development. Use the separate pilot Compose file in [the deployment guide](uat.md) for private staging. The sample password, database administrator account and single-instance startup migrations are development conveniences. Before staging, separate migration and runtime privileges, configure secrets, terminate HTTPS and confirm hosting and backups. Commit an npm lockfile and switch to npm ci once dependencies can be resolved.

## PM-01 · Pilot evidence to collect

| Question | Owner | Evidence pending |
| --- | --- | --- |
| Which teams share a contributor? | Product owner | Two teams and a named pilot lead for each |
| How does a bug reach acceptance? | QA lead | Redacted bug history, review steps and reopen rules |
| How does a project task change hands? | Team leads | Example task, ownership gaps and reporting minutes per week |
| What constitutes pilot success? | Product owner | Agreed thresholds and acceptance of the README demonstration |
