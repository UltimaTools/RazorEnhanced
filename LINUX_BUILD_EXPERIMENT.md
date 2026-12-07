# Experimental Linux build

This is an experimental Linux build, not a release. A user confirmed that the launcher, ClassicUO and Razor's interface opened together with the local configuration below; gameplay hooks, macros and scripts have not been validated.
It requires Python 3, .NET SDK 10, Mono with `sn.exe`, `resgen.exe`, WinForms and libgdiplus, and network access to `api.nuget.org`.

Restore packages separately when needed, then close Razor and ClassicUO before rebuilding the normal output:

```sh
python3 restore_linux.py
bash build-linux.sh
```

The script works from any working directory and creates a fresh temporary intermediates directory independent of `TEMP`, under `TMPDIR` if set. It removes only that directory on success, failure, or handled termination. Pass `--keep-intermediates` before the optional output directory to retain it for diagnostics. The default output is `bin/x64/Debug`, used by `start-razor.sh`; pass an explicit output directory to isolate the build instead. Restore is never automatic.

The `UseLinuxLegacyResources` switch is experimental. `build-linux.sh` discovers Mono and its managed `resgen.exe` and `sn.exe` from the Mono installation prefix (or the `mono-2` pkg-config prefix). Set `RAZOR_MONO` to a Mono executable, `RAZOR_MONO_DIR` to the directory containing managed tools, or `RAZOR_RESGEN_EXE` and `RAZOR_SN_EXE` to individual tool paths; individual overrides take precedence and invalid overrides fail. Tests using the Mono compiler also accept `RAZOR_MCS_EXE`. Direct MSBuild invocations enabling the switch must supply `MonoExecutable`, `MonoResgenExe`, and `MonoSnExe` explicitly; legacy Makefile invocations are not changed. Tools use the local `mono-build.config`. The keyed FastColoredTextBox project delay-signs during compilation and immediately completes and checks its signature using the existing project key. A build failure must not be used as an artifact.

The restore helper uses `nuget-lock.txt` (format version 1) to pin each package name, version and archive SHA-256. The 97 individual digests were recovered from official NuGet v3 HTTPS archives and verified against the prior aggregate `65c2dd44d6e8bdd7347c8eb12edc55c40c4fcf086be6c501dc87bf72a90430d6`. The original 2026-11-22 baseline is trust-on-first-use, not independent publisher-signature verification. Dependency-set mismatches fail before downloads; each cached archive in `packages/.nuget-archives` is rehashed before use, and existing extracted files are compared against the verified archive. Modified, missing, extra or symlinked cache entries fail closed. Linux restore requires `/proc/self/fd` for anchored cache access. Interrupted downloads can leave an unused temporary directory but never install unverified archives. Dependency updates require a deliberate lock review and refresh. Run `python3 -m unittest -v test_restore_linux` for offline checks.

A limited headless smoke test can be run from the worktree root with Xvfb and system fonts available:

```sh
FONTCONFIG_FILE="$PWD/fontconfig-smoke.conf" timeout 45s xvfb-run -a \
  mono --config "$PWD/mono-build.config" "$PWD/bin/x64/Debug/RazorEnhanced.exe" --autoDocsOnly
```

This mode initializes WinForms and generates documentation, then exits before shard selection. It can create or update documentation files. It does not test gameplay or script execution. Host font directories and Mono library names may differ.

## Local ClassicUO preparation and launch

The preparation below is specific to the tested ClassicUO Linux distribution and checks exact bootstrap, System.dll and System.Numerics.dll hashes. It refuses unknown versions or conflicting files; it is not a general installer. It creates local native-library aliases and a local Mono configuration, preserves the original System.dll as `System.dll.mono-dist-backup`, preserves the incompatible bundled System.Numerics.dll (SHA-256 `9d7feded918a419a44ba265f7434fb43a2560db3763c10479b34155e8aa30d77`) as `System.Numerics.dll.mono-dist-backup`, and saves a launcher backup if it changes the launcher. Mono then resolves its system numeric library. Review existing backups and files before retrying after any error. A new dist build may overwrite these changes.

With all related processes stopped, rollback this numeric change by checking that `System.Numerics.dll` does not exist and that the backup has the SHA-256 above, then renaming `System.Numerics.dll.mono-dist-backup` back to `System.Numerics.dll` inside that same dist directory. This restores the incompatible original; `--check` will again report the dist unprepared. Do not overwrite a present original or alter any unexpected backup.

```sh
python3 /path/to/ClassicUO/bin/dist/prepare-linux.py /path/to/ClassicUO/bin/dist
bash start-razor.sh /path/to/ClassicUO/bin/dist
```

The ClassicUO distribution provides its own preparation helper; see its Linux build guide. The Razor start script only checks it and never prepares the distribution. The start argument can be omitted when the repositories are siblings (`../ClassicUO/bin/dist`). The start script only opens the Razor launcher; in its CUO Client field choose `ClassicUO/bin/dist/ClassicUO`. It never prepares dist or launches the game automatically. To reverse preparation, close programs, restore the saved System.dll and launcher backups, and remove only the aliases/config created by preparation after checking they are not otherwise needed. Do not overwrite newer files. The local config and font assumptions are specific to the test host.
