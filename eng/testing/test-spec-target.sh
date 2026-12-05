#!/usr/bin/env bash

# Executes one complete branch-owned specification partition and reconciles its TRX.
# The shared workflow and local matrix use this same command, including coverage.

set -euo pipefail

repo_root="$(cd "$(dirname "${BASH_SOURCE[0]}")/../.." && pwd)"
if [[ "$#" -ne 2 ]]; then
    echo "Usage: $0 <supported-target> <results-directory>" >&2
    exit 2
fi

target="$1"
results_directory="$2"
case "${target}" in
    mysql84 | mysql97 | mariadb1011 | mariadb114 | mariadb118 | mariadb123) ;;
    *) echo "Unsupported specification target '${target}'." >&2; exit 2 ;;
esac

if [[ "${results_directory}" != /* ]]; then
    results_directory="${repo_root}/${results_directory}"
fi

mkdir -p "${results_directory}"
export DOKA_SPEC_TEST_TARGET="${target}"
export DOKA_TEST_DATABASE_EVIDENCE_FILE="${results_directory}/test-database-evidence.json"
project="${repo_root}/tests/Doka.EntityFrameworkCore.MySql.Functional.Tests/Doka.EntityFrameworkCore.MySql.Functional.Tests.csproj"

if [[ "${target}" == "mysql84" ]]; then
    bash "${repo_root}/eng/testing/check-spec-contract.sh"

    dotnet test --project "${project}" --configuration Release --no-build --no-restore --tl:off \
        --filter "FullyQualifiedName~SpecDispositionContractTests"
fi

# WHY: Reserve a new prefix in this evidence directory; stale reports cannot satisfy this invocation.
coverage_run_prefix="$(mktemp "${results_directory}/spec-${target}-XXXXXXXX")"
coverage_run_prefix="${coverage_run_prefix##*/}"
dotnet test --project "${project}" --configuration Release --no-build --no-restore --tl:off \
    --filter "FullyQualifiedName~Doka.EntityFrameworkCore.MySql.Functional.Tests.Specification.|Category=Spec|Category=Live" \
    --coverlet --coverlet-output-format cobertura --coverlet-file-prefix "${coverage_run_prefix}" \
    --results-directory "${results_directory}" \
    --report-xunit-trx --report-xunit-trx-filename spec-tests.trx

# WHY: The exit code of the test process is not complete conformance proof;
# the TRX outcomes must match the expected specification outcomes of the target.
dotnet run \
    --project "${repo_root}/eng/tools/Doka.EntityFrameworkCore.MySql.SpecificationContract/Doka.EntityFrameworkCore.MySql.SpecificationContract.csproj" \
    --configuration Release \
    --no-build \
    -- \
    trx \
    --root "${repo_root}" \
    --trx "${results_directory}" \
    --target "${target}"
