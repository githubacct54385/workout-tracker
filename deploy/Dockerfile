# Builds the API and the Blazor WebAssembly front end into one image.
# Build context is the repository root:
#   docker build -f deploy/Dockerfile .

FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src

# Restore first so the package layer is cached between code changes.
COPY global.json Directory.Build.props .editorconfig ./
COPY src/WorkoutTracker.Shared/WorkoutTracker.Shared.csproj src/WorkoutTracker.Shared/
COPY src/WorkoutTracker.Web/WorkoutTracker.Web.csproj src/WorkoutTracker.Web/
COPY src/WorkoutTracker.Api/WorkoutTracker.Api.csproj src/WorkoutTracker.Api/
RUN dotnet restore src/WorkoutTracker.Api/WorkoutTracker.Api.csproj

COPY src/ src/
RUN dotnet publish src/WorkoutTracker.Api/WorkoutTracker.Api.csproj \
    --configuration Release \
    --no-restore \
    --output /app

FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS runtime
WORKDIR /app

# The SQLite database lives in /data, which is mounted from outside the
# container so it survives restarts and image rebuilds.
RUN mkdir -p /data && chown "$APP_UID" /data
VOLUME /data

COPY --from=build /app .

# Litestream backs the database up while the app runs (see deploy/entrypoint.sh).
COPY --from=litestream/litestream:0.5.19-scratch /usr/local/bin/litestream /usr/local/bin/litestream
COPY deploy/litestream.yml /etc/litestream.yml
COPY --chmod=755 deploy/entrypoint.sh /usr/local/bin/entrypoint.sh
# DATABASE_PATH must name the same file as ConnectionStrings__Default.
ENV DATABASE_PATH=/data/workouttracker.db
ENV LITESTREAM_CONFIG=/etc/litestream.yml

ENV ASPNETCORE_HTTP_PORTS=8080
EXPOSE 8080

USER $APP_UID
ENTRYPOINT ["/usr/local/bin/entrypoint.sh"]
