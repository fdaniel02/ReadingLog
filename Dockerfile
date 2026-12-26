FROM mcr.microsoft.com/dotnet/sdk:11.0 AS build
WORKDIR /src
COPY Directory.Build.props ./
COPY src/ReadingLog/ReadingLog.csproj src/ReadingLog/packages.lock.json src/ReadingLog/
# Not --locked-mode: the lock file holds an implicit package whose version follows the SDK, and the floating
# sdk:11.0 tag moves to a new SDK with every .NET patch. CI restores in locked mode with the SDK from global.json.
RUN dotnet restore src/ReadingLog/ReadingLog.csproj
COPY src/ src/
RUN dotnet publish src/ReadingLog/ReadingLog.csproj -c Release -o /app --no-restore

FROM mcr.microsoft.com/dotnet/aspnet:11.0-resolute-chiseled-extra
WORKDIR /app
COPY --from=build /app .
EXPOSE 8080
USER $APP_UID
ENTRYPOINT ["dotnet", "ReadingLog.dll"]
