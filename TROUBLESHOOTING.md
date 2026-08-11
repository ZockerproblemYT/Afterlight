# Unity compilation troubleshooting

## Missing Bee artifacts or `HFDownloader`

The `Library`, `Temp`, `obj`, and `Logs` directories are generated locally and are
not project source. Errors that mention a missing file below `Library/Bee/artifacts`
or a missing `HFDownloader` assembly indicate that Unity's cached assembly graph
still refers to files that are no longer in this checkout. `HFDownloader` is not a
dependency of this project.

1. Close Unity and Unity Hub for this project.
2. Open PowerShell in the repository root and run:

   ```powershell
   ./Tools/Reset-UnityCache.ps1
   ```

3. Reopen the project with the editor version recorded in
   `ProjectSettings/ProjectVersion.txt` and allow the initial import to complete.

The script deliberately refuses to remove caches while Unity build processes are
running. `-WhatIf` previews its actions. `-Force` bypasses the process check, but
does not terminate processes.

Keeping the repository inside a OneDrive-synchronized directory can race Unity's
high-volume cache writes. If Bee errors return after a clean import, move the
checkout to a non-synchronized directory (for example `C:\src\Afterlight`) rather
than synchronizing `Library`.

## Advanced Foliage Shader error

`Advanced Foliage Shader v4` is not tracked by this repository. If Unity continues
to compile `Assets/Advanced Foliage Shader v4` after the cache reset, that directory
is an extra local Asset Store import. Remove it when it is unused, or reimport a
version compatible with the project's render pipeline and Unity editor. Do not
edit a generated copy under `Library/PackageCache`.

The reported `variable 'c' used without having been completely initialized` error
comes from that local package, not from an Afterlight shader. It must be resolved
in the package source (usually by fully initializing `c`) or by updating/removing
the incompatible package.
