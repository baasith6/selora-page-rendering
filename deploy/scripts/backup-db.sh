#!/usr/bin/env bash
set -euo pipefail

SCRIPT_DIR="$(cd "$(dirname "${BASH_SOURCE[0]}")" && pwd)"
ROOT_DIR="$(cd "$SCRIPT_DIR/../.." && pwd)"
BACKUP_DIR="${BACKUP_DIR:-/var/backups/selora}"
TIMESTAMP="$(date +%Y%m%d_%H%M%S)"
FILENAME="selora_${TIMESTAMP}.sql.gz"

mkdir -p "$BACKUP_DIR"

docker exec selora-postgres pg_dump -U selora selora | gzip > "${BACKUP_DIR}/${FILENAME}"

find "$BACKUP_DIR" -name "selora_*.sql.gz" -mtime +14 -delete

echo "Backup saved: ${BACKUP_DIR}/${FILENAME}"
