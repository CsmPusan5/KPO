#!/usr/bin/env bash
set -euo pipefail

BASE=http://localhost:8080

echo "== 1. Health (все 5 контейнеров) =="
docker compose ps --format 'table {{.Service}}\t{{.Status}}' | tee /dev/stderr
docker compose ps | grep -v "healthy" | grep -v "STATUS" | \
  { read -r line && echo "UNHEALTHY: $line"; exit 1; } || true

curl -sf $BASE/health > /dev/null && echo "gateway: OK"

echo "== 2. OpenAPI =="
PATHS=$(curl -s $BASE/openapi/v1.json | jq -r '.paths | keys | length')
[ "$PATHS" -ge 6 ] && echo "openapi: $PATHS paths"

echo "== 3. Create assignment =="
ASSIGNMENT_ID=$(curl -s -X POST $BASE/api/assignments \
  -H "Content-Type: application/json" \
  -d "{\"code\":\"HW-$(date +%s)\",\"title\":\"e2e\"}" | jq -r .id)
echo "assignmentId=$ASSIGNMENT_ID"

echo "== 4. Submit — happy path =="
echo "def solve(): pass" > /tmp/e2e.py
SUBMISSION=$(curl -s -X POST $BASE/api/submissions \
  -F "file=@/tmp/e2e.py;type=text/x-python" \
  -F "assignment_id=$ASSIGNMENT_ID" \
  -F "student_id=b22-501-01" \
  -F "student_name=Иванов Иван")
echo "$SUBMISSION" | jq .

SUBMISSION_ID=$(echo "$SUBMISSION" | jq -r .submissionId)
ARTIFACT_ID=$(echo "$SUBMISSION" | jq -r .artifactId)
REPORT_ID=$(echo "$SUBMISSION" | jq -r .reportId)
IS_OK=$(echo "$SUBMISSION" | jq -r .isSuccessful)

[ -n "$SUBMISSION_ID" ] && [ -n "$REPORT_ID" ] && [ "$IS_OK" = "true" ] \
  && echo "submit: OK (isSuccessful=$IS_OK)" \
  || { echo "submit: FAIL"; exit 1; }

echo "== 5. Download артефакт байт-в-байт =="
rm -f e2e.py
curl -sSfJO $BASE/api/artifacts/$ARTIFACT_ID/download
if ! diff -q /tmp/e2e.py ./e2e.py; then
  echo "download: FAIL"
  ls -la /tmp/e2e.py ./e2e.py
  echo "--- /tmp/e2e.py ---"; xxd /tmp/e2e.py | head
  echo "--- ./e2e.py ---";     xxd ./e2e.py | head
  exit 1
fi
echo "download: OK"

echo "== 6. Get submission details =="
curl -sf $BASE/api/submissions/$SUBMISSION_ID | jq '{studentName, isSuccessful, checks: (.checks | length)}'

echo "== 7. Summary для преподавателя =="
SUMMARY=$(curl -sf $BASE/api/assignments/$ASSIGNMENT_ID/summary)
echo "$SUMMARY" | jq '{totalCount, passedCount, failedCount, analysisAvailable}'
PASSED=$(echo "$SUMMARY" | jq -r .passedCount)
[ "$PASSED" -ge 1 ] && echo "summary: OK" || { echo "summary: FAIL"; exit 1; }

echo "== 8. Analysis упал → partial success =="
docker compose stop file-analysis-service
SUB2=$(curl -s -X POST $BASE/api/submissions \
  -F "file=@/tmp/e2e.py" \
  -F "assignment_id=$ASSIGNMENT_ID" \
  -F "student_id=b22-502-02" \
  -F "student_name=Петров")
ERR=$(echo "$SUB2" | jq -r .analysisError)
[ "$ERR" != "null" ] && echo "partial: OK ($ERR)" || { echo "partial: FAIL"; exit 1; }
docker compose start file-analysis-service
sleep 15

echo "== 9. Store упал → 502 =="
docker compose stop file-storing-service
HTTP=$(curl -s -o /dev/null -w "%{http_code}" -X POST $BASE/api/submissions \
  -F "file=@/tmp/e2e.py" \
  -F "assignment_id=$ASSIGNMENT_ID" \
  -F "student_id=b22-503-03" -F "student_name=Сидоров")
[ "$HTTP" = "502" ] && echo "502: OK" || { echo "502: FAIL (got $HTTP)"; exit 1; }
docker compose start file-storing-service
sleep 15

echo ""
echo "════════════════════════════════════════════"
echo "  E2E: ALL OK"
echo "════════════════════════════════════════════"