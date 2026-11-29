# Pulse

An open source kanban board for small teams, connected to a GitHub repository, with activity metrics and an AI agent.
Under development: the current version is the deployed skeleton, with a status page for the backend, the database and the real-time connection.

**Live demo:** <https://pulse-kanban.vercel.app>
The backend runs on a free plan and sleeps when idle, so the first visit can take about a minute.

## Stack

| Layer | Technology |
|---|---|
| Backend | .NET 10, ASP.NET Core Minimal APIs, SignalR |
| Data | PostgreSQL, Entity Framework Core (Npgsql) |
| Frontend | Angular, Angular Material, `@microsoft/signalr` |
| Tests | xUnit, Testcontainers, NetArchTest, Vitest |
| Infrastructure | Docker, GitHub Actions, Render, Vercel, Neon |

## Run locally

Requirements: .NET SDK 10.0.400 or newer 10.0.x, Node.js 24.15 or newer 24.x, and Docker.

1. Start PostgreSQL:

   ```bash
   docker compose up -d
   ```

2. Configure the connection string (once):

   ```bash
   dotnet user-secrets set "ConnectionStrings:Pulse" "Host=localhost;Port=5432;Database=pulse;Username=pulse;Password=pulse" --project src/Pulse.Api
   ```

3. Run the API on <http://localhost:5080>:

   ```bash
   dotnet run --project src/Pulse.Api
   ```

4. In another terminal, run the web app on <http://localhost:4200>:

   ```bash
   cd web
   npm ci
   npx ng serve
   ```

If port 5432 is already taken, set the `PULSE_DB_PORT` environment variable before `docker compose up -d` and use the same port in the connection string.

## Tests

Backend tests need Docker running.

```bash
dotnet test
cd web && npx ng test --watch=false
```

## License

[MIT](LICENSE)
