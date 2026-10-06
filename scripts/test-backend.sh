#!/bin/sh
set -eu
cd "$(dirname "$0")/.."
set -a
. ./.env
set +a
export MOTIO_TEST_POSTGRES="Host=127.0.0.1;Port=55432;Database=postgres;Username=motio;Password=$POSTGRES_PASSWORD"
dotnet test backend/VehicleCare.sln --no-restore --disable-build-servers "$@"
