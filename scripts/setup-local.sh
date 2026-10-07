#!/bin/sh
set -eu
cd "$(dirname "$0")/.."
if [ ! -f .env ]; then
  umask 077
  printf 'POSTGRES_PASSWORD=%s\nJWT_SIGNING_KEY=%s\nCARSXE_API_KEY=\n' "$(openssl rand -hex 24)" "$(openssl rand -hex 48)" > .env
  echo 'Created .env with development-only credentials.'
else
  echo 'Existing .env preserved.'
fi
