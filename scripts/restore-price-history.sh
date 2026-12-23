#!/usr/bin/env bash
# Restores the collected price history (price-db release, catalog.dump) into a NEW local database,
# smart_stylist_restored. Wardrobe and picks data is copied from your own data (see --recreate).
#
# Usage, from the repo root in Git Bash:
#   scripts/restore-price-history.sh [--recreate] [--dump PATH] [--backup-dir DIR]
#
# Steps:
#   1. Back up smart_stylist (and smart_stylist_restored when it exists) to --backup-dir, outside the repo.
#   2. Get catalog.dump from the price-db release (or --dump PATH) and check it.
#   3. Build smart_stylist_restoring from the dump and run the Worker "migrate" command on it.
#   4. Copy wardrobe and picks data (not migration history), remap ProductId by shop and URL,
#      reset id sequences and check the copy.
#   5. Rename smart_stylist_restoring to smart_stylist_restored. The database it replaces is kept as
#      smart_stylist_previous until the next successful run.
#
# smart_stylist is only read. The script only creates, renames or drops smart_stylist_restoring,
# smart_stylist_restored and smart_stylist_previous.
# Without --recreate it stops when smart_stylist_restored exists.
# With --recreate, wardrobe and picks data come from smart_stylist_restored (backed up first),
# so changes made there are kept.
#
# Requires: docker (postgres container: docker compose up -d postgres), gh (logged in, unless --dump),
# dotnet SDK. Honours POSTGRES_PORT and POSTGRES_PASSWORD (defaults 5432 and stylist from docker-compose.yml).
#
# Run the apps on the restored data:
#   ConnectionStrings__Postgres="Host=127.0.0.1;Port=5432;Database=smart_stylist_restored;Username=stylist;Password=stylist" dotnet run --project src/SmartStylist.Web
#   ConnectionStrings__Postgres="..same..." dotnet run --project src/SmartStylist.Worker -- <command>

set -Eeuo pipefail
# Git Bash would rewrite arguments such as /tmp/... before passing them to docker.exe.
export MSYS_NO_PATHCONV=1

DB_USER=stylist
DB_SOURCE=smart_stylist
DB_BUILD=smart_stylist_restoring
DB_RESTORED=smart_stylist_restored
DB_PREVIOUS=smart_stylist_previous
DATA_TABLES="wardrobe.style_profiles wardrobe.owned_items wardrobe.fit_entries picks.deal_reactions picks.sent_picks picks.subscribers"
HASHED_TABLES="wardrobe.style_profiles wardrobe.owned_items wardrobe.fit_entries picks.subscribers"
PORT="${POSTGRES_PORT:-5432}"
PASSWORD="${POSTGRES_PASSWORD:-stylist}"

RECREATE=0
DUMP_PATH=""
BACKUP_DIR="$HOME/smart-stylist-backups"
STEP="start"
CONTAINER=""

while [ $# -gt 0 ]; do
  case "$1" in
    --recreate) RECREATE=1; shift ;;
    --dump) DUMP_PATH="${2:?--dump needs a path}"; shift 2 ;;
    --backup-dir) BACKUP_DIR="${2:?--backup-dir needs a path}"; shift 2 ;;
    -h|--help) sed -n '2,24p' "$0"; exit 0 ;;
    *) echo "Unknown option: $1" >&2; exit 2 ;;
  esac
done

to_win() { if command -v cygpath >/dev/null 2>&1; then cygpath -m "$1"; else printf '%s' "$1"; fi; }
to_posix() { if command -v cygpath >/dev/null 2>&1; then cygpath -u "$1"; else printf '%s' "$1"; fi; }

step() { STEP="$1"; echo; echo "== $1"; }

on_error() {
  echo >&2
  echo "STOPPED at step: $STEP" >&2
  echo "$DB_RESTORED is only replaced by the final rename, so a failure before that leaves it unchanged. $DB_BUILD is kept for inspection and replaced on the next run." >&2
}

