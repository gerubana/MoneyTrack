#!/usr/bin/env bash
set -euo pipefail
umask 077
cd "$(dirname "$0")/.."
export MONEYTRACK_API_IMAGE="${1:?image reference required}"
[[ "$MONEYTRACK_API_IMAGE" =~ ^ghcr\.io/gerubana/moneytrack-api:[0-9a-f]{40}$ ]] || { echo 'Invalid release image'; exit 1; }
compose=(docker compose --project-name moneytrack-production --env-file .env.production -f compose.production.yaml)
"${compose[@]}" config --quiet
"${compose[@]}" pull api
"${compose[@]}" up -d --wait db
mkdir -p backups
backup="backups/$(date -u +%Y%m%dT%H%M%S)-${MONEYTRACK_API_IMAGE##*:}.sql.gz"
"${compose[@]}" exec -T db sh -c 'MYSQL_PWD="$MYSQL_ROOT_PASSWORD" mysqldump -u root --single-transaction --no-tablespaces "$MYSQL_DATABASE"' | gzip > "$backup.tmp"
mv "$backup.tmp" "$backup"
"${compose[@]}" up -d --wait
printf '%s\n' "$MONEYTRACK_API_IMAGE" > .deployed-image
"${compose[@]}" ps
