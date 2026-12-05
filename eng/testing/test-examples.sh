#!/usr/bin/env bash

# Executes every database-backed example against the supported engine matrix.
# The runner owns an isolated Compose project, uses dynamically assigned host
# ports, reports every failed example, and removes its containers and volumes.

set -euo pipefail

export DOTNET_CLI_USE_MSBUILD_SERVER=0

repo_root="$(cd "$(dirname "${BASH_SOURCE[0]}")/../.." && pwd)"
compose_file="${repo_root}/docker/compose.yml"
repo_fingerprint="$(printf '%s' "${repo_root}" | cksum | awk '{print $1}')"
compose_project_name="doka-examples-${repo_fingerprint}-$$"
compose_command=(docker compose -p "${compose_project_name}" -f "${compose_file}")

example_projects=(
    "BulkOperations"
    "CharSetAndCollation"
    "CrudOperations"
    "DistributedCache"
    "DockerIntegration"
    "GeneratedColumns"
    "GettingStarted"
    "GuidFormats"
    "InheritancePatterns"
    "JsonColumns"
    "MultiTenancy"
    "PerformanceBestPractices"
    "Relationships"
    "SpatialQueries"
    "TemporalTablesAndCtes"
)
sentinel_database="doka_example_sentinel"

selected_targets=()
failed_runs=()
matrix_exit_code=0
cleanup_required=false

print_usage() {
    cat <<'EOF'
Usage:
  ./eng/testing/test-examples.sh

Environment:
  DOKA_EXAMPLE_TARGETS=mysql84,mysql97,mariadb1011,mariadb114,mariadb118,mariadb123

The default exercises all fifteen live-matrix examples against the complete
supported engine matrix. A subset is useful for local diagnosis; release
qualification always supplies the complete matrix explicitly.
EOF
}

require_command() {
    local command_name="$1"

    if ! command -v "${command_name}" >/dev/null 2>&1; then
        echo "Required command '${command_name}' is not available." >&2
        exit 1
    fi
}

configure_targets() {
    # Normalize the operator input once and reject duplicates before Docker
    # resources are created.
    local configured_targets="${DOKA_EXAMPLE_TARGETS:-mysql84,mysql97,mariadb1011,mariadb114,mariadb118,mariadb123}"
    local normalized_target
    local existing_target

    IFS=',' read -r -a raw_targets <<< "${configured_targets}"
    for raw_target in "${raw_targets[@]}"; do
        normalized_target="$(
            printf '%s' "${raw_target}" \
                | tr '[:upper:]' '[:lower:]' \
                | tr -d '[:space:]'
        )"

        if [[ -z "${normalized_target}" ]]; then
            continue
        fi

        case "${normalized_target}" in
            mysql84|mysql97|mariadb1011|mariadb114|mariadb118|mariadb123)
                ;;
            *)
                echo "Unsupported example target '${normalized_target}'." >&2
                echo "Accepted targets are mysql84, mysql97, mariadb1011, mariadb114, mariadb118, and mariadb123." >&2
                exit 1
                ;;
        esac

        for existing_target in "${selected_targets[@]:-}"; do
            if [[ "${existing_target}" == "${normalized_target}" ]]; then
                echo "Duplicate example target '${normalized_target}'." >&2
                exit 1
            fi
        done

        selected_targets+=("${normalized_target}")
    done

    if [[ "${#selected_targets[@]}" -eq 0 ]]; then
        echo "DOKA_EXAMPLE_TARGETS must select at least one supported target." >&2
        exit 1
    fi
}

build_examples() {
    # Build once per project before the matrix so runtime failures cannot be
    # confused with target-specific compilation behavior.
    local example_name
    local project

    for example_name in "${example_projects[@]}"; do
        project="${repo_root}/samples/${example_name}/${example_name}.csproj"
        echo "Building example ${example_name}..."
        dotnet restore "${project}" --tl:off || return $?
        dotnet build "${project}" \
            --configuration Release \
            --no-restore \
            --tl:off \
            -m:1 || return $?
    done
}

database_client() {
    local target="$1"

    case "${target}" in
        mysql84|mysql97)
            printf '%s\n' "mysql"
            ;;
        mariadb1011|mariadb114|mariadb118|mariadb123)
            printf '%s\n' "mariadb"
            ;;
        *)
            echo "Unsupported example target '${target}'." >&2
            return 1
            ;;
    esac
}

