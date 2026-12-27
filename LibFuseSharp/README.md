# LibFuseSharp

[![NuGet](https://img.shields.io/nuget/v/LibFuseSharp.svg?label=NuGet)](https://www.nuget.org/packages/LibFuseSharp/)
[![License: MIT](https://img.shields.io/badge/License-MIT-yellow.svg)](https://github.com/purelogiccode/LibFuseSharp/blob/master/LICENSE.txt)
[![.NET 8 | 9 | 10](https://img.shields.io/badge/.NET-8%20%7C%209%20%7C%2010-512bd4.svg?logo=dotnet&logoColor=white)](https://dotnet.microsoft.com/download/dotnet)
[![CI](https://github.com/purelogiccode/LibFuseSharp/actions/workflows/ci.yml/badge.svg)](https://github.com/purelogiccode/LibFuseSharp/actions/workflows/ci.yml)
[![Changelog](https://img.shields.io/badge/Changelog-WhatsNew.md-blue)](https://github.com/purelogiccode/LibFuseSharp/blob/master/WhatsNew.md)

A FUSE 3 high-level mount library for .NET on Linux ([libfuse3](https://github.com/libfuse/libfuse))
and macOS ([macFUSE](https://macfuse.io)). Implement a read-only volume, mount it with one call,
and probe the runtime before you mount.

Source: [purelogiccode/LibFuseSharp](https://github.com/purelogiccode/LibFuseSharp).
Release notes: [`WhatsNew.md`](https://github.com/purelogiccode/LibFuseSharp/blob/master/WhatsNew.md).
Used by [SimpleXisoDrive](https://github.com/purelogiccode/SimpleXisoDrive) and
[CHDMounter](https://github.com/purelogiccode/CHDMounter).

## Requirements

- **Linux** (x64 or ARM64) with **libfuse3** (for example `sudo apt install libfuse3-3 fuse3`)
  and `/dev/fuse` available, or **macOS** (Intel or Apple silicon) with
  [macFUSE](https://macfuse.io) installed.
- **.NET 8, 9 or 10** runtime.

Set the `LIBFUSESHARP_LIBRARY` environment variable to override the FUSE library path
used for probing and loading (mainly useful for tests and custom installations). The legacy
`SIMPLEXISODRIVE_FUSE_LIBRARY` name is still honored as a fallback when `LIBFUSESHARP_LIBRARY`
is unset or empty.

`FuseAvailability.Check` returns `false` on operating systems other than Linux and macOS.

## Quick start

Implement `IFuseVolume` for your data source:

```csharp
using FuseSharp;

public sealed class MyVolume : IFuseVolume
{
    public string VolumeLabel => "MyVolume";
    public DateTime VolumeCreationTime => DateTime.UtcNow;
    public ulong VolumeSize => 1024 * 1024;

    public IFuseEntry? GetEntry(string path) { /* look up "/file.txt", "/" ... */ }
    public IEnumerable<IFuseEntry> GetFolderList(string path) { /* list "/" ... */ }
    public int ReadFile(IFuseEntry entry, Span<byte> buffer, long offset) { /* fill buffer ... */ }
}
```

`ReadFile` receives a buffer limited to the requested range and must return a byte count between
`0` and `buffer.Length`; invalid counts are reported to libfuse as `EIO`. Directory child names
are POSIX file names: empty names, `.`, `..`, names containing `/` or NUL, and duplicates are
ignored. Unimplemented operations return `ENOSYS`, and write access is rejected.

Check the runtime, then mount (blocks until unmounted):

```csharp
if (!FuseAvailability.Check(out var library))
    return; // installation guidance was already printed to stderr

var fs = new FuseFileSystem(new MyVolume());
var exitCode = fs.Run("/mnt/myvolume", debug: false, onMounted: () => Console.WriteLine("Mounted"));
```

`FuseFileSystem.Run` drives the FUSE session manually and shuts it down cleanly on `Ctrl+C`,
`SIGTERM` or `SIGHUP`. Call `fs.Exit()` from any thread - including `onMounted` or a volume
callback - to request a shutdown (for example when your application closes); the wake-up runs
off the calling thread so it cannot deadlock the single-threaded FUSE loop. Only one session can
run on an instance at a time, and a blank mount point returns a non-zero exit code without
touching native code.

External unmounts (`umount`, `fusermount3 -u`, Finder eject) close the FUSE device;
`fuse_loop` then returns `-ENODEV`, which is treated as a normal end of the session once `init`
ran, so `Run` returns `0`. If `fuse_loop` returns `-ENODEV` before `init` (for example when the
macOS mount helper fails because the macFUSE extension is disabled or not approved), the mount did
not complete: `Run` returns `1`, prints a diagnostic to stderr and logs the condition at
Information level as an environment issue rather than an application error.

To check only whether mounting is possible - without printing installation guidance - use:

```csharp
if (FuseAvailability.Check(out _, candidates: null, printInstructions: false))
    Console.WriteLine("FUSE is available.");
```

## API overview

| Type | Description |
|------|-------------|
| `IFuseVolume` | Read-only volume: label, size, entry lookup, directory listing and file reads. Paths are POSIX-style (`/` is the root). |
| `IFuseEntry` | A single file or directory: name, `IsDirectory` and `Size`. |
| `FuseFileSystem` | Serves a volume through the FUSE 3 high-level API (read-only). `Run(mountPoint, debug, onMounted)` blocks until unmount; `Exit()` requests a clean shutdown from any thread. |
| `FuseAvailability` | `Check(out libraryPath)` probes libfuse3/macFUSE and `/dev/fuse` and prints installation guidance when missing. |

The volume is exposed read-only: `open` rejects write access, macOS `setattr` returns `EROFS`,
and unimplemented operations fail with `ENOSYS`. File and directory timestamps use
`VolumeCreationTime`.

## License

MIT - see [LICENSE.txt](https://github.com/purelogiccode/LibFuseSharp/blob/master/LICENSE.txt).
Lead Developer: Peterson Fernandes ([PureLogicCode.com](https://www.purelogiccode.com)).
