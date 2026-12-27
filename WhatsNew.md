# What's New in 1.0.2 (since 1.0.1)

Prepared for the `v1.0.2` tag. The NuGet package targets .NET 8, 9 and 10 and requires
libfuse3 on Linux or macFUSE on macOS.

## Mount lifecycle and reliability

- **Delayed mount failures are handled as environment issues.** When `fuse_loop` returns
  `-ENODEV` before the FUSE `init` callback ran (for example because the macFUSE extension is
  disabled or not approved), the mount did not complete: `Run` now returns `1`, logs the condition
  at Information level and prints a diagnostic to stderr. An `-ENODEV` after `init` still means the
  volume was unmounted externally and returns `0`.
- **`Exit` is thread-safe and never deadlocks.** The FUSE handle is now guarded across
  `fuse_exit`, unmount and destroy, and the wake-up `statfs` poke runs off the calling thread.
  Calling `Exit()` from `onMounted` or a volume callback can no longer block the single-threaded
  FUSE loop on its own request.
- **Invalid runs are rejected early.** A null volume, blank mount point, or a concurrent `Run` on
  the same `FuseFileSystem` instance fails cleanly with a non-zero exit code instead of entering
  native code. The native `argv` vector is now NULL-terminated.
- **Resolver registration is race-free.** Concurrent first uses cannot skip resolver setup, and a
  failed registration no longer leaves the resolver permanently marked as registered.
- **Library probing keeps going past bad candidates.** Blank or throwing candidates are skipped,
  `LIBFUSESHARP_LIBRARY` falls back to the legacy `SIMPLEXISODRIVE_FUSE_LIBRARY` name when empty,
  and `FuseAvailability.Check` reports unsupported operating systems as unavailable.

## Filesystem callbacks

- **Read results are validated.** `ReadFile` must return a count between `0` and the supplied buffer
  length; invalid counts now fail with `EIO` instead of passing an inconsistent reply to libfuse.
  Negative file sizes and huge `readdir` offsets are handled without overflow or exceptions.
- **Directory listings are sanitized.** `.`, `..`, names containing path separators or NUL, and
  duplicate child names are filtered from `readdir` results.
- **Stat block counts cannot overflow.** Block counts for very large files are calculated safely,
  and volume labels are truncated without splitting a surrogate pair.

## Build, tests and release tooling

- **Dependencies.** Meziantou.Analyzer 3.0.363, Roslynator.Analyzers 5.1.1, Serilog 4.4.2,
  coverlet.collector 10.1.1, Microsoft.NET.Test.Sdk 18.13.0 and xunit.runner.visualstudio 4.0.2.
  `global.json` pins SDK `10.0.100` with `latestFeature` roll-forward.
- **CI and releases.** GitHub Actions CI builds and tests on Windows, Linux and macOS, packs and
  validates the NuGet package, and the tag-driven release workflow publishes `v*` tags to NuGet
  and creates the GitHub release from this file.
- **Quality gates.** Release builds run with `-warnaserror`; JetBrains InspectCode reports zero
  findings; the test suite has **81 tests**.

# What's New in 1.0.1 (since 1.0.0)

Prepared for the `v1.0.1` tag.

## Fixes

- **External unmounts end cleanly.** `umount`, `fusermount3 -u` and Finder eject close the FUSE
  device; `fuse_loop` then returns `-ENODEV`. Once `init` ran this is treated as a normal unmount
  and `Run` returns `0`.
- **Legacy library override kept.** `SIMPLEXISODRIVE_FUSE_LIBRARY` is still honored as a fallback
  for `LIBFUSESHARP_LIBRARY` so existing SimpleXisoDrive installations keep working.
- **Packaging and dependencies.** NuGet package metadata and test dependencies refreshed.

# What's New in 1.0.0

Initial release.

- Read-only FUSE 3 high-level mount library for .NET on Linux (libfuse3) and macOS (macFUSE).
- `IFuseVolume` / `IFuseEntry`, `FuseFileSystem` and `FuseAvailability`.
- Targets `net8.0`, `net9.0` and `net10.0`; MIT licensed.
