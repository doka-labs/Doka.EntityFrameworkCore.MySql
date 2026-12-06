#!/usr/bin/env bash

# Runs the integration tests, including the samples, against one engine line
# with test-owned containers and requires every container to be removed.

set -euo pipefail

repo_root="$(cd "$(dirname "${BASH_SOURCE[0]}")/../.." && pwd)"
if [[ "$#" -ne 2 ]]; then
    echo "Usage: $0 <target> <results-directory>" >&2
    exit 2
fi

target="$1"
results_directory="$2"
case "${target}" in
    mysql80 | mysql84 | mysql97 | mariadb1011 | mariadb114 | mariadb118 | mariadb123) ;;
    *) echo "Unsupported integration target '${target}'." >&2; exit 2 ;;
esac

if [[ "${results_directory}" != /* ]]; then
    results_directory="${repo_root}/${results_directory}"
fi

mkdir -p "${results_directory}"
export DOKA_INTEGRATION_TARGETS="${target}"
export DOKA_TEST_DATABASE_EVIDENCE_FILE="${results_directory}/test-database-evidence.json"
rm -f "${DOKA_TEST_DATABASE_EVIDENCE_FILE}"
project="${repo_root}/tests/Doka.EntityFrameworkCore.MySql.Integration.Tests/Doka.EntityFrameworkCore.MySql.Integration.Tests.csproj"

test_arguments=(
    --project "${project}" --configuration Release --no-build --no-restore --tl:off
    --coverlet --coverlet-output-format cobertura
    --results-directory "${results_directory}"
    --report-xunit-trx --report-xunit-trx-filename integration.trx
)
if [[ -n "${DOKA_INTEGRATION_TEST_FILTER:-}" ]]; then
    test_arguments+=(--filter "${DOKA_INTEGRATION_TEST_FILTER}")
fi

# WHY: Reserve a new prefix in this directory; stale reports cannot satisfy this invocation.
coverage_run_prefix="$(mktemp "${results_directory}/integration-${target}-XXXXXXXX")"
dotnet test "${test_arguments[@]}" --coverlet-file-prefix "${coverage_run_prefix##*/}"

# WHY: A green test run does not show a container the fixture failed to remove.
jq -e --arg target "${target}" \
    '.lifecycleState == "cleanup-completed" and ([.targets[].targetId] == [$target])' \
    "${DOKA_TEST_DATABASE_EVIDENCE_FILE}" >/dev/null || {
    echo "The test database of ${target} was not reported as removed." >&2
    exit 1
}
