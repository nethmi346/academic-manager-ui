# Academic Manager UI

Avalonia Desktop UI for Academic Manager.

Framework: Avalonia 11 on .NET 8

Backend API expected at: `http://localhost:8000/api/v1/`

## Prerequisites

- .NET 8 SDK
- `make` (optional)
- Running backend API (from `academic-manager-api`)

## Install Prerequisites (Ubuntu/Debian)

```bash
sudo apt update
sudo apt install -y make wget gnupg ca-certificates

# Add Microsoft package feed for .NET
wget https://packages.microsoft.com/config/ubuntu/$(lsb_release -rs)/packages-microsoft-prod.deb -O /tmp/packages-microsoft-prod.deb
sudo dpkg -i /tmp/packages-microsoft-prod.deb

sudo apt update
sudo apt install -y dotnet-sdk-8.0
```

Verify:

```bash
dotnet --version
make --version
```

## Quick Start

```bash
make run
```

Or directly:

```bash
dotnet run --project desktop/AcademicManager.Desktop.csproj
```

## Build / Publish

```bash
make build
make publish
```

With custom publish options:

```bash
make publish CONFIGURATION=Release PUBLISH_ARGS="-r linux-x64 --self-contained false"
```

## Make Targets

- `make build` - build desktop project
- `make run` - run desktop project
- `make publish` - publish desktop app

## Project Structure

- `desktop/` - Avalonia app source
- `desktop/ViewModels/` - MVVM view models and navigation
- `desktop/Views/` - page views (`Dashboard`, `Subjects`, `Assignments`, `Marks`, `Timetable`, `Reports`, `Settings`)
- `desktop/Services/ApiClient.cs` - HTTP client integration
- `desktop/Models/` - UI DTO models

## API Integration

Configured in `desktop/Services/ApiClient.cs`:

- Base URL default: `http://localhost:8000/api/v1/`
- Can be changed from UI Settings and persisted locally
- Uses `/health` for connection checks

## Run With Backend

Terminal 1:

```bash
make init
make mysql-create
make run
```

Terminal 2:

```bash
make run
```
