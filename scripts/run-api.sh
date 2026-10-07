#!/bin/sh
set -eu
cd "$(dirname "$0")/.."
if [ ! -f .env ]; then sh scripts/setup-local.sh; fi
set -a
. ./.env
set +a
export ConnectionStrings__Database="Host=127.0.0.1;Port=55432;Database=motio;Username=motio;Password=$POSTGRES_PASSWORD"
export Jwt__SigningKey="$JWT_SIGNING_KEY"
export CarsXe__ApiKey="${CARSXE_API_KEY:-}"
export ASPNETCORE_ENVIRONMENT=Development
dotnet run --project backend/src/VehicleCare.Api --no-build -- --migrate
exec dotnet run --project backend/src/VehicleCare.Api --no-build -- --urls http://127.0.0.1:5080
