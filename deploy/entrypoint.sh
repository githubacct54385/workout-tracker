#!/bin/sh
# Starts the app. With LITESTREAM_BUCKET set, Litestream runs the app and copies
# the database to storage as it changes. Without it, backups are off.
set -eu

if [ -z "${LITESTREAM_BUCKET:-}" ]; then
  echo "Backups are off: LITESTREAM_BUCKET is not set."
  exec dotnet WorkoutTracker.Api.dll
fi

# A lost or new volume gets the latest copy back. This does nothing when the
# database is already there, or when there is no copy yet. If storage can't be
# reached, the app doesn't start, so it never begins again with an empty database.
litestream restore -config "$LITESTREAM_CONFIG" -if-db-not-exists -if-replica-exists "$DATABASE_PATH"

exec litestream replicate -config "$LITESTREAM_CONFIG" -exec "dotnet WorkoutTracker.Api.dll"
