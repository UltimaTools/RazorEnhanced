#!/usr/bin/env bash
set -euo pipefail
root="$(cd -- "$(dirname -- "${BASH_SOURCE[0]}")" && pwd -P)"
dist="${1:-$root/../ClassicUO/bin/dist}"
if (( $# > 1 )); then echo "Usage: bash start-razor.sh [ClassicUO dist directory]" >&2; exit 2; fi
if [[ ! -d "$dist" ]]; then echo "ClassicUO dist not found: $dist" >&2; exit 1; fi
dist="$(cd -- "$dist" && pwd -P)"
if [[ ! -f "$root/bin/x64/Debug/RazorEnhanced.exe" ]]; then echo "Build RazorEnhanced first; see LINUX_BUILD_EXPERIMENT.md" >&2; exit 1; fi
helper="$dist/prepare-linux.py"
if [[ ! -f "$helper" || -L "$helper" ]]; then
    echo "ClassicUO preparation helper missing from $dist; build the distribution with ClassicUO scripts/build-naot.sh" >&2; exit 1
fi
if ! python3 "$helper" --check "$dist"; then
    echo "Prepare explicitly: python3 \"$helper\" \"$dist\"" >&2; exit 1
fi
export LD_LIBRARY_PATH="$dist${LD_LIBRARY_PATH:+:$LD_LIBRARY_PATH}"
export FONTCONFIG_FILE="$root/fontconfig-smoke.conf"
cd -- "$root"
exec mono --config "$root/mono-build.config" "$root/bin/x64/Debug/RazorEnhanced.exe"
