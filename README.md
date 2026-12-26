# ReadingLog

[![CI](https://github.com/fdaniel02/ReadingLog/actions/workflows/ci.yml/badge.svg?branch=main)](https://github.com/fdaniel02/ReadingLog/actions/workflows/ci.yml)
[![Quality Gate Status](https://sonarcloud.io/api/project_badges/measure?project=fdaniel02_ReadingLog&metric=alert_status)](https://sonarcloud.io/summary/new_code?id=fdaniel02_ReadingLog)

Reading statistics from my Boox e-readers: what I read, and how many pages per day, week, month and year.

An app on the Boox copies the reading log of NeoReader, Boox's built-in reading app, to a server app that calculates and
shows the statistics. So far the Boox app only reads the log and records when it ran; the server app is an empty page.

## Project layout

```
ReadingLog.slnx
src/ReadingLog/              the server app (Blazor Server)
src/ReadingLog.Boox/         the Boox app (.NET for Android)
tests/ReadingLog.Tests/      tests of the server app (xUnit v3)
.github/workflows/ci.yml     build and test on every pull request and push to main; on main, publish the image
.github/dependabot.yml       weekly update pull requests for NuGet packages, the .NET SDK and GitHub Actions
```

NuGet versions are locked in `packages.lock.json` (enabled in `Directory.Build.props`); CI restores in locked mode.
After changing a package, commit the updated lock file too.

The lock file also holds a package the SDK adds implicitly, whose version follows the SDK. So when you change the
SDK version in `global.json`, regenerate the lock files in the same pull request:

```powershell
dotnet restore --force-evaluate
```

The Docker image builds with the newest .NET 11 SDK and runtime (`sdk:11.0` and `aspnet:11.0-resolute-chiseled-extra`)
and restores without locked mode, so it picks up .NET patches on every build without depending on `global.json`.

## Build and test

The Boox app needs the Android workload, SDK and JDK. Once, from the repository root:

```powershell
dotnet workload install android
dotnet build src/ReadingLog.Boox -t:InstallAndroidDependencies -p:AndroidSdkDirectory=C:\Android\Sdk -p:JavaSdkDirectory=C:\Android\Jdk -p:AcceptAndroidSdkLicenses=True
```

Then create `src/ReadingLog.Boox/ReadingLog.Boox.csproj.user` (not in git), so every build finds them:

```xml
<Project>
  <PropertyGroup>
    <AndroidSdkDirectory>C:\Android\Sdk</AndroidSdkDirectory>
    <JavaSdkDirectory>C:\Android\Jdk</JavaSdkDirectory>
  </PropertyGroup>
</Project>
```

```powershell
dotnet build
dotnet run --project src/ReadingLog
dotnet test --project tests/ReadingLog.Tests --coverlet
```

Run the tests with `--project`: on the whole solution, `dotnet test` also looks for a device to run the Boox app on.

Tests run on Microsoft Testing Platform (set in `global.json`). `--coverlet` writes an OpenCover report
to `TestResults/coverage.opencover.*.xml`; the settings are in `tests/ReadingLog.Tests/testconfig.json`.

## Install on a Boox

With USB debugging on and the Boox connected:

```powershell
adb install -r src/ReadingLog.Boox/bin/Debug/net11.0-android/android-arm64/uk.robospace.readinglog-Signed.apk
```

Boox freezes newly installed apps. Long-press the icon to unfreeze it, exclude it from battery optimisation, and open it
once to schedule the hourly job.

## CI

`Build and test` builds both apps, runs the tests and sends the analysis to SonarCloud (project
`fdaniel02_ReadingLog`). `Docker image` builds the server app's image and scans it with Trivy; on `main`,
`Publish image` pushes `ghcr.io/fdaniel02/readinglog` with the tags `sha-<commit>` (for Argo CD Image Updater) and
`latest`.

The SonarCloud project and its token (the secret `SONAR_TOKEN`, for Actions and Dependabot) are managed in
[homelab-tofu](https://github.com/fdaniel02/homelab-tofu) (`sonarcloud.tf`). Without the secret, the analysis is
skipped.

## Counting rules

Planned, not built yet.

- The unit is %, which doesn't depend on font or screen size. Pages = newly read % x the book's page count.
- Each book has one fixed page count for all devices. It starts as NeoReader's total and can be changed to the printed
  edition's; the history follows.
- Each part of a book counts once per read-through, on the day it was first read. Flipping back adds nothing, and jumping
  ahead doesn't count the skipped part.
- Views under 3 seconds don't count. The exact limit matters little: the total changes by 1-2% between 2 and 10 seconds.
- Progress is how much has been read, not the last page opened.
- A book is finished when NeoReader marks it, or at 97%. Can be corrected by hand.
- Starting a finished book again begins a new read-through; it can also be started by hand.
- PDFs count like any other book. Individual files can be excluded, e.g. puzzle books.

## NeoReader log

Undocumented by Boox, so a firmware update can change it. Seen on the Note Air 3, Android 12, firmware 4.2 (2026-05-19).

- URI: `content://com.onyx.kreader.statistics.provider/OnyxStatisticsModel`
- `type`: 0 = opened, 1 = page turn, 5 = end of a session, 6 = finished. 2 and 4 are related to highlights and notes. 3 is
  unknown.
- `eventTime` is when the event ended, in ms. `durationTime` is in ms and stops at 600,000 (10 minutes).
- Page turn: `currPage` is the new page and `lastPage` the **previous** page, not the total. The duration belongs to
  `lastPage`. Pages count from 0.
- `readingProgress` (%) is only filled in on type 5. Total pages = (`currPage` + 1) / % x 100. The total changes with the
  layout, so use the one from the end of the same session.
- At the end of a session a second page turn of a few ms follows; the 3-second limit drops it.
- `title` is only filled in on type 0, and is the file name. Books are told apart by `docId` and `md5`.
- Two files of the same book have different `docId` and `md5` values, so they show up as two books.
- About 45% of the page turns are under 3 seconds.
- Finished books aren't always marked as finished.