die() {
  echo "$*" >&2
  on_error
  exit 1
}

trap 'echo "Failed command: $BASH_COMMAND" >&2; on_error' ERR
cleanup() {
  if [ -n "$CONTAINER" ]; then
    docker exec "$CONTAINER" rm -f /tmp/catalog.dump >/dev/null 2>&1 || true
  fi
}
trap cleanup EXIT

q() { docker exec "$CONTAINER" psql -U "$DB_USER" -d "$1" -X -A -t -v ON_ERROR_STOP=1 -c "$2"; }
scalar() { q "$1" "$2"; }
count() { q "$1" "SELECT COUNT(*) FROM $2"; }
db_exists() { [ "$(q postgres "SELECT 1 FROM pg_database WHERE datname = '$1'")" = "1" ]; }

assert_own() {
  case "$1" in
    "$DB_BUILD"|"$DB_RESTORED"|"$DB_PREVIOUS") ;;
    *) die "Refusing to change database '$1'. The script only touches $DB_BUILD, $DB_RESTORED and $DB_PREVIOUS." ;;
  esac
}

drop_own() {
  assert_own "$1"
  q postgres "DROP DATABASE IF EXISTS $1 WITH (FORCE)" >/dev/null
}

backup_db() {
  local db="$1" name target
  step "Backing up $db"
  name="$db-$(date +%Y%m%d-%H%M%S).dump"
  docker exec "$CONTAINER" pg_dump -U "$DB_USER" -d "$db" -Fc -f "/tmp/$name"
  docker exec "$CONTAINER" pg_restore --list "/tmp/$name" >/dev/null
  target="$ABS_BACKUP/$name"
  docker cp "$CONTAINER:/tmp/$name" "$(to_win "$target")"
  docker exec "$CONTAINER" rm -f "/tmp/$name" >/dev/null
  [ -s "$target" ] || die "Backup of $db is missing or empty: $target"
  echo "Backup written: $target"
}

show_stats() {
  local db="$1" label="$2" v first last days products long profiles owned fit reactions sent
  v="$(q "$db" "SELECT COALESCE(MIN(observed_on)::text, '-'), COALESCE(MAX(observed_on)::text, '-'), COUNT(DISTINCT observed_on), (SELECT COUNT(*) FROM catalog.products), (SELECT COUNT(*) FROM (SELECT product_id FROM catalog.price_snapshots GROUP BY product_id HAVING COUNT(DISTINCT observed_on) >= 14) AS long_running), (SELECT COUNT(*) FROM wardrobe.style_profiles), (SELECT COUNT(*) FROM wardrobe.owned_items), (SELECT COUNT(*) FROM wardrobe.fit_entries), (SELECT COUNT(*) FROM picks.deal_reactions), (SELECT COUNT(*) FROM picks.sent_picks) FROM catalog.price_snapshots")"
  IFS='|' read -r first last days products long profiles owned fit reactions sent <<< "$v"
  echo "$label ($db)"
  echo "  first price day: $first   last price day: $last   days of prices: $days"
  echo "  products: $products   products with 14+ days: $long"
  echo "  profiles: $profiles   owned items: $owned   fit entries: $fit   reactions: $reactions   sent picks: $sent"
}

update_product_ids() {
  local table="$1" unmatched="$2" n
  q "$DB_BUILD" "CREATE TABLE restore_stage.$unmatched AS SELECT t.* FROM $table t WHERE NOT EXISTS (SELECT 1 FROM restore_stage.product_map m WHERE m.src_id = t.product_id)" >/dev/null
  q "$DB_BUILD" "DELETE FROM $table WHERE id IN (SELECT id FROM restore_stage.$unmatched)" >/dev/null
  q "$DB_BUILD" "UPDATE $table t SET product_id = m.dst_id FROM restore_stage.product_map m WHERE m.src_id = t.product_id" >/dev/null
  n="$(count "$DB_BUILD" "restore_stage.$unmatched")"
  echo "  $table : $n rows could not be matched and were not copied"
  if [ "$n" -gt 0 ]; then
    q "$DB_BUILD" "SELECT product_id, COUNT(*) FROM restore_stage.$unmatched GROUP BY product_id ORDER BY product_id" | sed 's/^/    unmatched product id (source): /'
  fi
}

