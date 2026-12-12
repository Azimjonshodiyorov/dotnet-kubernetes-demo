#!/bin/sh
# docker compose exec -T -u postgres postgres sh /scripts/pitr.sh backup
set -eu
umask 077
export PGUSER="$POSTGRES_USER" PGDATABASE="$POSTGRES_DB" PGPASSWORD="$POSTGRES_PASSWORD"
case "${1:-}" in
backup)
  dir=$(mktemp -d /archive/base/backup.XXXXXXXX)
  pg_basebackup -D "$dir" -X stream --checkpoint=fast
  pg_verifybackup "$dir"
  psql -XAt -v ON_ERROR_STOP=1 -c 'SELECT pg_switch_wal()' >/dev/null
  echo "Base: ${dir##*/}"
  ;;
restore)
  echo "$2" | grep -Ex 'backup\.[a-zA-Z0-9]{8}' >/dev/null
  case "$2" in *[!a-zA-Z0-9.]* ) exit 2;; esac
  case "$3" in *[!0-9TZ:+.-]* ) exit 2;; esac
  echo "$3" | grep -Ex '[0-9]{4}-[0-9]{2}-[0-9]{2}T[0-9]{2}:[0-9]{2}:[0-9]{2}(\.[0-9]+)?Z' >/dev/null
  base="/archive/base/$2"
  pg_verifybackup "$base"
  dst=$(mktemp -d /archive/base/restore.XXXXXXXX)
  echo "Restored directory: $dst"
  cp -a "$base/." "$dst/"
  cat >> "$dst/postgresql.auto.conf" <<EOF
restore_command = 'cp /archive/wal/%f %p'
recovery_target_time = '$(echo "$3" | sed "s/T/ /;s/Z/+00/")'
recovery_target_action = 'promote'
archive_mode = off
listen_addresses = ''
unix_socket_directories = '$dst'
port = 55432
EOF
  touch "$dst/recovery.signal"
  trap 'pg_ctl -D "$dst" -m fast -w stop || true' EXIT
  pg_ctl -D "$dst" -l "$dst/restore.log" -w -t 90 start || { tail "$dst/restore.log"; exit 1; }
  i=0
  until [ "$(psql -XAt -h "$dst" -p 55432 -c 'select pg_is_in_recovery()')" = f ]; do
    i=$((i+1))
    if [ "$i" -ge 90 ] || ! pg_ctl -D "$dst" status >/dev/null; then
      tail "$dst/restore.log"; exit 1
    fi
    sleep 1
  done
  psql -X -v ON_ERROR_STOP=1 -h "$dst" -p 55432 -c 'SELECT pg_is_in_recovery(), count(*) FROM schools'
  ;;
*) echo "Usage: backup | restore backup.ID YYYY-MM-DDTHH:MM:SSZ"; exit 2;;
esac
