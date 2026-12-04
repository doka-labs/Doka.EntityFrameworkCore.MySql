#!/usr/bin/env bash

# Materializes provider debt and then validates that every EF Core specification
# disposition is classified, evidenced, and consistent with the built assembly.

set -euo pipefail

repo_root="$(cd "$(dirname "${BASH_SOURCE[0]}")/../.." && pwd)"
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
