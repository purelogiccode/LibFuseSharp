# LibFuseSharp

[![NuGet](https://img.shields.io/nuget/v/LibFuseSharp.svg?label=NuGet)](https://www.nuget.org/packages/LibFuseSharp/)
[![License: MIT](https://img.shields.io/badge/License-MIT-yellow.svg)](LICENSE.txt)
[![.NET 8 | 9 | 10](https://img.shields.io/badge/.NET-8%20%7C%209%20%7C%2010-512bd4.svg?logo=dotnet&logoColor=white)](https://dotnet.microsoft.com/download/dotnet)
[![CI](https://github.com/purelogiccode/LibFuseSharp/actions/workflows/ci.yml/badge.svg)](https://github.com/purelogiccode/LibFuseSharp/actions/workflows/ci.yml)
[![Release](https://github.com/purelogiccode/LibFuseSharp/actions/workflows/release.yml/badge.svg)](https://github.com/purelogiccode/LibFuseSharp/actions/workflows/release.yml)
[![Changelog](https://img.shields.io/badge/Changelog-WhatsNew.md-blue)](WhatsNew.md)

A FUSE 3 high-level mount library for .NET on Linux ([libfuse3](https://github.com/libfuse/libfuse))
and macOS ([macFUSE](https://macfuse.io)). Implement a read-only volume, mount it with one call,
and probe the runtime before you mount.

Used by [SimpleXisoDrive](https://github.com/purelogiccode/SimpleXisoDrive) and
[CHDMounter](https://github.com/purelogiccode/CHDMounter).

## Layout

| Path | Description |
|------|-------------|
| `LibFuseSharp/` | The library (`LibFuseSharp` NuGet package, `FuseSharp` namespace) |
| `LibFuseSharp.Tests/` | xUnit tests for the library |
| `WhatsNew.md` | Release notes for every version |

See [`LibFuseSharp/README.md`](LibFuseSharp/README.md) for the package readme (requirements,
quick start and API overview). Release notes are in [`WhatsNew.md`](WhatsNew.md).

## Build, test and pack

```bash
# Build (net8.0, net9.0, net10.0)
dotnet build LibFuseSharp.slnx -c Release -warnaserror

# Run the tests
dotnet test LibFuseSharp.Tests/LibFuseSharp.Tests.csproj -c Release

# Inspect code (optional, requires the JetBrains CLI tools)
jb inspectcode LibFuseSharp.slnx -o=InspectCode.log

# Pack the NuGet package
dotnet pack LibFuseSharp/LibFuseSharp.csproj -c Release
```

## Continuous integration

`.github/workflows/ci.yml` restores, builds with `-warnaserror`, runs the test suite on Windows,
Linux and macOS, and packs/validates the NuGet package on every push to `master` and every pull
request. `.github/workflows/release.yml` runs when a `v*` tag is pushed: it verifies the tag
matches `<Version>`/`<AssemblyVersion>`/`<FileVersion>` in the project files, runs the tests,
packages, publishes to NuGet using the `NUGET_API_KEY` repository secret, and creates the GitHub
release from the matching `WhatsNew.md` section.

## License

MIT - see [LICENSE.txt](LICENSE.txt). Lead Developer: Peterson Fernandes
([PureLogicCode.com](https://www.purelogiccode.com)).

## Security

Please report vulnerabilities privately through
[GitHub Security Advisories](https://github.com/purelogiccode/LibFuseSharp/security/advisories/new).
See [`SECURITY.md`](SECURITY.md) for the security policy, supported versions and scope.
