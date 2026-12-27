# Environment variables

Polybucket has two application containers. The **API** container runs the ASP.NET Core process. The **frontend** container runs the Next.js site. Set a variable on the container that reads it. A variable set on the other container has no effect.

The API maps environment variables onto configuration with a double underscore. `Database__Host` sets `Database:Host`. `Email__Smtp__Host` sets `Email:Smtp:Host`. Array items use a numeric suffix, for example `Cors__AllowedOrigins__0`.

The process reads configuration on every start. **Read** and **used** are not the same thing. Some values are applied only while the site has no saved state. After that state exists, the process still reads the variable and then ignores the value. The admin password is the clear case: it creates the first Admin user, and it does not change that user later.

Object storage for uploads and downloads is stored in PostgreSQL by the setup wizard. The API does not take the live endpoint, keys, or bucket from environment variables. Leave `Storage__*` and `AppSettings__Storage__*` unset. If you set an endpoint, access key, secret, or bucket name, startup checks that the set is complete, and the running storage client still uses the database.

PostgreSQL, Silo, Mailpit, and Grafana in Compose have their own variables. Those variables are not listed here.

## API container

| Variable | Controls | After first deployment |
| --- | --- | --- |
| `ASPNETCORE_ENVIRONMENT` | Host environment. `Development` opens CORS to every origin, enables Swagger, and skips the non-development admin-password check. Any other value, including `Production`, uses the production CORS list and requires `Admin__Password`. | Yes. Read on every start. |
| `ASPNETCORE_URLS` | Addresses Kestrel binds inside the container. Compose sets `http://*:11666`. | Yes. Read on every start. |
| `AllowedHosts` | Host header filter. The image default is `*`. | Yes. Read on every start. |
| `Logging__LogLevel__Default` | Minimum level for the API log file. The image default is `Information`. | Yes. Read on every start. |
| `Database__Host` | PostgreSQL host. Required unless `Database__ConnectionString` is set. | Yes. Used for every database connection. |
| `Database__Port` | PostgreSQL port. `5432` when unset or `0`. | Yes. Used for every database connection. |
| `Database__Name` | Database name. Required unless `Database__ConnectionString` is set. The name must match `[a-z0-9_]+` when the API creates the database. | Yes. Used for every database connection. |
| `Database__Username` | PostgreSQL user. Required unless `Database__ConnectionString` is set. | Yes. Used for every database connection. |
| `Database__Password` | PostgreSQL password. Empty when unset. | Yes. Used for every database connection. |
| `Database__SslMode` | TLS mode for the generated connection string. Use an Npgsql name such as `Disable`, `Prefer`, `Require`, or `VerifyFull`. | Yes. Used for every database connection. |
| `Database__ConnectionString` | Full Npgsql connection string. When set, the host, port, name, user, password, and SSL fields are not used to build the connection. | Yes. Used for every database connection. |
| `Database__MaintenanceDatabase` | Maintenance database used when the API creates the application database. The image default is `postgres`. | Yes. Used on every start when the API checks or creates the database. |
| `Database__EnsureDatabaseCreated` | When `true` (the image default), the API creates the database catalog if it is missing. When `false`, the catalog must already exist. Migrations still run. | Yes. Checked on every start. Creating the catalog has an effect only while the catalog is missing. |
| `Database__SkipHostDatabaseInitialization` | When `true`, the API skips database create, migrations, and seed. Leave this unset on a deployment. | Yes. Checked on every start. A normal deployment keeps it `false`. |
| `Admin__Username` | Username of the bootstrap Admin user. The image default is `admin`. Ignored when `Admin__LoginIdentifier` is `Email`. | Read on every start. Applied only when no user has the Admin role. A later change does not rename the account. |
| `Admin__Email` | Email of the bootstrap Admin user. The image default is `admin@polybucket.com`. This is also the username when `Admin__LoginIdentifier` is `Email`. | Read on every start. Applied only when no user has the Admin role. A later change does not update the account. |
| `Admin__Password` | Password of the bootstrap Admin user. When empty in `Development`, the API generates a password and writes it to the log. Outside `Development`, an empty value stops startup, including after the Admin user already exists. | Read on every start. The password is written only when no user has the Admin role. After that account exists, the value is not applied. Change the password in the product, not with this variable. |
| `Admin__LoginIdentifier` | `Username` (default) or `Email`. Selects which value is stored as the Admin login name during bootstrap. | Read on every start. Applied only when no user has the Admin role. |
| `AppSettings__Security__JwtSecret` | Secret used to sign access tokens and to validate them. Minimum length is 32 characters. When set, this value wins over `JWT_SECRET`. | Yes. Used for every token that is signed or checked. Changing it invalidates existing access tokens. Keep the same value across restarts. |
| `JWT_SECRET` | Fallback signing secret when `AppSettings__Security__JwtSecret` is missing or whitespace-only. Minimum length is 32 characters. Used for JWT middleware validation, access-token issuance, and federation. | Yes, when the app-settings secret is unset. It does not replace a non-empty app-settings secret. |
| `AppSettings__Security__JwtIssuer` | `iss` claim written into access tokens and checked on validation. The image default is `polybucket-api`. | Yes. Used for every token that is signed or checked. |
| `AppSettings__Security__JwtAudience` | `aud` claim written into access tokens and checked on validation. The image default is `polybucket-client`. | Yes. Used for every token that is signed or checked. |
| `AppSettings__Security__AccessTokenExpiryMinutes` | Fallback access-token lifetime in minutes. The image default is `60`. | Rarely. The lifetime stored in the database is used. This value is used only when that stored lifetime is not a positive number. |
| `AppSettings__Security__RefreshTokenExpiryDays` | Fallback refresh-token lifetime in days. The image default is `7`. | Rarely. The lifetime stored in the database is used. This value is used only when that stored lifetime is not a positive number. |
| `AppSettings__Impersonation__Enabled` | Allows an administrator to open a session as another user. The production image default is `false`. The frontend has a separate switch. Both must allow impersonation. | Yes. Checked on every impersonation request. |
| `AppSettings__Impersonation__AccessTokenExpiryMinutes` | Lifetime of an impersonation access token. The image default is `30`. The API clamps the value to 5–120 minutes. | Yes. Used each time an impersonation session starts. |
| `RecoveryCodes__CodeCount` | How many recovery codes are created for a user. The default is `10`. | Yes. Used each time recovery codes are created, including accounts created after the first deployment. |
| `RecoveryCodes__CodeLength` | Length of each recovery code. The default is `12`. | Yes. Used each time recovery codes are created. |
| `FRONTEND_URL` | Browser origin of the site. In non-development environments it is added to the CORS allow-list. When `AppSettings__Frontend__BaseUrl` is empty, this value becomes that base URL (OAuth return path and the email link fallback). | Yes. CORS uses it on each browser request outside `Development`. The base URL is filled at startup when the app-settings value is empty. |
| `AppSettings__Frontend__BaseUrl` | Public site URL used for the OAuth return path (`{base}/auth/callback`) and as the email public URL when email settings have none. This value wins over `FRONTEND_URL` for the base URL. | Yes. Read on every OAuth redirect and whenever email links need a public URL that is not set elsewhere. |
| `CORS__ALLOWED_ORIGINS` | Comma-separated browser origins allowed to call the API. Example: `https://models.example.com,https://www.example.com`. | Yes, on each request, when `ASPNETCORE_ENVIRONMENT` is not `Development`. In `Development` every origin is allowed. |
| `Cors__AllowedOrigins__0` | One CORS origin. Increase the index for more origins (`__1`, `__2`). Same production-only effect as `CORS__ALLOWED_ORIGINS`. | Yes, on each request, when `ASPNETCORE_ENVIRONMENT` is not `Development`. |
| `Email__Transport` | Mail transport: `Disabled`, `Smtp`, or `Log`. A set value overrides the transport saved in the database. A set SMTP host also forces `Smtp` when this variable is unset. | Yes. Applied on every send. The admin email screen cannot change a value that comes from the environment. Clear the variable to return control to the database. |
| `Email__FromAddress` | From address on outgoing mail. Overrides the database when set. | Yes. Applied on every send while set. |
| `Email__FromName` | From display name. Overrides the database when set. The fallback name is `PolyBucket`. | Yes. Applied on every send while set. |
| `Email__ReplyTo` | Reply-To address. Overrides the database when set. | Yes. Applied on every send while set. |
| `Email__PublicBaseUrl` | Absolute public site URL placed in email links. Overrides the database when set. Federation also uses this URL as the instance base URL when it is present. | Yes. Applied on every send, and on federation identity, while set. |
| `Email__RequireEmailVerification` | When `true`, new accounts must verify email. Overrides the database when set. | Yes. Checked on registration and sign-in while set. |
| `Email__Smtp__Host` | SMTP server. A non-empty host selects SMTP when `Email__Transport` is unset. Overrides the database when set. | Yes. Applied on every SMTP send while set. |
| `Email__Smtp__Port` | SMTP port. Overrides the database when set. The database fallback is `587`. | Yes. Applied on every SMTP send while set. |
| `Email__Smtp__Security` | SMTP security: `None`, `StartTls`, `SslOnConnect`, or `Auto`. Overrides the database when set. | Yes. Applied on every SMTP send while set. |
| `Email__Smtp__Username` | SMTP username. Overrides the database when set. | Yes. Applied on every SMTP send while set. |
| `Email__Smtp__Password` | SMTP password. Overrides the database when set. Do not set this together with `Email__Smtp__PasswordFile`. | Yes. Applied on every SMTP send while set. |
| `Email__Smtp__PasswordFile` | File inside the container whose contents are the SMTP password. Do not set this together with `Email__Smtp__Password`. The file must exist at startup. | Yes. Read when mail is sent while set. |
| `Email__Smtp__TimeoutSeconds` | SMTP command timeout in seconds. The image default is `30`. Allowed range is 1–600. This value is not stored in the database. | Yes. Applied on every SMTP send. |
| `Email__Smtp__AllowInvalidCertificates` | Accepts an SMTP server certificate that fails validation. Overrides the database when set. | Yes. Applied on every SMTP send while set. |
| `Email__Dispatcher__Enabled` | Runs the background mail queue. The image default is `true`. This value is not stored in the database. | Yes. Checked on every dispatcher loop. |
| `Email__Dispatcher__BatchSize` | Messages claimed per dispatcher pass. The image default is `20`. | Yes. Used on every dispatcher pass. |
| `Email__Dispatcher__MaxAttempts` | Send attempts before a message is abandoned. The image default is `8`. | Yes. Used on every dispatcher pass. |
| `Email__Dispatcher__PollSeconds` | Seconds between dispatcher passes. The image default is `5`. | Yes. Used on every dispatcher loop. |
| `Email__Dispatcher__LockSeconds` | Seconds a claimed message stays locked. The image default is `120`. Minimum is `10`. | Yes. Used on every dispatcher pass. |
| `Email__Dispatcher__SentRetentionDays` | Days sent messages stay in the outbox before cleanup. The image default is `30`. | Yes. Used when the dispatcher cleans the outbox. |
| `Instance__BaseUrl` | Public base URL of this instance for federation. Used only when email settings have no public base URL. The request URL is the next fallback. | Yes, while email settings have no public base URL. After a public URL is saved, this variable is not used for federation identity. |
| `Federation__AllowPrivatePeerUrls` | When `true`, federation accepts peer URLs that point at loopback, private, link-local, or other internal addresses. The default is `false`. Peer URLs must still use HTTPS; HTTP peers are always rejected. The API logs a **warning** at startup when this is enabled. Use `true` only for local development or for a private network that you control. | Yes. Read once when the API starts. Restart the API after a change. |
| `Marketplace__BaseUrl` | Plugin marketplace URL. The code default is `http://localhost:5001`. | Read on every marketplace lookup. Used only while the database has no saved marketplace URL. After that URL is saved, this variable is not used. |
| `ModelPreviews__WorkerEnabled` | Runs the background preview worker. The default is `true`. | Yes. Checked for the life of the process. |
| `ModelPreviews__PollSeconds` | Seconds between preview queue polls. The default is `15`. | Yes. Used on every poll. |
| `ModelPreviews__BatchSize` | Previews claimed per pass. The default is `2`. | Yes. Used on every pass. |
| `ModelPreviews__LockSeconds` | Seconds a claimed preview stays locked. The default is `600`. | Yes. Used on every pass. |
| `ModelPreviews__MaxAttempts` | Attempts before a preview is abandoned. The default is `3`. | Yes. Used on every pass. |
| `ModelPreviews__DefaultSize` | Preview size name when a job does not set one. The default is `thumbnail`. | Yes. Used when a job has no size. |
| `ModelPreviews__BrowserExecutablePath` | Chromium binary used to render previews. Checked before `PUPPETEER_EXECUTABLE_PATH`. On Windows, point at Chrome or Edge (for example `C:\Program Files\Google\Chrome\Application\chrome.exe`). | Yes. Used each time a preview is rendered. |
| `PUPPETEER_EXECUTABLE_PATH` | Chromium binary used when `ModelPreviews__BrowserExecutablePath` is empty. The runtime and development API images set `/usr/bin/chromium`. | Yes. Used each time a preview is rendered. |
| `ModelPreviews__MaxConcurrentRenders` | Headless preview jobs that may run at once. The default is `2`. | Yes. Used for each preview render. |
| `ModelPreviews__RenderAcquireTimeoutSeconds` | Seconds to wait for a render slot before failing the job. The default is `120`. | Yes. Used for each preview render. |
| `ModelPreviews__AllowRuntimeBrowserDownload` | When `true`, Puppeteer may download Chromium at runtime if no executable is configured. The default is `false` (production-safe). Use `true` only on local dev machines without a system browser. | Yes. Used when resolving the browser path. |
| `ModelPreviews__PageTimeoutSeconds` | Seconds to wait for the preview page and model load. The default is `30`. | Yes. Used for each preview render. |
| `ForwardedHeaders__Enabled` | Honors `X-Forwarded-For`, `X-Forwarded-Proto`, and `X-Forwarded-Host`. The image default is `true`. Set `false` when no reverse proxy sits in front of the API. | Yes. Applied to each request. A change applies after the container restarts. |
| `ForwardedHeaders__ForwardLimit` | How many proxy hops to trust. The image default is `1`. `0` or a negative value means no limit. | Yes. Applied to each request after restart. |
| `ForwardedHeaders__KnownProxies__0` | One trusted proxy IP. Add `__1`, `__2`, and so on for more addresses. | Yes. Applied to each request after restart. |
| `ForwardedHeaders__KnownNetworks__0` | One trusted proxy CIDR, for example `10.0.0.0/8`. The image defaults are `10.0.0.0/8`, `172.16.0.0/12`, and `192.168.0.0/16`. | Yes. Applied to each request after restart. |
| `RateLimiting__Enabled` | Turns on API rate limits (global default and per-endpoint policies). The image default is `true`. Logs a startup warning when `false`. | Yes. Applied to limited requests after restart. |
| `RateLimiting__AuthStrict__PermitLimit` | Requests allowed per window for the strict auth and bulk-delete policy. The image default is `10`. `0` disables that policy. | Yes. Applied after restart. |
| `RateLimiting__AuthStrict__WindowSeconds` | Window length in seconds for the strict auth policy. The image default is `60`. | Yes. Applied after restart. |
| `RateLimiting__AuthStandard__PermitLimit` | Requests allowed per window for the standard auth policy. The image default is `60`. `0` disables that policy. | Yes. Applied after restart. |
| `RateLimiting__AuthStandard__WindowSeconds` | Window length in seconds for the standard auth policy. The image default is `60`. | Yes. Applied after restart. |
| `RateLimiting__SearchStandard__PermitLimit` | Requests allowed per window for anonymous search endpoints (`GET /api/search`, `GET /api/search/models`). The image default is `45`. `0` disables that policy. | Yes. Applied after restart. |
| `RateLimiting__SearchStandard__WindowSeconds` | Window length in seconds for the search policy. The image default is `60`. | Yes. Applied after restart. |
| `RateLimiting__CollectionAccess__PermitLimit` | Requests allowed per window for `POST /api/collections/{id}/access` password checks. The image default is `10`. `0` disables that policy. | Yes. Applied after restart. |
| `RateLimiting__CollectionAccess__WindowSeconds` | Window length in seconds for the collection access policy. The image default is `60`. | Yes. Applied after restart. |
| `RateLimiting__ReportSubmission__PermitLimit` | Requests allowed per window for `POST /api/reports`. The image default is `10`. `0` disables that policy. | Yes. Applied after restart. |
| `RateLimiting__ReportSubmission__WindowSeconds` | Window length in seconds for the report submission policy. The image default is `60`. | Yes. Applied after restart. |
| `RateLimiting__GlobalDefault__PermitLimit` | Requests allowed per window per client IP across all API endpoints except `/health`. The image default is `300`. `0` disables the global limiter. | Yes. Applied after restart. |
| `RateLimiting__GlobalDefault__WindowSeconds` | Window length in seconds for the global default policy. The image default is `60`. | Yes. Applied after restart. |
| `POLYBUCKET_TEST_HOST` | **Test-only.** Never set in production. In non-Production environments, `true` skips file logging and disables rate limiting (with a startup warning) unless `POLYBUCKET_FORCE_RATE_LIMIT=true`. Ignored for rate limiting in `Production` with a startup warning. | Yes. Read once at startup. |
| `POLYBUCKET_FORCE_RATE_LIMIT` | **Test-only.** When `true` alongside `POLYBUCKET_TEST_HOST=true`, keeps rate limiting active so integration tests can verify `429` behavior. | Yes. Read once at startup. |
| `OpenTelemetry__ServiceName` | Service name on exported traces and metrics. The image default is `polybucket-api`. | Yes. Read on every start. |
| `OpenTelemetry__ServiceVersion` | Service version on exported telemetry. The image default is `1.0.0`. | Yes. Read on every start. |
| `OpenTelemetry__OtlpEndpoint` | OTLP/gRPC collector URL. The image default is `http://lgtm:4317`. Set this name to point at another collector. `OTEL_EXPORTER_OTLP_ENDPOINT` is only a fallback when this setting is absent, and the image always sets it. | Yes. Read on every start. |
| `OTEL_SDK_DISABLED` | When `true`, the API does not export traces or metrics. In-process instrumentation still runs. | Yes. Read on every start. |
| `Mcp__Enabled` | When `true` at startup, registers the stateless HTTP MCP server (Model Context Protocol) on the API process. The Compose default is `false`. After registration, the **Admin → System → MCP** setting can disable or re-enable the endpoint without restart. | Yes. Read on every start. Portal `Mcp:Enabled` applies per MCP request when this is `true`. |
| `Mcp__EndpointPath` | URL path for MCP HTTP transport. The default is `/mcp`. | Yes. Read on every start. |
| `Mcp__AllowedHosts__0` | Trusted hostname for MCP requests (DNS rebinding protection). Each entry may be a bare hostname, `hostname:port`, or `https://hostname/...`; the API normalizes to the hostname and compares `Host` on `/mcp` requests. Add `__1`, `__2`, and so on for more hosts. When unset, host validation is not enforced. Never use `*`. | Yes. Applied to MCP requests after restart. |
| `Mcp__CorsAllowedOrigins__0` | Optional `https://origin` (or `http://origin`) for browser MCP clients. When set, `/mcp` uses a dedicated `McpCors` policy for those origins only. When unset, the default API CORS policy applies. | Yes. Applied to MCP requests after restart. |

