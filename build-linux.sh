#!/usr/bin/env bash
set -euo pipefail

root="$(cd -- "$(dirname -- "${BASH_SOURCE[0]}")" && pwd -P)"
if (( $# > 1 )); then echo "Usage: bash build-linux.sh [output directory]" >&2; exit 2; fi
if ! command -v dotnet >/dev/null; then echo "dotnet SDK 10 is required" >&2; exit 1; fi
if ! command -v mono >/dev/null || [[ ! -f /usr/lib/mono/4.5/resgen.exe || ! -f /usr/lib/mono/4.5/sn.exe ]]; then
    echo "Mono, resgen.exe and sn.exe are required; see LINUX_BUILD_EXPERIMENT.md" >&2; exit 1
fi
framework="$root/packages/Microsoft.NETFramework.ReferenceAssemblies.net472.1.0.3/build/.NETFramework/v4.7.2"
if [[ ! -f "$framework/mscorlib.dll" ]]; then
    echo "Reference assemblies missing; run: cd \"$root\" && python3 restore_linux.py" >&2; exit 1
fi
if [[ ! -f "$root/Razor.Linux.sln" ]]; then echo "Razor.Linux.sln missing" >&2; exit 1; fi
output="${1:-$root/bin/x64/Debug}"
if [[ "$output" != /* ]]; then output="$PWD/$output"; fi
intermediate="$(mktemp -d /tmp/razor-build.XXXXXXXX)"
printf 'Build output: %s\nBuild intermediates: %s\n' "$output" "$intermediate"
args=()
if (( $# == 1 )); then args+=("-p:OutDir=$output/"); fi
cd -- "$root"
TEMP="$intermediate" dotnet msbuild Razor.Linux.sln -t:Rebuild \
    -p:UseLinuxLegacyResources=true -p:Configuration=Debug -p:Platform=x64 \
    "-p:FrameworkPathOverride=$framework" -p:UseSharedCompilation=false "${args[@]}"