initialize_sentinel_catalog() {
    # The environment connection string intentionally names a non-example
    # catalog. A runnable example may reuse its endpoint and credentials, but
    # must replace this catalog before any EnsureDeleted call can execute.
    local target="$1"
    local container_id
    local client

    container_id="$("${compose_command[@]}" ps -q "${target}")"
    client="$(database_client "${target}")"

    docker exec \
        --env "MYSQL_PWD=root_password" \
        "${container_id}" \
        "${client}" \
        --user=root \
        --execute="
            CREATE DATABASE IF NOT EXISTS \`${sentinel_database}\`;
            CREATE TABLE IF NOT EXISTS \`${sentinel_database}\`.Sentinel (Id INT PRIMARY KEY);
            DELETE FROM \`${sentinel_database}\`.Sentinel;
            INSERT INTO \`${sentinel_database}\`.Sentinel (Id) VALUES (1);
        "
}

verify_sentinel_catalog() {
    # Checking the marker, rather than only catalog existence, also catches an
    # example that drops and silently recreates the caller-selected database.
    local target="$1"
    local container_id
    local client
    local marker_count

    container_id="$("${compose_command[@]}" ps -q "${target}")"
    client="$(database_client "${target}")"
    marker_count="$(
        docker exec \
            --env "MYSQL_PWD=root_password" \
            "${container_id}" \
            "${client}" \
            --batch \
            --skip-column-names \
            --user=root \
            --execute="SELECT COUNT(*) FROM \`${sentinel_database}\`.Sentinel WHERE Id = 1;"
    )"

    if [[ "${marker_count}" != "1" ]]; then
        echo "${target}: example modified the protected sentinel catalog." >&2
        return 1
    fi
}

run_example_matrix() {
    # Execute every selected target even after one example fails. The complete
    # result inventory makes a red release run actionable in one pass.
    local target
    local endpoint
    local port
    local connection_string
    local example_name
    local project
    local example_exit_code

    # Port zero asks Docker for a free loopback port. This prevents the live
    # example gate from colliding with developer databases or parallel jobs.
    export DOKA_MYSQL84_PORT=0
    export DOKA_MYSQL97_PORT=0
    export DOKA_MARIADB1011_PORT=0
    export DOKA_MARIADB114_PORT=0
    export DOKA_MARIADB118_PORT=0
    export DOKA_MARIADB123_PORT=0

    echo "Starting isolated live-example stack '${compose_project_name}'..."
    cleanup_required=true
    "${compose_command[@]}" up \
        -d \
        --wait \
        --wait-timeout 120 \
        "${selected_targets[@]}" || return $?

    build_examples || return $?

    for target in "${selected_targets[@]}"; do
        endpoint="$("${compose_command[@]}" port "${target}" 3306)"
        port="${endpoint##*:}"
        connection_string="Server=127.0.0.1;Port=${port};Database=${sentinel_database};User ID=root;Password=root_password;"
        initialize_sentinel_catalog "${target}" || return $?

        for example_name in "${example_projects[@]}"; do
            project="${repo_root}/samples/${example_name}/${example_name}.csproj"
            echo "Running ${example_name} against ${target}..."

            set +e
            DOKA_EXAMPLE_DATABASE_TARGET="${target}" \
            DOKA_EXAMPLE_CONNECTION_STRING="${connection_string}" \
                dotnet run \
                    --project "${project}" \
                    --configuration Release \
                    --no-build \
                    --no-restore
            example_exit_code=$?
            set -e

            if ! verify_sentinel_catalog "${target}"; then
                example_exit_code=1
            fi

            if [[ "${example_exit_code}" -ne 0 ]]; then
                failed_runs+=("${example_name} on ${target}")
                matrix_exit_code=1
            fi
        done
    done
}

cleanup_stack() {
    # Volumes are test-owned as well as containers; preserving them would leak
    # state into a later supposedly isolated release qualification.
    echo "Removing live-example stack '${compose_project_name}' and its volumes..."
    set +e
    "${compose_command[@]}" down --volumes --remove-orphans
    local cleanup_exit_code=$?
    set -e

    if [[ "${cleanup_exit_code}" -eq 0 ]]; then
        cleanup_required=false
    else
        matrix_exit_code=1
    fi
}

cleanup_on_exit() {
    if [[ "${cleanup_required}" != true ]]; then
        return
    fi

    # Signals and unexpected shell failures bypass the normal cleanup path.
    # The EXIT trap still removes anything the isolated Compose project owns.
    set +e
    echo "Emergency cleanup for live-example stack '${compose_project_name}'..." >&2
    "${compose_command[@]}" down --volumes --remove-orphans
}

if (( $# > 1 )); then
    print_usage >&2
    exit 1
fi

if (( $# == 1 )); then
    case "$1" in
        --help|-h)
            print_usage
            exit 0
            ;;
        *)
            print_usage >&2
            exit 1
            ;;
    esac
fi

require_command docker
require_command dotnet

if ! docker compose version >/dev/null 2>&1; then
    echo "docker compose is required for the live example matrix." >&2
    exit 1
fi

configure_targets
trap cleanup_on_exit EXIT

# Run all cases before returning failure so a red run names every failed
# example in one pass.
set +e
run_example_matrix
run_exit_code=$?
set -e
if [[ "${run_exit_code}" -ne 0 ]]; then
    matrix_exit_code="${run_exit_code}"
fi

cleanup_stack

if [[ "${matrix_exit_code}" -ne 0 ]]; then
    echo "Live example matrix failed:" >&2
    if (( ${#failed_runs[@]} > 0 )); then
        printf -- '- %s\n' "${failed_runs[@]}" >&2
    fi
    exit "${matrix_exit_code}"
fi

echo "Live example matrix passed."
