#!/usr/bin/env bash

# Materializes provider debt, validates that every EF Core specification
# disposition is classified, evidenced, and consistent with the built assembly,
# and then compares every provider specification test with the exact per-engine
# discovery contract. The structural namespace remains the primary boundary;
# Category=Spec includes EF Core adapters that must share an upstream namespace
# for runtime compilation.

set -euo pipefail

repo_root="$(cd "$(dirname "${BASH_SOURCE[0]}")/../.." && pwd)"
functional_test_project="${repo_root}/tests/Doka.EntityFrameworkCore.MySql.Functional.Tests/Doka.EntityFrameworkCore.MySql.Functional.Tests.csproj"
contract_project="${repo_root}/eng/tools/Doka.EntityFrameworkCore.MySql.SpecificationContract/Doka.EntityFrameworkCore.MySql.SpecificationContract.csproj"
provider_assembly="${repo_root}/artifacts/bin/Doka.EntityFrameworkCore.MySql.Functional.Tests/release/Doka.EntityFrameworkCore.MySql.Functional.Tests.dll"
debt_output="${DOKA_SPEC_DEBT_OUTPUT:-${repo_root}/artifacts/specification/provider-debt.json}"

if [[ ! -f "${provider_assembly}" ]]; then
    echo "Functional-test assembly not found at '${provider_assembly}'." >&2
    echo "Build the Release functional-test project before validating the specification contract." >&2
    exit 2
fi

dotnet run \
    --project "${contract_project}" \
    --configuration Release \
    --no-build \
    -- \
    debt \
    --root "${repo_root}" \
    --provider "${provider_assembly}" \
    --output "${debt_output}"

dotnet run \
    --project "${contract_project}" \
    --configuration Release \
    --no-build \
    -- \
    validate \
    --root "${repo_root}" \
    --provider "${provider_assembly}"

discovery_targets=(
    "mysql84"
    "mysql97"
    "mariadb1011"
    "mariadb114"
    "mariadb118"
    "mariadb123"
)
discovery_directory="$(mktemp -d "${TMPDIR:-/tmp}/doka-spec-discovery.XXXXXX")"

cleanup() {
    rm -rf "${discovery_directory}"
}
trap cleanup EXIT

for discovery_target in "${discovery_targets[@]}"; do
    discovery_output="${discovery_directory}/${discovery_target}.txt"
    all_specification_output="${discovery_directory}/${discovery_target}-all.txt"

    if ! DOKA_SPEC_TEST_TARGET="${discovery_target}" dotnet test "${functional_test_project}" \
        --configuration Release --no-build --no-restore --tl:off \
        --filter "Category=Spec" \
        --list-tests \
        --logger "console;verbosity=normal" > "${discovery_output}" 2>&1; then
        cat "${discovery_output}" >&2
        echo "Specification test discovery failed for ${discovery_target}." >&2
        exit 1
    fi

    if ! DOKA_SPEC_TEST_TARGET="${discovery_target}" dotnet test "${functional_test_project}" \
        --configuration Release --no-build --no-restore --tl:off \
        --filter "FullyQualifiedName~Doka.EntityFrameworkCore.MySql.Functional.Tests.Specification." \
        --list-tests \
        --logger "console;verbosity=normal" > "${all_specification_output}" 2>&1; then
        cat "${all_specification_output}" >&2
        echo "Unfiltered specification test discovery failed for ${discovery_target}." >&2
        exit 1
    fi

    # WHY: The specification run selects by Category=Spec; a test of the
    # specification namespace without that category would never run.
    dotnet run \
        --project "${contract_project}" \
        --configuration Release \
        --no-build \
        -- \
        classification-validate \
        --all "${all_specification_output}" \
        --classified "${discovery_output}"

    dotnet run \
        --project "${contract_project}" \
        --configuration Release \
        --no-build \
        -- \
        discovery-validate \
        --root "${repo_root}" \
        --actual "${discovery_output}" \
        --target "${discovery_target}"
done

echo "Specification discovery matches every exact target contract."
