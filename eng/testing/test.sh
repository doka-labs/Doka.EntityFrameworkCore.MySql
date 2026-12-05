#!/usr/bin/env bash

# Runs the specification contract checks and the unit and functional tests
# that need no database server.

set -euo pipefail

repo_root="$(cd "$(dirname "${BASH_SOURCE[0]}")/../.." && pwd)"
unit_test_project="${repo_root}/tests/Doka.EntityFrameworkCore.MySql.Tests/Doka.EntityFrameworkCore.MySql.Tests.csproj"
functional_test_project="${repo_root}/tests/Doka.EntityFrameworkCore.MySql.Functional.Tests/Doka.EntityFrameworkCore.MySql.Functional.Tests.csproj"

# Tolerating an unreachable feed suits an offline developer loop, where a warm
# package cache can still satisfy the graph. On a runner it would let a feed
# outage produce a silently different resolution, so CI restores strictly.
restore_options=(--tl:off --disable-parallel)
if [[ "${CI:-false}" != "true" ]]; then
    restore_options+=(--ignore-failed-sources)
fi

dotnet restore "${unit_test_project}" "${restore_options[@]}"
dotnet restore "${functional_test_project}" "${restore_options[@]}"

coverage_results_dir="${DOKA_COVERAGE_RESULTS_DIR:-${repo_root}/artifacts/coverage}"
mkdir -p "${coverage_results_dir}"

dotnet build "${unit_test_project}" --configuration Release --no-restore --tl:off -m:1
dotnet build "${functional_test_project}" --configuration Release --no-restore --tl:off -m:1
bash "${repo_root}/eng/testing/check-spec-contract.sh"

# WHY: The publication check is stricter than the contract check above: it
# also requires the official compliance assertion and zero provider debt.
dotnet run \
    --project "${repo_root}/eng/tools/Doka.EntityFrameworkCore.MySql.SpecificationContract/Doka.EntityFrameworkCore.MySql.SpecificationContract.csproj" \
    --configuration Release \
    --no-build \
    -- \
    publication \
    --root "${repo_root}" \
    --provider "${repo_root}/artifacts/bin/Doka.EntityFrameworkCore.MySql.Functional.Tests/release/Doka.EntityFrameworkCore.MySql.Functional.Tests.dll"

# WHY: Retain an atomically reserved artifact name so a later run cannot reuse an old report prefix.
unit_coverage_prefix="$(mktemp "${coverage_results_dir}/unit-XXXXXXXX")"
unit_coverage_prefix="${unit_coverage_prefix##*/}"
dotnet test --project "${unit_test_project}" --configuration Release --no-build --no-restore --tl:off \
    --coverlet \
    --coverlet-output-format cobertura \
    --coverlet-file-prefix "${unit_coverage_prefix}" \
    --results-directory "${coverage_results_dir}" \
    --report-xunit-trx \
    --report-xunit-trx-filename unit.trx

# Tests in the Specification namespace, external namespace adapters marked
# Category=Spec, and standalone Category=Live tests require a live MySQL or
# MariaDB target. The repository-test path excludes all three forms because it
# intentionally does not start Docker.
functional_coverage_prefix="$(mktemp "${coverage_results_dir}/functional-XXXXXXXX")"
functional_coverage_prefix="${functional_coverage_prefix##*/}"
dotnet test --project "${functional_test_project}" --configuration Release --no-build --no-restore --tl:off \
    --filter "FullyQualifiedName!~Doka.EntityFrameworkCore.MySql.Functional.Tests.Specification.&Category!=Spec&Category!=Live" \
    --coverlet \
    --coverlet-output-format cobertura \
    --coverlet-file-prefix "${functional_coverage_prefix}" \
    --results-directory "${coverage_results_dir}" \
    --report-xunit-trx \
    --report-xunit-trx-filename functional.trx
