#!/usr/bin/env bash

# Runs the repository's own quality checks locally: code style, unnecessary
# usings, the solution build and the repository contract. Fast mode is
# deliberately offline and requires existing restore assets; full mode adds
# the restore, README compilation, and migration-model verification.

set -euo pipefail

repo_root="$(cd "$(dirname "${BASH_SOURCE[0]}")/../.." && pwd)"
solution="${repo_root}/Doka.EntityFrameworkCore.MySql.slnx"
contract_assets="${repo_root}/artifacts/obj/Doka.EntityFrameworkCore.MySql.RepositoryContract/project.assets.json"
repository_contract_project="${repo_root}/eng/tools/Doka.EntityFrameworkCore.MySql.RepositoryContract/Doka.EntityFrameworkCore.MySql.RepositoryContract.csproj"
mode="full"

print_usage() {
    cat <<'EOF'
Usage:
  ./eng/quality-gates.sh
  ./eng/quality-gates.sh --fast

Modes:
  (no args)  Run the complete local quality gate, including restore, README
             snippet compilation, and migration-model verification.
  --fast     Run deterministic no-network commit checks. Existing restore
             assets are required.
EOF
}

if (( $# > 1 )); then
    print_usage >&2
    exit 2
fi

if (( $# == 1 )); then
    if [[ "$1" != "--fast" ]]; then
        echo "Unknown option '$1'." >&2
        print_usage >&2
        exit 2
    fi

    mode="fast"
fi

"${repo_root}/eng/common/verify-dotnet.sh"

if [[ "${mode}" == "full" ]]; then
    echo "Restoring the repository solution..."
    dotnet restore "${solution}" --tl:off
elif [[ ! -f "${contract_assets}" ]]; then
    # Commit hooks must never hydrate dependencies or contact package feeds.
    echo "Fast quality gates require existing restore assets." >&2
    echo "Run 'dotnet restore Doka.EntityFrameworkCore.MySql.slnx --tl:off' first." >&2
    exit 1
fi

echo "Verifying warning-level code style..."
# Rider/ReSharper is the repository formatter and honors the overlay rules in
# .editorconfig. Roslyn cannot represent every one of those layouts, so this
# gate verifies actionable style diagnostics without rewriting valid spacing.
dotnet format "${solution}" style \
    --severity warn \
    --verify-no-changes \
    --no-restore

echo "Verifying unnecessary usings..."
dotnet format "${solution}" style \
    --diagnostics IDE0005 \
    --severity hidden \
    --verify-no-changes \
    --no-restore

echo "Building the complete repository solution..."
dotnet build "${solution}" \
    --configuration Release \
    --no-restore \
    --tl:off \
    -m:1

echo "Validating repository contracts..."
dotnet run \
    --project "${repository_contract_project}" \
    --configuration Release \
    --no-build \
    --no-restore \
    -- \
    --root "${repo_root}"

if [[ "${mode}" == "fast" ]]; then
    echo "Fast quality gates passed."
    exit 0
fi

# Compile owned README snippets against the current project so public API and
# documentation changes cannot drift independently.
bash "${repo_root}/eng/quality/check-readme-snippets.sh"
"${repo_root}/eng/quality/check-migration-model.sh"

echo "Full quality gates passed."
