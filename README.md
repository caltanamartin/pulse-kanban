# Pulse

An open source kanban board for small teams, connected to a GitHub repository, with activity metrics and an AI agent.
Under development: you can sign in with GitHub, and boards come next. The `/status` page shows the state of the backend, the database and the real-time connection.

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

3. Create your own GitHub App for sign-in (once), in GitHub under **Settings → Developer settings → GitHub Apps → New GitHub App**:

   - Homepage URL: `http://localhost:4200`
   - Redirect URI (also labelled "Callback URL"): `http://localhost:4200/api/auth/callback`
   - "Request user authorization (OAuth) during installation": off
   - Webhook → Active: off
   - Account permissions → Email addresses: **Read-only**. No repository permissions.
   - Where can this app be installed: only on this account

   Then generate a client secret and store both values:

   ```bash
   dotnet user-secrets set "GitHub:ClientId" "<client id>" --project src/Pulse.Api
   dotnet user-secrets set "GitHub:ClientSecret" "<client secret>" --project src/Pulse.Api
   ```

   The API refuses to start while these two are missing.

4. Run the API on <http://localhost:5080>. It applies the database migrations on startup:

   ```bash
   dotnet run --project src/Pulse.Api
   ```

5. In another terminal, run the web app and open <http://localhost:4200>:

   ```bash
   cd web
   npm ci
   npx ng serve
   ```

If port 5432 is already taken, set the `PULSE_DB_PORT` environment variable before `docker compose up -d` and use the same port in the connection string.

Sign-in works through the web app's address: the API builds its redirects from `App:PublicBaseUrl`, which the local launch profile sets to `http://localhost:4200`.

The API refuses to start without `GitHub:ClientId` and `GitHub:ClientSecret`. Outside Development it also needs `App:PublicBaseUrl` (for the demo, `https://pulse-kanban.vercel.app`). On a host, set them as the environment variables `GitHub__ClientId`, `GitHub__ClientSecret` and `App__PublicBaseUrl`.

## Tests

Backend tests need Docker running.

```bash
dotnet test
cd web && npx ng test --watch=false
```

## License

[MIT](LICENSE)
