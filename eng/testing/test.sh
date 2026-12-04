#!/usr/bin/env bash

# Runs deterministic engineering, unit, and non-live functional tests. Restore
# is conditional so an offline developer loop reuses valid assets while a fresh
# checkout can still hydrate every referenced test graph.

set -euo pipefail

repo_root="$(cd "$(dirname "${BASH_SOURCE[0]}")/../.." && pwd)"
unit_test_project="${repo_root}/tests/Doka.EntityFrameworkCore.MySql.Tests/Doka.EntityFrameworkCore.MySql.Tests.csproj"
functional_test_project="${repo_root}/tests/Doka.EntityFrameworkCore.MySql.Functional.Tests/Doka.EntityFrameworkCore.MySql.Functional.Tests.csproj"
restore_projects=(
    "Doka.EntityFrameworkCore.MySql.Tests"
    "Doka.EntityFrameworkCore.MySql.Functional.Tests"
    "Doka.EntityFrameworkCore.MySql"
    "Doka.EntityFrameworkCore.MySql.NetTopologySuite"
    "Doka.Caching.MySql"
    "Doka.EntityFrameworkCore.MySql.AdrValidator"
    "Doka.EntityFrameworkCore.MySql.SpecificationContract"
    "Doka.EntityFrameworkCore.MySql.TestUtilities"
    "SpecificationAdapters"
)

"${repo_root}/eng/common/verify-dotnet.sh"
"${repo_root}/eng/quality/validate-adrs.sh"
restore_required=0
# NuGet writes the resolved graph and the MSBuild imports as one restore unit.
# Checking only project.assets.json can accept a partial obj tree in which
# buildTransitive targets, including PublicApiAnalyzers, are silently absent.
for project_name in "${restore_projects[@]}"; do
    project_obj="${repo_root}/artifacts/obj/${project_name}"
    required_restore_artifacts=(
        "${project_obj}/project.assets.json"
        "${project_obj}/${project_name}.csproj.nuget.g.props"
        "${project_obj}/${project_name}.csproj.nuget.g.targets"
    )

    for restore_artifact in "${required_restore_artifacts[@]}"; do
        if [[ -f "${restore_artifact}" ]]; then
            continue
        fi

        restore_required=1
        break
    done

    if [[ "${restore_required}" -eq 1 ]]; then
        break
    fi
done

if [[ "${restore_required}" -eq 1 ]]; then
    # Tolerating an unreachable feed suits an offline developer loop, where a
    # warm package cache can still satisfy the graph. On a runner it would let
    # a feed outage produce a silently different resolution, so CI restores
    # strictly and fails on the outage instead.
    restore_options=(--tl:off --disable-parallel)
    if [[ "${CI:-false}" != "true" ]]; then
        restore_options+=(--ignore-failed-sources)
    fi

    dotnet restore "${unit_test_project}" "${restore_options[@]}"
    dotnet restore "${functional_test_project}" "${restore_options[@]}"
fi

coverage_results_dir="${DOKA_COVERAGE_RESULTS_DIR:-${repo_root}/artifacts/coverage}"
mkdir -p "${coverage_results_dir}"

dotnet build "${unit_test_project}" --configuration Release --no-restore --tl:off -m:1
dotnet build "${functional_test_project}" --configuration Release --no-restore --tl:off -m:1
bash "${repo_root}/eng/testing/check-spec-contract.sh"
bash "${repo_root}/eng/testing/check-spec-discovery.sh"
# This release boundary deliberately rebuilds into an isolated output tree.
# Running it here prevents local build residue from hiding a clean-runner RC
# failure and moves the failure before merge instead of after expensive gates.
bash "${repo_root}/eng/release/check-publication-readiness.sh" \
    --ef-core-version "${DOKA_PUBLICATION_EF_CORE_VERSION:-11.0.0}" \
    --mysqlconnector-version "${DOKA_PUBLICATION_MYSQLCONNECTOR_VERSION:-2.6.1}"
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
bash "${repo_root}/eng/quality/check-coverage-threshold.sh" --modules \
    "${coverage_results_dir}" "${unit_coverage_prefix}" \
    Doka.EntityFrameworkCore.MySql Doka.EntityFrameworkCore.MySql.NetTopologySuite Doka.Caching.MySql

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
bash "${repo_root}/eng/quality/check-coverage-threshold.sh" --modules \
    "${coverage_results_dir}" "${functional_coverage_prefix}" \
    Doka.EntityFrameworkCore.MySql Doka.EntityFrameworkCore.MySql.NetTopologySuite
