#!/usr/bin/env bash
set -euo pipefail
cd "$(git rev-parse --show-toplevel)"

out=security/s12/evidence/${1:?usage: run-dast.sh before or after}
base=http://127.0.0.1:8080
dc=(docker compose -f docker-compose.yml -f security/s12/compose.zap.yaml)

test -f .env || { echo ".env is missing, see PROJECT.md section 10"; exit 1; }
tree_status=$(git status --porcelain | grep -v .DS_Store || true)
mkdir -p "$out"
rm -f "$out"/*.json "$out"/*.txt

"${dc[@]}" up -d --build db api
for i in $(seq 1 60); do
  curl -fs -o /dev/null "$base/swagger/v1/swagger.json" && break
  sleep 2
done

user="dast-$(date +%s)"
pass=$(openssl rand -hex 16)
token=$(curl -fs -X POST "$base/api/auth/register" -H "Content-Type: application/json" \
  -d "{\"username\":\"$user\",\"password\":\"$pass\"}" | sed -E 's/.*"token":"([^"]+)".*/\1/')
printf 'dast test file\n' > /tmp/dast-file.txt
file_id=$(curl -fs -X POST "$base/api/files" -H "Authorization: Bearer $token" \
  -F "file=@/tmp/dast-file.txt" | sed -E 's/.*"id":"([^"]+)".*/\1/')

{
  for p in /api/files/mine /api/files/shared-with-me "/api/files/$file_id/content" "/api/files/$file_id/recipients"; do
    echo "GET $p anonymous: $(curl -s -o /dev/null -w '%{http_code}' "$base$p")"
    echo "GET $p bearer: $(curl -s -o /dev/null -w '%{http_code}' -H "Authorization: Bearer $token" "$base$p")"
  done
  echo
  echo "Response headers, GET /api/files/mine with bearer:"
  curl -s -D - -o /dev/null -H "Authorization: Bearer $token" "$base/api/files/mine"
  echo "Response headers, GET /api/files/mine anonymous:"
  curl -s -D - -o /dev/null "$base/api/files/mine"
} > "$out/manual.txt"

export FILE_ID="$file_id" DAST_TOKEN="$token" STAGE="$1"
set +e
"${dc[@]}" --profile scan run --rm zap-anon > "$out/zap-anon.log.txt" 2>&1
anon_exit=$?
"${dc[@]}" --profile scan run --rm zap-auth > "$out/zap-auth.log.txt" 2>&1
auth_exit=$?
set -e

zap_image=${ZAP_IMAGE:-zaproxy/zap-stable}
{
  echo "run_date=$(date -u +%Y-%m-%dT%H:%M:%SZ)"
  echo "commit=$(git rev-parse HEAD)"
  echo "tree_before_run=${tree_status:-clean}"
  echo "api_image_id=$(docker image inspect tempshare-api:local --format '{{.Id}}')"
  echo "zap_image=$(docker image inspect "$zap_image" --format '{{index .RepoDigests 0}}')"
  echo "target=http://api:8080 (internal network dast), host port 127.0.0.1:8080"
  echo "test_user=$user (registered for this run)"
  echo "zap_anon_exit=$anon_exit"
  echo "zap_auth_exit=$auth_exit"
  echo
  (cd "$out" && shasum -a 256 anon.json auth.json manual.txt 2>/dev/null)
} > "$out/run-info.txt"

cat "$out/manual.txt" "$out/run-info.txt"
