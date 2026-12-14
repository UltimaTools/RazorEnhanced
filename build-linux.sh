#!/usr/bin/env bash
set -euo pipefail

root="$(cd -- "$(dirname -- "${BASH_SOURCE[0]}")" && pwd -P)"
keep=false
if [[ "${1:-}" == --keep-intermediates ]]; then keep=true; shift; fi
if (( $# > 1 )); then echo "Usage: bash build-linux.sh [--keep-intermediates] [output directory]" >&2; exit 2; fi
if ! command -v dotnet >/dev/null; then echo "dotnet SDK 10 is required" >&2; exit 1; fi
source "$root/mono-tools.sh"
resolve_mono
resolve_mono_tool resgen "${RAZOR_RESGEN_EXE:-}"
resgen="$MONO_TOOL"
resolve_mono_tool sn "${RAZOR_SN_EXE:-}"
sn="$MONO_TOOL"
framework="$root/packages/Microsoft.NETFramework.ReferenceAssemblies.net472.1.0.3/build/.NETFramework/v4.7.2"
if [[ ! -f "$framework/mscorlib.dll" ]]; then
    echo "Reference assemblies missing; run: cd \"$root\" && python3 restore_linux.py" >&2; exit 1
fi
if [[ ! -f "$root/Razor.Linux.sln" ]]; then echo "Razor.Linux.sln missing" >&2; exit 1; fi
output="${1:-$root/bin/x64/Debug}"
if [[ "$output" != /* ]]; then output="$PWD/$output"; fi
temp_root="$(cd -- "${TMPDIR:-/tmp}" && pwd -P)"
intermediate="$(mktemp -d "$temp_root/razor-build.XXXXXXXX")"
cleanup() { if ! "$keep"; then rm -rf -- "$intermediate"; fi; }
trap cleanup EXIT
trap 'exit 130' INT
trap 'exit 143' TERM
trap 'exit 129' HUP
printf 'Build output: %s\nBuild intermediates: %s\n' "$output" "$intermediate"
args=()
if (( $# == 1 )); then args+=("-p:OutDir=$output/"); fi
cd -- "$root"
TEMP="$intermediate" dotnet msbuild Razor.Linux.sln -t:Rebuild \
    -p:UseLinuxLegacyResources=true -p:Configuration=Debug -p:Platform=x64 \
    "-p:FrameworkPathOverride=$framework" "-p:MonoExecutable=$MONO_EXECUTABLE" \
    "-p:MonoResgenExe=$resgen" "-p:MonoSnExe=$sn" -p:UseSharedCompilation=false "${args[@]}"
