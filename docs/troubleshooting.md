# Troubleshooting

Common issues and solutions for the Remote Agent Approval Bridge.

## API Issues

### API won't start

**Symptom:** `dotnet run` fails or the process exits immediately.

**Possible causes:**

1. **SQL Server not running**
   ```
   Microsoft.Data.SqlClient.SqlException: A network-related or instance-specific error occurred
   ```
   **Fix:** Start SQL Server:
   ```bash
   cd docker
   docker compose up -d sqlserver
   ```

2. **Invalid connection string**
   **Fix:** Verify `ConnectionStrings:DefaultConnection` in `appsettings.json` or environment variables.

3. **Port already in use**
   ```
   System.IO.IOException: Failed to bind to address https://localhost:5001
   ```
   **Fix:** Kill the process using the port or change the port:
   ```bash
   # Find what's using port 5001
   netstat -ano | findstr :5001

   # Or change the port via environment variable
   set ASPNETCORE_URLS=https://localhost:5002
   ```

4. **Missing JWT configuration**
   ```
   System.NullReferenceException: Object reference not set to an instance of an object.
   ```
   **Fix:** Ensure `Jwt:Secret`, `Jwt:Issuer`, and `Jwt:Audience` are configured.

### Health check returns Unhealthy

**Symptom:** `GET /health` returns `Unhealthy`.

**Fix:** This means the database connection check failed. Verify SQL Server is accessible with the configured connection string.

### Swagger UI not loading

**Symptom:** `/swagger` returns 404.

**Fix:** Swagger is only available in Development mode:
```bash
set ASPNETCORE_ENVIRONMENT=Development
dotnet run
```

---

## Authentication Issues

### 401 Unauthorized (JWT)

**Symptom:** API returns 401 for authenticated endpoints.

**Possible causes:**

1. **Token expired** — Login again to get a fresh token
2. **Wrong audience/issuer** — Ensure the JWT was issued by this API instance
3. **Missing `Authorization` header** — Include `Authorization: Bearer <token>`
4. **Secret mismatch** — Ensure `Jwt:Secret` hasn't changed since the token was issued

### 401 Unauthorized (API Key)

**Symptom:** Agent requests return 401.

**Possible causes:**

1. **Invalid API key** — Double-check the full key including `raab_` prefix
2. **Agent deactivated** — Check if the agent client is still active:
   ```bash
   curl -H "Authorization: Bearer <jwt>" https://localhost:5001/api/agentclients
   ```
3. **Key rotated** — After rotation, the old key is immediately invalid
4. **Missing header** — Ensure the header name is exactly `X-Api-Key`

### SignalR connection fails

**Symptom:** Mobile app can't connect to `/hubs/approval`.

**Possible causes:**

1. **JWT not in query string** — SignalR requires `?access_token=<token>` for WebSocket auth
2. **CORS blocking** — Add your app's origin to `Cors:AllowedOrigins`
3. **WebSocket not supported** — Ensure the server supports WebSocket transport

---

## MCP Server Issues

### "BRIDGE_API_KEY environment variable is required"

**Fix:** Set the environment variable before starting the MCP server:
```bash
# Windows
set BRIDGE_API_KEY=raab_your-key-here

# Linux/macOS
export BRIDGE_API_KEY=raab_your-key-here
```

Or configure it in your MCP client's config file (see [Copilot MCP Config](copilot-mcp-config.md)).

### MCP server can't connect to API

**Symptom:** Tool calls fail with connection errors.

**Possible causes:**

1. **API not running** — Start the Bridge API first
2. **Wrong URL** — Verify `BRIDGE_API_URL` (default: `https://localhost:5001`)
3. **SSL certificate errors** — For local development, trust the dev certificate:
   ```bash
   dotnet dev-certs https --trust
   ```
4. **Firewall blocking** — Ensure localhost connections are allowed

### MCP tools not appearing in Copilot

**Symptom:** Copilot CLI doesn't show approval bridge tools.

**Possible causes:**

