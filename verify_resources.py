#!/usr/bin/env python3
"""Compare MSBuild resource metadata with names embedded in the diagnostic assembly."""
import json
import re
import subprocess
from pathlib import Path

root = Path(__file__).resolve().parent
framework = root / "packages/Microsoft.NETFramework.ReferenceAssemblies.net472.1.0.3/build/.NETFramework/v4.7.2"
output = subprocess.check_output([
    "dotnet", "msbuild", str(root / "Razor/Razor.csproj"), "-t:PrepareResources",
    "-p:UseLinuxLegacyResources=true", "-p:Configuration=Debug", "-p:Platform=x64",
    f"-p:FrameworkPathOverride={framework}", "-getItem:EmbeddedResource", "-v:quiet",
], cwd=root, text=True)
items = json.loads(output)["Items"]["EmbeddedResource"]
expected = set()
for item in items:
    if item.get("Type") == "Resx":
        expected.add(item["ManifestResourceName"] + ".resources")
    else:
        expected.add(item.get("LogicalName") or item.get("ManifestResourceName") or "")
manifest = subprocess.check_output(["monodis", "--manifest", str(root / "bin/x64/Debug/RazorEnhanced.exe")], text=True)
names = re.findall(r"public '([^']+)'", manifest)
if set(names) != expected or len(names) != len(expected):
    raise SystemExit(f"Manifest mismatch: missing={expected-set(names)}, unexpected={set(names)-expected}")
print(f"Manifest matches {len(expected)} MSBuild-calculated original embedded resources")
