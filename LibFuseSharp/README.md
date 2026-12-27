# LibFuseSharp

[![NuGet](https://img.shields.io/nuget/v/LibFuseSharp.svg?label=NuGet)](https://www.nuget.org/packages/LibFuseSharp/)
[![License: MIT](https://img.shields.io/badge/License-MIT-yellow.svg)](https://github.com/purelogiccode/LibFuseSharp/blob/master/LICENSE.txt)
[![.NET 8 | 9 | 10](https://img.shields.io/badge/.NET-8%20%7C%209%20%7C%2010-512bd4.svg?logo=dotnet&logoColor=white)](https://dotnet.microsoft.com/download/dotnet)

A FUSE 3 high-level mount library for .NET on Linux ([libfuse3](https://github.com/libfuse/libfuse))
and macOS ([macFUSE](https://macfuse.io)). Implement a read-only volume, mount it with one call,
and probe the runtime before you mount.

Source: [purelogiccode/LibFuseSharp](https://github.com/purelogiccode/LibFuseSharp).
Used by [SimpleXisoDrive](https://github.com/purelogiccode/SimpleXisoDrive) and
[CHDMounter](https://github.com/purelogiccode/CHDMounter).

## Requirements

- **Linux** (x64 or ARM64) with **libfuse3** (for example `sudo apt install libfuse3-3 fuse3`)
  and `/dev/fuse` available, or **macOS** (Intel or Apple silicon) with
  [macFUSE](https://macfuse.io) installed.
- **.NET 8, 9 or 10** runtime.

Set the `LIBFUSESHARP_LIBRARY` environment variable to override the FUSE library path
used for probing and loading (mainly useful for tests and custom installations). The legacy
`SIMPLEXISODRIVE_FUSE_LIBRARY` name is still honored as a fallback.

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

Check the runtime, then mount (blocks until unmounted):

```csharp
if (!FuseAvailability.Check(out var library))
    return; // installation guidance was already printed to stderr

var fs = new FuseFileSystem(new MyVolume());
var exitCode = fs.Run("/mnt/myvolume", debug: false, onMounted: () => Console.WriteLine("Mounted"));
```

`FuseFileSystem.Run` drives the FUSE session manually and shuts it down cleanly on `Ctrl+C`,
`SIGTERM` or `SIGHUP`. Call `fs.Exit()` from any thread to request a shutdown (for example
when your application closes). External unmounts (`umount`, `fusermount3 -u`, Finder eject) close
the FUSE device; `fuse_loop` then returns `-ENODEV`, which is treated as a normal end of the
session once `init` ran, so `Run` returns `0`. If `fuse_loop` returns `-ENODEV` before `init`
(for example when the macOS mount helper fails because the macFUSE extension is disabled or not
approved), the mount did not complete: `Run` returns `1` and logs the condition at Information
level as an environment issue rather than an application error.

To check only whether mounting is possible — without printing installation guidance — use:

```csharp
if (FuseAvailability.Check(out _, candidates: null, printInstructions: false))
    Console.WriteLine("FUSE is available.");
```

## API overview

| Type | Description |
|------|-------------|
| `IFuseVolume` | Read-only volume: label, size, entry lookup, directory listing and file reads. Paths are POSIX-style (`/` is the root). |
| `IFuseEntry` | A single file or directory: name, `IsDirectory` and `Size`. |
| `FuseFileSystem` | Serves a volume through the FUSE 3 high-level API (read-only). `Run(mountPoint, debug, onMounted)` blocks until unmount; `Exit()` requests a clean shutdown. |
| `FuseAvailability` | `Check(out libraryPath)` probes libfuse3/macFUSE and `/dev/fuse` and prints installation guidance when missing. |

The volume is exposed read-only: `open` rejects write access, macOS `setattr` returns `EROFS`,
and unimplemented operations fail with `ENOSYS`.

## License

MIT — see [LICENSE.txt](https://github.com/purelogiccode/LibFuseSharp/blob/master/LICENSE.txt).
Lead Developer: Peterson Fernandes ([PureLogicCode.com](https://www.purelogiccode.com)).