1. **Config file not loaded** — Restart the Copilot CLI after editing MCP config
2. **Invalid JSON** — Validate your `mcp.json` or `mcp-config.json` syntax
3. **Wrong path** — Verify the `--project` path or executable path is correct
4. **MCP server crashes on startup** — Run the MCP server manually to check for errors:
   ```bash
   set BRIDGE_API_KEY=raab_your-key
   cd src/Bridge.McpServer
   dotnet run
   ```

### Tool call times out

**Symptom:** Agent gets a timeout waiting for user response.

**Possible causes:**

1. **No mobile client connected** — Ensure the mobile app is running and connected via SignalR
2. **User didn't respond** — Increase `timeoutSeconds` parameter
3. **Request expired** — The background service expires requests after their timeout
4. **Network issues** — Check connectivity between MCP server and API

---

## Database Issues

### Migration fails

**Symptom:** `dotnet ef database update` fails.

**Possible causes:**

1. **Database doesn't exist** — EF Core creates it automatically, but the SQL Server instance must be running
2. **Connection string wrong** — Verify the startup project's connection string
3. **EF tools not installed:**
   ```bash
   dotnet tool install --global dotnet-ef
   ```
4. **Wrong project reference:**
   ```bash
   dotnet ef database update \
     --project src/Bridge.Infrastructure \
     --startup-project src/Bridge.Api
   ```

### "Login failed for user"

**Fix:** Verify SQL Server credentials. For the Docker setup, use `sa` / `BridgeDb_2024!`.

### Database is empty after restart

**Possible cause:** Using Docker without a volume mount. Ensure the `sqldata` volume is configured:
```yaml
volumes:
  sqldata:
    driver: local
```

---

## Docker Issues

### Docker compose fails to start

**Symptom:** `docker compose up` fails.

1. **Port conflict** — Ensure ports `1433` and `5001` are available
2. **SQL Server health check fails** — Wait for SQL Server to be ready (30+ seconds)
3. **Build fails** — Run `dotnet build` locally first to check for compilation errors

### API container can't reach SQL Server

**Symptom:** API container shows SQL connection errors.

**Fix:** Ensure the connection string uses the Docker service name, not `localhost`:
```
Server=sqlserver,1433;Database=BridgeDb;...
```

### Container runs but API doesn't respond

**Fix:** The container exposes port `8080` internally, mapped to `5001` externally:
```bash
# Correct
curl http://localhost:5001/health

# Wrong (unless inside the Docker network)
curl http://localhost:8080/health
```

---

## Performance Issues

### Requests are slow

1. **Database indexes** — Ensure migrations have run (indexes are created automatically)
2. **Many pending requests** — The expiration service processes all expired requests every 30 seconds
3. **Long-polling timeout** — The `/wait` endpoint holds connections; ensure your reverse proxy supports long-lived connections

### SignalR connection drops frequently

1. **Keep-alive interval** — Default SignalR keep-alive is 15 seconds. Ensure firewalls/proxies don't kill idle connections.
2. **Load balancer sticky sessions** — If running behind a load balancer, enable sticky sessions for SignalR
3. **Client reconnection** — The mobile app should use `WithAutomaticReconnect()`

---

## Logging

### Enable detailed logging

Set minimum log level in `appsettings.Development.json`:

```json
{
  "Serilog": {
    "MinimumLevel": {
      "Default": "Debug",
      "Override": {
        "Microsoft.AspNetCore": "Warning",
        "Microsoft.EntityFrameworkCore": "Information"
      }
    }
  }
}
```

### Key log messages to look for

| Log | Meaning |
|-----|---------|
| `Request expiration service started` | Background service is running |
| `Expired {Count} pending requests` | Requests were cleaned up |
| `User {UserId} connected to SignalR hub` | Mobile client connected |
| `Creating {Type} request: {Title}` | MCP tool creating a request |
| `Request {RequestId} resolved with status: {Status}` | Request completed |

### Log locations

- **Console**: All logs go to stdout via Serilog
- **Docker**: `docker compose logs -f bridge-api`
- **Structured logging**: Serilog supports JSON output, Seq, Application Insights, etc.

---

## Getting Help

1. Check the [API Reference](api-reference.md) for correct request/response formats
2. Use Swagger UI (`/swagger`) to test endpoints interactively
3. Check audit logs in the database for a trail of what happened
4. Enable debug logging to see detailed request/response information
