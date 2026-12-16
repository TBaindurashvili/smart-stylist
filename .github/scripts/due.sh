#!/usr/bin/env bash
# Prints "true" when a scheduled job is due: its last real run (the job ran, not skipped) started more than
# <hours> ago, or it never ran. GitHub starts scheduled runs late or drops them, so the workflows are scheduled
# several times a day and this check keeps only the runs that are due.
# Usage: due.sh <workflow file> <job name> <hours>. Needs GH_TOKEN with actions: read.
set -euo pipefail
workflow="$1" job="$2" hours="$3"
since=$(date -u -d "-$hours hours" +%s)

runs=$(gh api "repos/$GITHUB_REPOSITORY/actions/workflows/$workflow/runs?status=completed&per_page=20" \
  --jq ".workflow_runs[] | select(.id != $GITHUB_RUN_ID) | \"\(.id) \(.run_started_at)\"")
while read -r id started; do
  [ -z "$id" ] && continue
  ran=$(gh api "repos/$GITHUB_REPOSITORY/actions/runs/$id/jobs" \
    --jq "[.jobs[] | select(.name == \"$job\" and .conclusion != \"skipped\")] | length")
  if [ "$ran" -gt 0 ]; then
    if [ "$(date -u -d "$started" +%s)" -gt "$since" ]; then
      echo "Last $job run started $started, under $hours hours ago: not due." >&2
      echo false
    else
      echo "Last $job run started $started: due." >&2
      echo true
    fi
    exit 0
  fi
done <<< "$runs"
echo "No earlier $job run found: due." >&2
echo true
