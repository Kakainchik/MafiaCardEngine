## Local Development Quick Start

## Deploying the WebServer

`WebServer/WebServer.csproj` targets .NET 9 and serves both the web UI and API/SignalR hubs. Docker Compose with Caddy is the recommended deployment; a direct Linux `systemd` deployment is also documented below. Both methods require the same application configuration and secrets.

### Docker Compose (recommended)

Install Docker Engine and the Docker Compose plugin, then clone the repository on the server:

```bash
git clone https://github.com/Kakainchik/MafiaCardEngine.git /opt/MafiaCardEngine
cd /opt/MafiaCardEngine
cp .env.example .env
```

Edit `.env` and replace all `REPLACE_...` values. Generate the JWT secret with `openssl rand -base64 48`. Set `DOMAIN` to a DNS name pointing at this server; Caddy obtains and renews HTTPS certificates automatically when ports 80 and 443 are reachable. Protect `.env` because it contains signing and administrator credentials:

```bash
chmod 600 .env
docker compose up -d --build
docker compose logs -f paranoiacorp-server
```

The app is not published directly to the host; Caddy is the public entry point and forwards HTTP and SignalR/WebSocket traffic to the server. SQLite data and avatars are persisted in the `paranoia_app_data` Docker volume. Back up this volume, and avoid `docker compose down -v` unless you intend to delete that data. Use `docker compose up -d --build` after pulling changes to rebuild and restart.

The `.env.example` defaults to SQLite. To use PostgreSQL, set `DATABASE_TYPE=Npgsql` and provide an Npgsql connection string in `DATABASE_CONNECTION_STRING`; provision the database/user separately. The Docker app still uses the persistent volume for avatars. See [PostgreSQL instead of SQLite](#postgresql-instead-of-sqlite) for an example.

### Direct Linux deployment with systemd

#### 1. Publish the application

Install the .NET 9 SDK on the build machine and publish the web project:

```bash
git clone https://github.com/Kakainchik/MafiaCardEngine.git /opt/MafiaCardEngine
cd /opt/MafiaCardEngine
dotnet publish WebServer/WebServer.csproj -c Release -o /opt/paranoiacorp/publish
```

On the server, install the ASP.NET Core 9 runtime (if publishing framework-dependent), and create a service user and persistent data directories:

```bash
sudo useradd --system --home /opt/paranoiacorp --shell /usr/sbin/nologin paranoiacorp
sudo mkdir -p /opt/paranoiacorp /var/lib/paranoiacorp/avatars
sudo cp -a /opt/paranoiacorp/publish/. /opt/paranoiacorp/
sudo chown -R root:root /opt/paranoiacorp
sudo chown -R paranoiacorp:paranoiacorp /var/lib/paranoiacorp
```

If the publish directory is transferred from a build machine, copy its contents to `/opt/paranoiacorp` instead of running the `cp` command above. Keep the application files read-only to the service where practical; the service needs write access to the data directory.

### 2. Set required configuration and secrets

ASP.NET Core reads environment variables using double underscores for configuration sections. Create `/etc/paranoiacorp.env` with the following settings and replace every example value:

```ini
ASPNETCORE_ENVIRONMENT=Production
ASPNETCORE_URLS=http://127.0.0.1:8080

Jwt__Issuer=MafiaCardOS
Jwt__Audience=MafiaCardClient
Jwt__RefreshTokenTTL=7
Jwt__Secret=REPLACE_WITH_A_RANDOM_SECRET

Admin__InviteCode=REPLACE_WITH_A_PRIVATE_INVITE_CODE
Admin__Username=REPLACE_WITH_ADMIN_USERNAME
Admin__Password=REPLACE_WITH_A_STRONG_ADMIN_PASSWORD

Storage__DatabaseType=SQLite
Storage__AvatarDir=/var/lib/paranoiacorp/avatars
ConnectionStrings__DefaultConnection=Data Source=/var/lib/paranoiacorp/paranoiacorp.db
```

Required values and behavior:

| Setting | Purpose |
| --- | --- |
| `Jwt__Issuer`, `Jwt__Audience` | JWT issuer and audience. These have defaults in `WebServer/appsettings.json`; set them consistently with the clients that validate/use the tokens. |
| `Jwt__RefreshTokenTTL` | Required integer setting for refresh-token lifetime. The repository appsettings default is `7`. |
| `Jwt__Secret` | Required signing secret, at least 32 characters. Generate a unique value with `openssl rand -base64 48`; do not commit it or reuse the sample. |
| `Admin__InviteCode`, `Admin__Username`, `Admin__Password` | All three values are required because `Program.cs` binds the `Admin` section at startup. Keep the invite code and admin credentials private. |
| `ConnectionStrings__DefaultConnection` | Required database connection string. Use a persistent location for SQLite, or the PostgreSQL connection string shown below. |
| `Storage__DatabaseType` | Required outside Development. Use exactly `SQLite` or `Npgsql`. Development always selects SQLite. |
| `Storage__AvatarDir` | Required writable directory for uploaded avatars; it is validated at startup and created if needed. |

`Jwt__Issuer`/`Jwt__Audience` are provided by the checked-in appsettings defaults, but setting them explicitly in production makes the deployed values clear. Do not rely on Development settings for production. Secure the file so only root can read or edit it; systemd passes it to the service:

```bash
sudo chown root:root /etc/paranoiacorp.env
sudo chmod 600 /etc/paranoiacorp.env
```

### 3. Configure and start systemd

Create `/etc/systemd/system/paranoiacorp.service`:

```ini
[Unit]
Description=MafiaCardEngine WebServer
After=network-online.target
Wants=network-online.target

[Service]
WorkingDirectory=/opt/paranoiacorp
ExecStart=/usr/bin/dotnet /opt/paranoiacorp/WebServer.dll
User=paranoiacorp
Group=paranoiacorp
EnvironmentFile=/etc/paranoiacorp.env
Restart=on-failure
RestartSec=5
KillSignal=SIGINT

[Install]
WantedBy=multi-user.target
```

Enable it and check startup logs:

```bash
sudo systemctl daemon-reload
sudo systemctl enable --now paranoiacorp
sudo systemctl status paranoiacorp
sudo journalctl -u paranoiacorp -f
```

At startup the application creates the database schema if it does not exist. Back up the SQLite database and avatar directory; both contain persistent user data. The app binds to loopback in this example so clients must connect through the reverse proxy.

### 4. Configure HTTPS reverse proxy

Point a DNS name at the server and configure Caddy (or another reverse proxy) to forward HTTP and WebSocket traffic to `127.0.0.1:8080`. For Caddy, a minimal site block is:

```caddy
paranoia.example.com {
    reverse_proxy 127.0.0.1:8080
}
```

Caddy obtains HTTPS certificates when DNS is correctly configured and ports 80/443 are reachable. Keep the application port private. The server processes `X-Forwarded-For` and `X-Forwarded-Proto` headers, so only expose it behind a trusted proxy.

### PostgreSQL instead of SQLite

Use the PostgreSQL EF Core provider by changing the settings in `/etc/paranoiacorp.env`:

```ini
Storage__DatabaseType=Npgsql
ConnectionStrings__DefaultConnection=Host=db.example.com;Port=5432;Database=mafiacard;Username=app_user;Password=REPLACE_WITH_A_SECRET
```

Provision the PostgreSQL database and user separately, use TLS/network controls appropriate to the host, and protect the password like the JWT secret. `Storage__AvatarDir` is still required. The database schema is created at app startup; changing database providers does not copy existing SQLite data.

## License & Credits

Built with .NET 9, ASP.NET Core, EF Core, and SignalR.