## Frontend container

The production image listens on port 3000. On every container start, the entrypoint rewrites the built-in API URL placeholder from `POLYBUCKET_API_URL`, or from `NEXT_PUBLIC_API_URL` when the first variable is unset. That rewrite runs on later starts as well. It is not limited to the first deployment.

The browser calls the site, and the site calls the API. `POLYBUCKET_API_URL` must be a URL the frontend container can open, such as `http://api:11666`. `NEXT_PUBLIC_API_URL` must be a URL the browser can open, such as `https://api.example.com`.

| Variable | Controls | After first deployment |
| --- | --- | --- |
| `NODE_ENV` | Runtime mode. The production image sets `production`. In production the session secret is required, the content security policy drops `unsafe-eval`, and HTTP image URLs in markdown, avatars, and the model carousel are refused. The impersonation default file is `appsettings.json` in production and `appsettings.Development.json` otherwise. | Yes. Read on every request path that checks the mode. |
| `PORT` | Port the Next.js server binds. The image sets `3000`. | Yes. Read on every start. |
| `HOSTNAME` | Interface the Next.js server binds. Set `0.0.0.0` when the server must accept connections from outside the container network namespace. | Yes. Read on every start. |
| `POLYBUCKET_API_URL` | Base URL the server uses for the BFF, session calls, and federation proxy. It is also the URL written into the production build at container start when it is set. Must be `http` or `https`. The fallback is `http://localhost:11666`. | Yes. Read on every server-side API call, and again on every container start in the production entrypoint. |
| `NEXT_PUBLIC_API_URL` | Browser-facing API origin. Used for the content security policy `connect-src`, and as the server API URL when `POLYBUCKET_API_URL` is unset. In the production image it is also the entrypoint fallback for the build rewrite. | Yes. Read at container start and on later server requests. The browser bundle receives the value written at the latest container start. |
| `POLYBUCKET_INTERNAL_BASE_URL` | Server-side API base URL for `getApiConfig` only (some server pages and the shared HTTP client). The BFF does not read it. When unset, those callers use `POLYBUCKET_API_URL`, then `NEXT_PUBLIC_API_URL`. | Yes. Read on each server render that uses `getApiConfig`. |
| `SESSION_SECRET` | Key that seals and opens the browser session cookie. Production refuses to start, and refuses to seal a session, when the value is missing or shorter than 32 characters. In development an unset value uses a built-in development secret. | Yes. Used on every sign-in and on every later request that opens the session cookie. Keep the same value across restarts. A new value makes existing cookies unreadable. |
| `IMPERSONATION_ENABLED` | Turns the frontend impersonation routes on or off. Accepted true values are `true`, `1`, `yes`, and `on`. Accepted false values are `false`, `0`, `no`, and `off`. When unset, the frontend reads `Impersonation.Enabled` from its appsettings file (`false` in the production file). The API has its own `AppSettings__Impersonation__Enabled` switch. Both must allow impersonation. | Yes. Read each time the site checks or starts impersonation. |