# ---- Preflight -------------------------------------------------------------
cd "$(dirname "$0")/.."
REPO_ROOT="$(pwd)"

step "Checking tools and the postgres container"
for tool in docker gh dotnet; do
  command -v "$tool" >/dev/null 2>&1 || die "'$tool' is not on PATH."
done
CONTAINER="$(docker compose ps -q postgres)"
[ -n "$CONTAINER" ] || die "The postgres container is not found. Start it with: docker compose up -d postgres"
[ "$(docker inspect -f '{{.State.Running}}' "$CONTAINER")" = "true" ] || die "The postgres container is not running."
docker exec "$CONTAINER" pg_isready -U "$DB_USER" -d "$DB_SOURCE" >/dev/null
db_exists "$DB_SOURCE" || die "Database $DB_SOURCE does not exist."

RESTORED_EXISTS=0
if db_exists "$DB_RESTORED"; then RESTORED_EXISTS=1; fi
if [ "$RESTORED_EXISTS" = 1 ] && [ "$RECREATE" = 0 ]; then
  die "$DB_RESTORED already exists, so nothing was changed. Run with --recreate to rebuild it. Changes in it are backed up first."
fi

mkdir -p "$BACKUP_DIR/work"
ABS_BACKUP="$(cd "$BACKUP_DIR" && pwd)"
WORK="$ABS_BACKUP/work"
case "$ABS_BACKUP/" in
  "$REPO_ROOT"/*) die "BackupDir must be outside the repository: $ABS_BACKUP" ;;
esac

# ---- Dump ------------------------------------------------------------------
step "Getting catalog.dump"
if [ -n "$DUMP_PATH" ]; then
  DUMP_FILE="$(to_posix "$DUMP_PATH")"
else
  gh release download price-db --pattern catalog.dump --dir "$(to_win "$WORK")" --clobber
  DUMP_FILE="$WORK/catalog.dump"
fi
[ -f "$DUMP_FILE" ] || die "Dump not found: $DUMP_FILE"
[ -s "$DUMP_FILE" ] || die "Dump is empty: $DUMP_FILE"

step "Copying the dump into the container and checking it"
docker cp "$(to_win "$DUMP_FILE")" "$CONTAINER:/tmp/catalog.dump"
docker exec "$CONTAINER" pg_restore --list /tmp/catalog.dump >/dev/null

show_stats "$DB_SOURCE" "Before"
if [ "$RESTORED_EXISTS" = 1 ]; then show_stats "$DB_RESTORED" "Before"; fi

# ---- Backups ---------------------------------------------------------------
backup_db "$DB_SOURCE"
if [ "$RESTORED_EXISTS" = 1 ]; then backup_db "$DB_RESTORED"; fi

# ---- Build -----------------------------------------------------------------
step "Building $DB_BUILD from the dump"
drop_own "$DB_BUILD"
q postgres "CREATE DATABASE $DB_BUILD" >/dev/null
docker exec "$CONTAINER" pg_restore -U "$DB_USER" --no-owner --no-privileges --exit-on-error -d "$DB_BUILD" /tmp/catalog.dump

step "Running the Worker migrate command on the new database"
ConnectionStrings__Postgres="Host=127.0.0.1;Port=$PORT;Database=$DB_BUILD;Username=$DB_USER;Password=$PASSWORD" \
  dotnet run --project src/SmartStylist.Worker -- migrate

step "Checking that the data tables are empty before the copy"
for table in $DATA_TABLES; do
  rows="$(count "$DB_BUILD" "$table")"
  [ "$rows" = 0 ] || die "$table has $rows rows in $DB_BUILD after migrate. Stopping before the copy."
done

if [ "$RECREATE" = 1 ] && [ "$RESTORED_EXISTS" = 1 ]; then SOURCE="$DB_RESTORED"; else SOURCE="$DB_SOURCE"; fi
echo "Your wardrobe and picks data comes from: $SOURCE"

# ---- Schema check ----------------------------------------------------------
step "Comparing the schemas"
SIG_SQL="SELECT table_schema || '.' || table_name || '.' || column_name || '|' || data_type || '|' || is_nullable || '|' || (column_default IS NOT NULL)::text FROM information_schema.columns WHERE table_schema IN ('wardrobe', 'picks') AND table_name <> '__ef_migrations_history' ORDER BY 1"
q "$SOURCE" "$SIG_SQL" > "$WORK/source-columns.txt"
q "$DB_BUILD" "$SIG_SQL" > "$WORK/target-columns.txt"
[ -s "$WORK/source-columns.txt" ] || die "No wardrobe or picks columns found in $SOURCE."
if ! awk -F'|' '
  FILENAME == ARGV[1] { t[$1] = $0; next }
  {
    if (!($1 in t)) { print "source column has no column in the new database: " $1; bad = 1; next }
    split(t[$1], d, "|")
    if (d[2] != $2) { print "type differs: " $1 " (source " $2 ", new " d[2] ")"; bad = 1 }
    if ($3 == "YES" && d[3] == "NO") { print "nullable in source but NOT NULL in the new database: " $1; bad = 1 }
    s[$1] = 1
  }
  END {
    for (k in t) if (!(k in s)) {
      split(t[k], d, "|")
      if (d[3] == "NO" && d[4] == "false") { print "required column in the new database has no source value: " k; bad = 1 }
    }
    exit bad
  }' "$WORK/target-columns.txt" "$WORK/source-columns.txt"; then
  die "Schema mismatch, nothing was copied."
fi
echo "Schemas are compatible ($(wc -l < "$WORK/source-columns.txt" | tr -d ' ') source columns)."

# ---- Copy ------------------------------------------------------------------
step "Copying wardrobe and picks data (one transaction, no migration history)"
docker exec "$CONTAINER" bash -c "set -o pipefail; pg_dump -U $DB_USER -d $SOURCE --data-only --disable-triggers -n wardrobe -n picks -T wardrobe.__ef_migrations_history -T picks.__ef_migrations_history | psql -X -q -1 -v ON_ERROR_STOP=1 -U $DB_USER -d $DB_BUILD >/dev/null"

step "Matching products by shop and URL"
q "$DB_BUILD" "DROP SCHEMA IF EXISTS restore_stage CASCADE; CREATE SCHEMA restore_stage; CREATE TABLE restore_stage.src_products (id bigint, shop_key text, url text)" >/dev/null
docker exec "$CONTAINER" bash -c "set -o pipefail; psql -X -q -At -U $DB_USER -d $SOURCE -c 'COPY (SELECT p.id, s.key, p.url FROM catalog.products p JOIN catalog.shops s ON s.id = p.shop_id) TO STDOUT' | psql -X -q -v ON_ERROR_STOP=1 -U $DB_USER -d $DB_BUILD -c 'COPY restore_stage.src_products FROM STDIN'"
q "$DB_BUILD" "CREATE TABLE restore_stage.product_map AS WITH s AS (SELECT id, shop_key, url FROM restore_stage.src_products), b AS (SELECT p.id, sh.key AS shop_key, p.url FROM catalog.products p JOIN catalog.shops sh ON sh.id = p.shop_id), su AS (SELECT shop_key, url FROM s GROUP BY shop_key, url HAVING COUNT(*) = 1), bu AS (SELECT shop_key, url FROM b GROUP BY shop_key, url HAVING COUNT(*) = 1) SELECT s.id AS src_id, b.id AS dst_id FROM s JOIN su ON su.shop_key = s.shop_key AND su.url = s.url JOIN b ON b.shop_key = s.shop_key AND b.url = s.url JOIN bu ON bu.shop_key = b.shop_key AND bu.url = b.url" >/dev/null
echo "  products matched by shop and URL: $(count "$DB_BUILD" "restore_stage.product_map") of $(count "$DB_BUILD" "restore_stage.src_products")"
update_product_ids picks.deal_reactions unmatched_reactions
update_product_ids picks.sent_picks unmatched_sent_picks

step "Resetting id sequences"
for table in $DATA_TABLES; do
  q "$DB_BUILD" "SELECT setval(pg_get_serial_sequence('$table', 'id'), COALESCE((SELECT MAX(id) FROM $table), 0) + 1, false)" >/dev/null
done

step "Verifying the copy"
for table in $DATA_TABLES; do
  src="$(count "$SOURCE" "$table")"
  copied="$(count "$DB_BUILD" "$table")"
  unmatched=0
  case "$table" in
    picks.deal_reactions) unmatched="$(count "$DB_BUILD" restore_stage.unmatched_reactions)" ;;
    picks.sent_picks) unmatched="$(count "$DB_BUILD" restore_stage.unmatched_sent_picks)" ;;
  esac
  [ "$src" -eq $((copied + unmatched)) ] || die "Row count mismatch in $table: source $src, copied $copied, unmatched $unmatched."
  echo "  $table : source $src = copied $copied + unmatched $unmatched"
done
for table in $HASHED_TABLES; do
  cols="$(grep "^$table\." "$WORK/source-columns.txt" | cut -d'|' -f1 | sed "s/^$table\.//" | paste -sd, -)"
  hash_sql="SELECT md5(COALESCE(string_agg(ROW($cols)::text, chr(10) ORDER BY id), '')) FROM $table"
  [ "$(scalar "$SOURCE" "$hash_sql")" = "$(scalar "$DB_BUILD" "$hash_sql")" ] || die "Content of $table differs from $SOURCE."
  echo "  $table : content identical to $SOURCE"
done
q "$DB_BUILD" "DROP SCHEMA restore_stage CASCADE" >/dev/null

# ---- Switch ----------------------------------------------------------------
step "Switching to $DB_RESTORED"
for db in "$DB_BUILD" "$DB_RESTORED" "$DB_PREVIOUS"; do
  q postgres "SELECT pg_terminate_backend(pid) FROM pg_stat_activity WHERE datname = '$db' AND pid <> pg_backend_pid()" >/dev/null
done
if db_exists "$DB_PREVIOUS"; then drop_own "$DB_PREVIOUS"; fi
if [ "$RESTORED_EXISTS" = 1 ]; then q postgres "ALTER DATABASE $DB_RESTORED RENAME TO $DB_PREVIOUS" >/dev/null; fi
if ! q postgres "ALTER DATABASE $DB_BUILD RENAME TO $DB_RESTORED" >/dev/null; then
  if [ "$RESTORED_EXISTS" = 1 ]; then q postgres "ALTER DATABASE $DB_PREVIOUS RENAME TO $DB_RESTORED" >/dev/null; fi
  die "Renaming $DB_BUILD failed. $DB_RESTORED was put back."
fi

step "Result"
show_stats "$DB_SOURCE" "After (unchanged)"
show_stats "$DB_RESTORED" "After"
echo
echo "Done. The previous $DB_RESTORED is kept as $DB_PREVIOUS until the next successful run."
echo "Run the apps on the restored data:"
echo "  ConnectionStrings__Postgres=\"Host=127.0.0.1;Port=$PORT;Database=$DB_RESTORED;Username=$DB_USER;Password=$PASSWORD\" dotnet run --project src/SmartStylist.Web"
