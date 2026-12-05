#!/usr/bin/env bash

# Runs the selected compatibility matrix with test-owned containers and fails
# when a target process fails or a target does not report a completed cleanup.

set -euo pipefail

repo_root="$(cd "$(dirname "${BASH_SOURCE[0]}")/../.." && pwd)"
integration_test_project="${repo_root}/tests/Doka.EntityFrameworkCore.MySql.Integration.Tests/Doka.EntityFrameworkCore.MySql.Integration.Tests.csproj"
integration_run_id="${DOKA_INTEGRATION_RUN_ID:-$(date -u +%Y%m%dT%H%M%SZ)}"

resolve_repo_path() {
    local configured_path="$1"

    if [[ "${configured_path}" == /* ]]; then
        printf '%s\n' "${configured_path}"
        return
    fi

    # VSTest changes the test host's working directory to its build output.
    # Passing an absolute path keeps evidence in the repository artifact tree
    # even when an operator configures a convenient relative output path.
    printf '%s/%s\n' "${repo_root}" "${configured_path}"
}

integration_artifacts_dir="$(
    resolve_repo_path "${DOKA_INTEGRATION_ARTIFACTS_DIR:-artifacts/integration/${integration_run_id}}"
)"
database_evidence_file="$(
    resolve_repo_path "${DOKA_TEST_DATABASE_EVIDENCE_FILE:-${integration_artifacts_dir}/test-database-evidence.json}"
)"
integration_targets_var="DOKA_INTEGRATION_TARGETS"

configured_target_selection="${DOKA_INTEGRATION_TARGETS:-mysql84,mysql97,mariadb1011,mariadb114,mariadb118,mariadb123}"
integration_test_filter="${DOKA_INTEGRATION_TEST_FILTER:-}"
target_selection_label=""
selected_targets=()
active_target_pids=()
active_target_pid_count=0
isolated_test_root=""

print_usage() {
    cat <<'EOF'
Usage:
  ./eng/testing/test-integration.sh

Runs the integration tests with test-owned containers.

Environment:
  DOKA_INTEGRATION_TARGETS=mysql84,mysql97,mariadb1011,mariadb114,mariadb118,mariadb123
  DOKA_INTEGRATION_ARTIFACTS_DIR=<output directory of the database lifecycle records>
  DOKA_INTEGRATION_TEST_FILTER=<optional dotnet test filter>
  DOKA_MYSQL84_CONNECTION_STRING=<external override>
  DOKA_MYSQL97_CONNECTION_STRING=<external override>
  DOKA_MARIADB1011_CONNECTION_STRING=<external override>
  DOKA_MARIADB114_CONNECTION_STRING=<external override>
  DOKA_MARIADB118_CONNECTION_STRING=<external override>
  DOKA_MARIADB123_CONNECTION_STRING=<external override>

MySQL 8.0 is outside the supported release matrix. Its legacy tests can only be
selected explicitly with DOKA_INTEGRATION_TARGETS=mysql80 and an external
DOKA_MYSQL80_CONNECTION_STRING.
EOF
}

cleanup() {
    local exit_code="$1"
    local target_pid

    if (( active_target_pid_count > 0 )); then
        for target_pid in "${active_target_pids[@]}"; do
            kill "${target_pid}" 2>/dev/null || true
        done

        for target_pid in "${active_target_pids[@]}"; do
            wait "${target_pid}" 2>/dev/null || true
        done
    fi

    if [[ -n "${isolated_test_root}" && -d "${isolated_test_root}" ]]; then
        if ! rm -r -- "${isolated_test_root}"; then
            echo "Could not remove isolated integration-test binaries from '${isolated_test_root}'." >&2
            if [[ "${exit_code}" -eq 0 ]]; then
                exit_code=1
            fi
        fi
    fi

    exit "${exit_code}"
}

trap 'cleanup "$?"' EXIT
trap 'exit 130' INT
trap 'exit 143' TERM

configure_target_selection() {
    local normalized_target
    local selected_target

    # Unknown and repeated targets fail here before a container is created; the
    # canonical selection is exported for the test fixture.
    IFS=',' read -r -a configured_targets <<< "${configured_target_selection}"

    for raw_target in "${configured_targets[@]}"; do
        normalized_target="$(echo "${raw_target}" | tr '[:upper:]' '[:lower:]' | tr -d '[:space:]')"

        if [[ -z "${normalized_target}" ]]; then
            continue
        fi

        case "${normalized_target}" in
            mysql80 | mysql84 | mysql97 | mariadb1011 | mariadb114 | mariadb118 | mariadb123) ;;
            *)
                echo "Unsupported integration target '${normalized_target}' in ${integration_targets_var}." >&2
                echo "Accepted values are: mysql80, mysql84, mysql97, mariadb1011, mariadb114, mariadb118, mariadb123." >&2
                exit 1
                ;;
        esac

        for selected_target in "${selected_targets[@]:-}"; do
            if [[ "${selected_target}" == "${normalized_target}" ]]; then
                echo "Duplicate integration target '${normalized_target}'." >&2
                exit 1
            fi
        done

        selected_targets+=("${normalized_target}")
    done

    if [[ "${#selected_targets[@]}" -eq 0 ]]; then
        echo "${integration_targets_var} must contain at least one accepted target id." >&2
        exit 1
    fi

    target_selection_label="$(IFS=','; echo "${selected_targets[*]}")"
    export DOKA_INTEGRATION_TARGETS="${target_selection_label}"
}

run_integration_tests() {
    local coverage_results_dir
    local target_evidence_dir="${integration_artifacts_dir}/database-targets"
    local test_assembly_path
    local test_output_dir
    local target_test_output_dir
    local matrix_exit_code=0
    local max_parallel_targets=2
    local batch_start
    local batch_offset
    local batch_index
    local target
    local target_exit_code
    local target_evidence_file
    local target_results_dir
    local target_evidence_files=()
    local batch_targets=()
    local coverage_run_prefix

    coverage_results_dir="$(
        resolve_repo_path "${DOKA_COVERAGE_RESULTS_DIR:-artifacts/coverage/integration}"
    )"

    # WHY: Redirected evidence and build outputs may never create this checkout's
    # artifact root, but isolated test binaries must stay below it for discovery.
    mkdir -p \
        "${repo_root}/artifacts" \
        "${coverage_results_dir}" \
        "${integration_artifacts_dir}" \
        "${target_evidence_dir}" \
        "$(dirname "${database_evidence_file}")" || return $?

    # A retried run must not accept a previous target's cleanup evidence when
    # its current process exits before writing new evidence.
    for target in "${selected_targets[@]}"; do
        target_evidence_file="${target_evidence_dir}/${target}/test-database-evidence.json"
        target_evidence_files+=("${target_evidence_file}")
        mkdir -p "$(dirname "${target_evidence_file}")" "${coverage_results_dir}/${target}"
        rm -f "${target_evidence_file}" || return 1
    done

    dotnet restore "${integration_test_project}" --tl:off || return $?
    dotnet build \
        "${integration_test_project}" \
        --configuration Release \
        --no-restore \
        --tl:off || return $?

    test_assembly_path="$(
        dotnet msbuild "${integration_test_project}" \
            -getProperty:TargetPath \
            -property:Configuration=Release \
            -nologo
    )" || return $?

    if [[ ! -f "${test_assembly_path}" ]]; then
        echo "Built integration-test assembly '${test_assembly_path}' does not exist." >&2
        return 1
    fi

    test_output_dir="$(dirname "${test_assembly_path}")"

    # Some integration tests locate the repository from AppContext.BaseDirectory.
    # Keep the isolated copies under the ignored artifact tree so that lookup
    # remains valid without sharing instrumented binaries between targets.
    isolated_test_root="$(mktemp -d "${repo_root}/artifacts/integration-tests.XXXXXXXX")" || return $?

    # Each target needs private binaries because coverage instrumentation modifies them.
    for (( batch_start = 0; batch_start < ${#selected_targets[@]}; batch_start += max_parallel_targets )); do
        active_target_pids=()
        batch_targets=()

        for (( batch_offset = 0;
            batch_offset < max_parallel_targets && batch_start + batch_offset < ${#selected_targets[@]};
            batch_offset++ )); do
            target="${selected_targets[$((batch_start + batch_offset))]}"
            target_evidence_file="${target_evidence_dir}/${target}/test-database-evidence.json"
            target_results_dir="${coverage_results_dir}/${target}"
            target_test_output_dir="${isolated_test_root}/${target}"
            mkdir -p "${target_test_output_dir}"
            cp -R "${test_output_dir}/." "${target_test_output_dir}/" || return $?

            # WHY: Retained atomic reservations prevent stale reports from satisfying a later target invocation.
            coverage_run_prefix="$(mktemp "${target_results_dir}/integration-${target}-XXXXXXXX")" || return $?
            coverage_run_prefix="${coverage_run_prefix##*/}"

            # MTP uses --output for console verbosity. Select the copied module
            # explicitly so Coverlet never instruments the shared build output.
            local test_arguments=(
                --test-modules "$(basename "${test_assembly_path}")"
                --root-directory "${target_test_output_dir}"
                --results-directory "${target_results_dir}"
                --
                --coverlet
                --coverlet-output-format cobertura
                --coverlet-file-prefix "${coverage_run_prefix}"
                --report-xunit-trx
                --report-xunit-trx-filename integration.trx
            )

            if [[ -n "${integration_test_filter}" ]]; then
                test_arguments+=(--filter "${integration_test_filter}")
            fi

            echo "Starting isolated integration process for ${target}..."
            DOKA_INTEGRATION_TARGETS="${target}" \
            DOKA_TEST_DATABASE_EVIDENCE_FILE="${target_evidence_file}" \
                dotnet test "${test_arguments[@]}" &
            active_target_pids+=("$!")
            active_target_pid_count=$((active_target_pid_count + 1))
            batch_targets+=("${target}")
        done

        for batch_index in "${!active_target_pids[@]}"; do
            target_exit_code=0
            wait "${active_target_pids[batch_index]}" || target_exit_code=$?
            echo "Integration target ${batch_targets[batch_index]} exited with code ${target_exit_code}."

            if [[ "${target_exit_code}" -ne 0 ]]; then
                matrix_exit_code=1
            fi
        done

        active_target_pid_count=0
        active_target_pids=()

        for target in "${batch_targets[@]}"; do
            rm -r -- "${isolated_test_root:?}/${target:?}" || matrix_exit_code=1
        done
    done

    if ! merge_database_evidence "${target_evidence_files[@]}"; then
        matrix_exit_code=1
    fi

    return "${matrix_exit_code}"
}

merge_database_evidence() {
    local evidence_files=("$@")
    local evidence_file

    for evidence_file in "${evidence_files[@]}"; do
        if [[ ! -f "${evidence_file}" ]]; then
            echo "Missing target database evidence: ${evidence_file}" >&2
            return 1
        fi
    done

    jq -s \
        '{
            schemaVersion: 1,
            generatedUtc: (map(.generatedUtc) | max),
            lifecycleState: (
                if all(.[]; .lifecycleState == "cleanup-completed")
                then "cleanup-completed"
                else "cleanup-incomplete"
                end
            ),
            targets: ([.[].targets[]] | sort_by(.targetId))
        }' \
        "${evidence_files[@]}" > "${database_evidence_file}"

    jq -e \
        --argjson expectedTargetCount "${#selected_targets[@]}" \
        '.lifecycleState == "cleanup-completed"
         and (.targets | length) == $expectedTargetCount
         and ([.targets[].targetId] | unique | length) == $expectedTargetCount' \
        "${database_evidence_file}" >/dev/null
}

if (( $# > 0 )); then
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

command -v jq >/dev/null 2>&1 || {
    echo "jq is required to check the database lifecycle records." >&2
    exit 1
}

configure_target_selection

# WHY: The function reports failures through its return value; errexit inside
# it would skip the remaining targets and the lifecycle check.
set +e
run_integration_tests
test_exit_code=$?
set -e

exit "${test_exit_code}"
