# Deployment

## Development on Windows

Use the installed .NET 10 SDK and an HTTPS development certificate trusted by the current user. From the solution root, run `dotnet dev-certs https --check --trust` to check trust. See [README](../README.md) for startup and credentials. Preserve existing User Secrets and the MAUI intermediate path C:\SMBuild\StackMedicAI\obj.

| Service | HTTPS | HTTP |
|---|---|---|
| API | 7048 | 5284 |
| Web | 7086 | 5272 |

Web requires secure cookies. BackendUrl targets the API from the Web server. Cors:WebOrigin identifies a permitted Web origin where needed. Use Development only locally. Keep the trusted demo origin limited to a controlled HTTPS service.

## Containers

With Docker and Compose available, provide the variables in .env.example through a private environment. SUPABASE_CONNECTION_STRING and JWT_KEY are required. Configure GEMINI_API_KEY, GEMINI_MODEL_ID and GEMINI_EMBEDDING_MODEL for inference. Keep values out of images, logs and screenshots.

```powershell
docker compose config --quiet
docker compose build
docker compose up -d
docker compose ps
curl.exe --fail http://127.0.0.1:8081/health
curl.exe --fail http://127.0.0.1:8080/health
```

Defaults bind Web, API and DemoAPI on loopback ports 8080, 8081 and 8082 respectively. Web uses http://api:8080/ inside the network. Terminate HTTPS at the trusted reverse proxy before serving Web with HttpsAtProxy. Forward WebSocket upgrades and persist data protection keys. Check login, hub reconnect, role enforcement and record visibility after recreation. Avoid running a second monitoring worker against the same database. Stop the demonstration with `docker compose stop`.

## Native targets

```powershell
$client = 'StackMedicAI/StackMedicAI/StackMedicAI.csproj'
dotnet build $client --no-restore -m:1 -f net10.0-windows10.0.19041.0
dotnet build $client --no-restore -m:1 -f net10.0-android
```

Use a reachable HTTPS backend with trusted certificate on the target. Device localhost refers to the device. Verify login, sync, process restart, airplane mode, cached history, denied writes, reconnect, logout and account switching. See [test limits](TESTING_REPORT.md) before claiming runtime support.

## Verification environment

The Windows check used an existing registered package with staged assets. Launch the registered app from Windows or Visual Studio. Running the loose executable outside package identity produced COM error 0x80040154 on this host.

The Android Debug build produced a signed APK. To continue on a phone, tap **Build number** seven times in **Settings ? About phone** (under **Software information** on Samsung). Enable **USB debugging** in **Developer options**, connect a data cable, unlock the phone and approve the computer fingerprint. Confirm that Android SDK platform tools report an authorized device with adb devices. Select that device in Visual Studio and configure a reachable, trusted HTTPS API in the signed-out app.

Windows had WSL 2.6.1 with default version 2 and an active hypervisor. Docker Desktop was unavailable. Before installing the [WSL 2 backend](https://docs.docker.com/desktop/setup/install/windows-install/), confirm virtualization, SLAT, memory and storage headroom for the engine and image layers. Static Compose inspection does not establish container health.
