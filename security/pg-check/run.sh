#!/usr/bin/env bash
set -euo pipefail
cd "$(dirname "$0")/../.."
api=http://localhost:8080
out=security/pg-check/result.txt
s=$(date +%s)

code() { curl -s -o /dev/null -w '%{http_code}' "$@"; }
at() { perl -MPOSIX -e "print strftime('%Y-%m-%dT%H:%M:%S', gmtime(time + $1))"; }
reg() {
  curl -s -X POST "$api/api/auth/register" -H 'Content-Type: application/json' \
    -d "{\"username\":\"$1$s\",\"password\":\"Passw0rd!\"}" | sed -E 's/.*"token":"([^"]+)".*/\1/'
}
grant() {
  code -X POST "$api/api/files/$file/permissions" -H "Authorization: Bearer $alice" \
    -H 'Content-Type: application/json' -d "{\"recipientUsername\":\"bob$s\",\"expiresAt\":\"$1\"}"
}
get() { code -H "Authorization: Bearer $1" "$api/api/files/$file/content"; }

until [ "$(code "$api/api/files/x")" != 000 ]; do sleep 2; done

alice=$(reg alice)
bob=$(reg bob)
carol=$(reg carol)
printf 'TempShare\n' > /tmp/pg-check.txt
file=$(curl -s -X POST "$api/api/files" -H "Authorization: Bearer $alice" -F "file=@/tmp/pg-check.txt" | sed -E 's/.*"id":"([^"]+)".*/\1/')

{
  echo "commit $(git rev-parse HEAD)"
  echo "image $(docker image inspect --format '{{.Id}}' tempshare-api:local)"
  echo "grant +00:00: $(grant "$(at 3600)+00:00")"
  echo "grant без зоны: $(grant "$(at 3600)")"
  echo "grant Z, срок 30 с: $(grant "$(at 30)Z")"
  echo "bob до срока: $(get "$bob")"
  echo "carol: $(get "$carol")"
  sleep 35
  echo "bob после срока: $(get "$bob")"
  echo "alice после срока: $(get "$alice")"
  echo "лог api: $(docker compose logs api 2>&1 | grep -o 'Kind=[A-Za-z]*' | sort -u | tr '\n' ' ')"
} | tee "$out"
