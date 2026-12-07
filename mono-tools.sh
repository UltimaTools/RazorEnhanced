#!/usr/bin/env bash

resolve_mono() {
    local requested="${RAZOR_MONO:-mono}"
    MONO_EXECUTABLE="$(command -v -- "$requested")" || { echo "Mono executable not found: $requested" >&2; return 1; }
    if [[ ! -f "$MONO_EXECUTABLE" || ! -x "$MONO_EXECUTABLE" ]]; then echo "Mono is not executable: $MONO_EXECUTABLE" >&2; return 1; fi
    MONO_EXECUTABLE="$(readlink -f -- "$MONO_EXECUTABLE")"
}

resolve_mono_tool() {
    local name="$1" override="$2" path prefix candidate
    if [[ -n "$override" ]]; then
        path="$override"
    elif [[ -n "${RAZOR_MONO_DIR:-}" ]]; then
        path="$RAZOR_MONO_DIR/$name.exe"
    else
        path=""
        prefix="$(dirname -- "$(dirname -- "$(readlink -f -- "$MONO_EXECUTABLE")")")"
        for candidate in "$prefix/lib/mono/4.5/$name.exe" "$prefix/lib64/mono/4.5/$name.exe"; do
            if [[ -f "$candidate" && -r "$candidate" ]]; then path="$candidate"; break; fi
        done
        if [[ -z "$path" && -z "${RAZOR_MONO:-}" ]] && command -v pkg-config >/dev/null; then
            prefix="$(pkg-config --variable=prefix mono-2 2>/dev/null || true)"
            for candidate in "$prefix/lib/mono/4.5/$name.exe" "$prefix/lib64/mono/4.5/$name.exe"; do
                if [[ -n "$prefix" && -f "$candidate" && -r "$candidate" ]]; then path="$candidate"; break; fi
            done
        fi
    fi
    if [[ ! -f "$path" || ! -r "$path" ]]; then
        echo "Mono $name.exe not found or unreadable: ${path:-automatic discovery failed}" >&2
        return 1
    fi
    MONO_TOOL="$(readlink -f -- "$path")"
}

if [[ "${BASH_SOURCE[0]}" == "$0" ]]; then
    set -euo pipefail
    root="$(cd -- "$(dirname -- "${BASH_SOURCE[0]}")" && pwd -P)"
    resolve_mono
    command_name="${1:-}"
    if [[ -z "$command_name" ]]; then echo "Usage: mono-tools.sh {mcs|run} arguments..." >&2; exit 2; fi
    shift
    case "$command_name" in
        mcs) resolve_mono_tool mcs "${RAZOR_MCS_EXE:-}"; exec "$MONO_EXECUTABLE" --config "$root/mono-build.config" "$MONO_TOOL" "$@" ;;
        run) exec "$MONO_EXECUTABLE" --config "$root/mono-build.config" "$@" ;;
        *) echo "Unknown Mono tool: $command_name" >&2; exit 2 ;;
    esac
fi
