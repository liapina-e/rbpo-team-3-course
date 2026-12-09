FROM mcr.microsoft.com/dotnet/sdk:8.0.428@sha256:1b955f179b02df4f0eb5fadedaa898cbe44d620a64aab52eec72c8e91d1355b5 AS build
WORKDIR /source

COPY global.json ./
COPY TempShare.Api/TempShare.Api.csproj TempShare.Api/
RUN dotnet restore TempShare.Api/TempShare.Api.csproj --use-lock-file --lock-file-path /tmp/packages.lock.json

COPY TempShare.Api/ TempShare.Api/
RUN dotnet publish TempShare.Api/TempShare.Api.csproj --configuration Release --no-restore --output /app -p:UseAppHost=false

RUN mkdir -p /storage

FROM scratch AS s11-graph
COPY --from=build /tmp/packages.lock.json /packages.lock.json

FROM mcr.microsoft.com/dotnet/aspnet:8.0.34-noble-chiseled-extra@sha256:85063596009fe20db4108253acfff4edd36a60c343fec5d2fd6da53d4f1d9f5d AS runtime
WORKDIR /app
ENV ASPNETCORE_HTTP_PORTS=8080
COPY --from=build /app ./
COPY --from=build --chown=1654:1654 /storage/ ./storage/
USER $APP_UID
EXPOSE 8080
ENTRYPOINT ["dotnet", "TempShare.Api.dll"]
