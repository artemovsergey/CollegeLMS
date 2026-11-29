#!/usr/bin/env bash
# Собирает локальный .env из приватного репозитория secrets (Linux-аналог
# scripts/dsh/sync-secrets.ps1). Источники по возрастанию приоритета:
#   1. secrets/.env            — общие секреты;
#   2. secrets/collegelms.env  — переменные проекта CollegeLMS.
#
# Значения никогда не печатаются — только имена ключей и счётчики.
# Ключи, которых нет в secrets, сохраняются как есть.
#
# Режимы:
#   project (по умолчанию) — синхронизируются только ключи из .env.example и
#       ключи, уже присутствующие в .env. Инфраструктурные секреты
#       (VPS, Telegram, VPN, GIT_SCC и т. п.) в файл не попадают.
#   all — как sync-secrets.ps1: в .env попадают все ключи из secrets.
#
# Примеры:
#   scripts/dsh/sync-secrets.sh                  # обновить ./.env
#   scripts/dsh/sync-secrets.sh --all            # полный merge
#   scripts/dsh/sync-secrets.sh --no-pull        # без git pull в secrets
#   scripts/dsh/sync-secrets.sh --target /tmp/.env --project
set -uo pipefail

SECRETS_DIR="${SECRETS_DIR:-$HOME/.secrets}"
TARGET="$(pwd)/.env"
EXAMPLES="$(pwd)/.env.example"
MODE="project"
PULL=1

usage() {
  sed -n '2,20p' "$0" | sed 's/^# \{0,1\}//'
}

while [ $# -gt 0 ]; do
  case "$1" in
    --all) MODE="all" ;;
    --project) MODE="project" ;;
    --no-pull) PULL=0 ;;
    --target) TARGET="${2:?--target требует путь}"; shift ;;
    --secrets-dir) SECRETS_DIR="${2:?--secrets-dir требует путь}"; shift ;;
    --examples) EXAMPLES="${2:?--examples требует путь}"; shift ;;
    -h | --help) usage; exit 0 ;;
    *) echo "Неизвестный аргумент: $1" >&2; usage >&2; exit 2 ;;
  esac
  shift
done

die() {
  printf 'sync-secrets: %s\n' "$*" >&2
  exit 1
}

[ -r "$SECRETS_DIR/.env" ] || die "не найден $SECRETS_DIR/.env — склонируйте artemovsergey/secrets или укажите --secrets-dir"
[ -r "$SECRETS_DIR/collegelms.env" ] || die "не найден $SECRETS_DIR/collegelms.env"

if [ "$PULL" = 1 ] && git -C "$SECRETS_DIR" rev-parse --git-dir >/dev/null 2>&1; then
  if ! git -C "$SECRETS_DIR" pull --ff-only --quiet 2>/dev/null; then
    printf 'sync-secrets: не удалось обновить %s — использую локальную копию\n' "$SECRETS_DIR" >&2
  fi
fi

work="$(mktemp -d)" || die "не удалось создать временный каталог"
trap 'rm -rf "$work"' EXIT

# Последнее вхождение ключа побеждает: collegelms.env перекрывает общий .env.
awk -F= '/^[A-Za-z_][A-Za-z0-9_]*=/ {line[$1] = $0}
         END {for (k in line) print line[k]}' \
  "$SECRETS_DIR/.env" "$SECRETS_DIR/collegelms.env" >"$work/merged"

# Порядок добавления новых ключей: сначала .env.example, затем остальные
# (в режиме all) в порядке файла merged.
: >"$work/order"
if [ -r "$EXAMPLES" ]; then
  awk -F= '/^[A-Za-z_][A-Za-z0-9_]*=/ {print $1}' "$EXAMPLES" >>"$work/order"
fi
if [ "$MODE" = "all" ]; then
  awk -F= '{print $1}' "$work/merged" >>"$work/order"
fi

: >"$work/current"
if [ -r "$TARGET" ]; then
  awk -F= '/^[A-Za-z_][A-Za-z0-9_]*=/ {print $1}' "$TARGET" >"$work/current"
fi

# Область синхронизации: ключи .env.example + ключи, уже лежащие в .env.
if [ "$MODE" = "project" ]; then
  cat "$work/current" >>"$work/order"
fi
sort -u "$work/order" >"$work/scope"

[ -s "$TARGET" ] || : >"$TARGET"

awk -v merged="$work/merged" -v scope="$work/scope" -v order="$work/order" '
  BEGIN {
    while ((getline line < merged) > 0) {
      eq = index(line, "="); if (eq > 1) value[substr(line, 1, eq - 1)] = line
    }
    close(merged)
    while ((getline key < scope) > 0) insync[key] = 1
    close(scope)
    while ((getline key < order) > 0) { if (key != "" && !(key in ordered)) { ordered[key] = 1; keys[++n] = key } }
    close(order)
  }
  {
    if (match($0, /^[A-Za-z_][A-Za-z0-9_]*=/)) {
      key = substr($0, 1, RLENGTH - 1)
      if (key in value && (key in insync)) { print value[key]; seen[key] = 1; updated++; next }
      seen[key] = 1
    }
    print
  }
  END {
    for (i = 1; i <= n; i++) {
      key = keys[i]
      if (!(key in seen) && (key in value) && (key in insync)) {
        print value[key]; seen[key] = 1; added++
      }
    }
    printf "%d %d %d\n", updated + 0, added + 0, length(value) > "/dev/stderr"
  }
' "$TARGET" >"$work/new" 2>"$work/stats"

read -r updated added total <"$work/stats" || true

mv -f "$work/new" "$TARGET"
chmod 600 "$TARGET" 2>/dev/null || true

printf 'sync-secrets: ключей в secrets %s, обновлено %s, добавлено %s\n' \
  "${total:-0}" "${updated:-0}" "${added:-0}"
printf 'sync-secrets: файл %s (режим %s)\n' "$TARGET" "$MODE"
