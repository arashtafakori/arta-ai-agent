# Admin Server API Configuration

Add a background service bearer token so seeding can call the media service without an HTTP context:

- appsettings.json example:

```
{
  "ServiceAuth": {
    "BearerToken": "Bearer <your-token>"
  }
}
```

- Alternatively, set environment variables:

- Windows PowerShell:
```
$env:SERVICE_BEARER_TOKEN = 'Bearer <your-token>'
```
- Linux/Git Bash:
```
export SERVICE_BEARER_TOKEN='Bearer <your-token>'
```

- Docker Compose (already wired): set `SERVICE_BEARER_TOKEN` in your `.env` or compose overrides; it is mapped to `ServiceAuth__BearerToken`.
