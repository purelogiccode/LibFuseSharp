# AGENTS.md — release and maintenance runbook

This file is the operating manual for any AI agent (or maintainer) working on
**LibFuseSharp**. Follow it when preparing, building, testing, tagging and deploying a release.

---

## 1. Repository at a glance

| Item | Value |
| --- | --- |
| Repository | `purelogiccode/LibFuseSharp` |
| Default branch | `master` |
| Library | `LibFuseSharp/LibFuseSharp.csproj` (`net8.0;net9.0;net10.0`, C# 14, namespace `FuseSharp`) |
| Tests | `LibFuseSharp.Tests/LibFuseSharp.Tests.csproj` (`net10.0`, xUnit) |
| Solution | `LibFuseSharp.slnx` |
| Package | NuGet package **`LibFuseSharp`**, MIT license |
| Package README | `LibFuseSharp/README.md` (packed into the NuGet package) |
| Release notes | `WhatsNew.md` |
| CI | `.github/workflows/ci.yml` |
| Release | `.github/workflows/release.yml` (tag `vX.Y.Z`) |
| Code scanning | `.github/workflows/codeql.yml` + `.github/codeql/codeql-config.yml` |
| Dependency review | `.github/workflows/dependency-review.yml` |
| Dependabot | `.github/dependabot.yml` |
| Security policy | `SECURITY.md` |
| .NET SDK | 10.0.100 (`global.json`, `rollForward: latestFeature`) |
| Analyzers | Meziantou.Analyzer 3.0.363, Roslynator.Analyzers 5.1.1 |

Native requirements at runtime: libfuse3 on Linux (x64/ARM64) or macFUSE on macOS
(Intel/Apple silicon). Tests run on Windows, Linux and macOS without requiring libfuse3 to be
installed.

---

## 2. Golden rules

1. **Never reuse a published NuGet version.** `1.0.0`, `1.0.1` and `1.0.2` are already published.
   Bump before pushing again.
2. **Bump every version field together** in both `LibFuseSharp/LibFuseSharp.csproj` (`Version`,
   `AssemblyVersion`, `FileVersion`) and `LibFuseSharp.Tests/LibFuseSharp.Tests.csproj`
   (`AssemblyVersion`, `FileVersion`).
3. **Tag format is `v<major>.<minor>.<patch>`** and the tag must match the project version
   exactly. The release workflow verifies the match before publishing.
4. **Tag only after the release commit is pushed to `master` and CI is green.**
5. **Update `WhatsNew.md` before releasing.** It must contain a section headed exactly
   `# What's New in <version>`; the release workflow extracts it for the GitHub release body.
6. **Keep the public API compatible within a major version.** Bump the major version for breaking
   public API changes, minor for new functionality, patch for fixes.
7. **Never change or weaken the native ABI layouts** (`FuseArgs`, `FuseOperationsLinux`,
   `FuseOperationsMac`, delegates and stat/statvfs writes) without updating the layout tests and
   checking against upstream libfuse/macFUSE headers.
8. **Run build, tests, InspectCode and package validation before releasing.** Release builds use
   `-warnaserror`; InspectCode must report zero findings.
9. **Do not commit secrets.** `NUGET_API_KEY` is only a GitHub Actions repository secret; never
   print, commit or paste it.
10. **Do not force-push or delete `master`.** Keep security features and workflows enabled.
11. **Keep both READMEs and `WhatsNew.md` accurate** when behavior, dependencies or test counts
    change.

---

## 3. Pipelines (what CI does)

```
change / docs commit ──push──> master
        │
        ├─ ci.yml              build + tests on Windows/Ubuntu/macOS, pack + validate NuGet
        ├─ codeql.yml          CodeQL C# analysis (push, PR, weekly)
        └─ dependency-review   PR dependency review (pull requests only)

git tag vX.Y.Z ──push──> release.yml
        ├─ verify              tag matches csproj + WhatsNew section; restore/build/test/pack
        └─ publish (tags only) publishes NuGet package, creates GitHub release with nupkg
```

- `ci.yml` runs on pushes to `master`, pull requests to `master` and `workflow_dispatch`. It builds
  with `-warnaserror`, runs xUnit with coverage artifacts, and validates that the `.nupkg`
  contains `lib/net8.0`, `lib/net9.0`, `lib/net10.0`, `README.md` and `LibFuseSharp.nuspec`.
- `release.yml` runs on tags `v*` and manual `workflow_dispatch` (manual runs verify, test and
  package only; they do not publish).
- `release.yml` is idempotent for NuGet: if the version is already on NuGet it skips the push, so a
  failed job can be re-run after the package was accepted.
- `codeql.yml` analyzes `LibFuseSharp` and `LibFuseSharp.Tests` with the `security-and-quality`
  suite; the config excludes test/build paths and intentional native-interop categories.
- `SECURITY.md` must stay present on the default branch so GitHub detects the security policy.

---

## 4. Pre-flight

```powershell
git status --porcelain
git fetch origin
git rev-list --left-right --count HEAD...origin/master   # expect: 0  0
dotnet --version
gh auth status
```

The working tree must be clean (or contain only intentional release changes) and `master` must be
up to date with `origin/master`. Run every command from the repository root.

---

## 5. Step 1 — review, build, test and inspect

```powershell
git log --oneline <previous-tag>..HEAD
dotnet build LibFuseSharp.slnx -c Release -warnaserror
dotnet test LibFuseSharp.Tests/LibFuseSharp.Tests.csproj -c Release --no-build
jb inspectcode LibFuseSharp.slnx -o=InspectCode.log
```

InspectCode inspection of the library project alone must also be clean:

```powershell
jb inspectcode LibFuseSharp/LibFuseSharp.csproj -o=InspectCode-lib.log
```

Requirements:

- Build: **0 warnings, 0 errors** (`-warnaserror`).
- Tests: all pass. Current suite: **81 tests**. Update this count in `WhatsNew.md` and this file
  when tests are added.
- InspectCode: **0 findings** (warning, error or note). Public-API false positives are disabled in
  `.editorconfig`; do not disable real rules.
- Review `git log <previous-tag>..HEAD` and fix anything the review exposes before releasing.

To inspect a SARIF report:

```powershell
$sarif = Get-Content InspectCode.log -Raw | ConvertFrom-Json
$sarif.runs[0].results | Select-Object ruleId, level,
    @{n='file';e={$_.locations[0].physicalLocation.artifactLocation.uri}},
    @{n='line';e={$_.locations[0].physicalLocation.region.startLine}},
    @{n='message';e={$_.message.text}}
```

---

## 6. Step 2 — choose the version and update files

Semantic versioning (`major.minor.patch`):

- **Patch** (`1.0.3`): bug fixes, dependency updates, docs/security/infra only.
- **Minor** (`1.1.0`): new user-visible functionality without breaking changes.
- **Major** (`2.0.0`): breaking public API changes.

Update all of these together:

1. `LibFuseSharp/LibFuseSharp.csproj`: `<Version>`, `<AssemblyVersion>`, `<FileVersion>`.
2. `LibFuseSharp.Tests/LibFuseSharp.Tests.csproj`: `<AssemblyVersion>`, `<FileVersion>`.
3. `WhatsNew.md`: add a new top section:

```markdown
# What's New in 1.0.3 (since 1.0.2)

Prepared for the `v1.0.3` tag. ...
```

The heading text must contain `# What's New in <version>` exactly (no `v` prefix).
4. `README.md` and `LibFuseSharp/README.md` when behavior, requirements, API or version details
   changed. Keep the badge blocks at the top.

---

## 7. Step 3 — pack and validate locally

```powershell
dotnet pack LibFuseSharp/LibFuseSharp.csproj -c Release -o artifacts/nuget
```

Confirm `LibFuseSharp.<version>.nupkg` contains:

- `lib/net8.0/LibFuseSharp.dll` and `.xml`
- `lib/net9.0/LibFuseSharp.dll` and `.xml`
- `lib/net10.0/LibFuseSharp.dll` and `.xml`
- `README.md`
- `LibFuseSharp.nuspec` with package id `LibFuseSharp`, version `<version>`, MIT license.

Optionally consume the packed package in a clean downstream project (for example SimpleXisoDrive)
before publishing when the public API changed.

---

## 8. Step 4 — commit, push and wait for CI

```powershell
git add -A
git commit -m "release: prepare LibFuseSharp <version>"
git push origin master
```

Wait for `ci.yml` on that commit to pass before tagging:

```powershell
$sha = git rev-parse HEAD
gh run list --workflow ci.yml --commit $sha --limit 1
gh run watch (gh run list --workflow ci.yml --commit $sha --json databaseId --jq '.[0].databaseId') --exit-status
```

If CI fails, fix and push again; do not tag a red commit.

---

## 9. Step 5 — tag and deploy (CI)

```powershell
$version = '1.0.3'
git tag "v$version"
git push origin "v$version"
```

Then monitor the release workflow:

```powershell
$run = gh run list --workflow release.yml --limit 1 --json databaseId --jq '.[0].databaseId'
gh run watch $run --exit-status
```

The release workflow:

1. **verify** — validates tag `v<version>` against `<Version>`/`<AssemblyVersion>`/`<FileVersion>`
   and checks the `WhatsNew.md` heading; restores, builds with `-warnaserror`, tests and packs.
2. **publish** (tags only) — publishes to NuGet with the `NUGET_API_KEY` secret (skipping when the
   version already exists), builds release notes from the matching `WhatsNew.md` section, and
   creates or updates the GitHub release with `LibFuseSharp.<version>.nupkg`.

Manual dry run without publishing:

```powershell
gh workflow run release.yml -f version=1.0.3
```

---

## 10. Step 6 — post-release verification

```powershell
(Invoke-RestMethod 'https://api.nuget.org/v3-flatcontainer/libfusesharp/index.json').versions
gh release view "v$version" --json tagName,name,assets,url
```

Required result:

- NuGet versions list includes `<version>` (indexing may take a few minutes).
- GitHub release `v<version>` exists, is not a draft, and has asset
  `LibFuseSharp.<version>.nupkg`.
- Release body contains the matching `WhatsNew.md` section.
- `ci.yml`, `codeql.yml` and (for tags) `release.yml` are green for the release commit.
- `git status` is clean; `master` and tag are pushed.
- Security tab shows the policy, Dependabot, secret scanning and CodeQL active.

---

## 11. Failure recovery

### Version mismatch in `verify`

The tag and project version differ. Delete the unpublished tag, fix the version commit, push and
re-tag:

```powershell
git tag -d v1.0.3
git push origin :refs/tags/v1.0.3
# fix csproj/WhatsNew, commit, push, wait for CI, then re-tag
```

### Release workflow failed after NuGet accepted the package

`publish` skips the NuGet push when the version is already listed. Re-run the failed workflow or
recreate the tag after a workflow-only fix; never bump/reuse a version incorrectly or republish
different bits under the same version.

### GitHub release not created

Check that `NUGET_API_KEY` is configured in repository secrets and that the workflow has
`contents: write`. Re-run the failed `publish` job with:

```powershell
gh run rerun <run-id> --failed
```

### CodeQL / dependency review

- CodeQL is an advanced workflow; do not also enable CodeQL default setup (they conflict).
- Dependency review runs only on pull requests and requires the dependency graph (enabled on
  public repositories).

---

## 12. Security settings (must stay enabled)

Repository settings (`Settings -> Security` / Security tab):

- **Dependabot alerts** and **Dependabot security updates**.
- **Secret scanning** and **secret scanning push protection**.
- **Private vulnerability reporting** (`SECURITY.md` published on `master`).
- **CodeQL** advanced setup via `.github/workflows/codeql.yml` (C#, `security-and-quality`,
  weekly schedule).
- **Dependency review** action on pull requests.
- Dependabot version updates for NuGet and GitHub Actions via `.github/dependabot.yml`.

`secret_scanning_non_provider_patterns` and `secret_scanning_validity_checks` require a paid
GitHub Secret Protection license on the organization; they are intentionally disabled on the free
plan. Do not enable them blindly.

Never commit or print `NUGET_API_KEY`. Set/update it only with:

```powershell
$env:NUGET_API_KEY | gh secret set NUGET_API_KEY
```

---

## 13. File map

| Path | Purpose |
| --- | --- |
| `LibFuseSharp/` | Library source, API, native interop, package README |
| `LibFuseSharp.Tests/` | xUnit tests |
| `LibFuseSharp.slnx` | Solution file |
| `README.md` | Repository overview, badges, build/CI docs |
| `LibFuseSharp/README.md` | NuGet package README and API overview |
| `WhatsNew.md` | Release notes source for GitHub releases |
| `SECURITY.md` | Security policy and vulnerability reporting |
| `.editorconfig` | Analyzer / InspectCode public-API suppressions |
| `.github/workflows/ci.yml` | Build/test/package CI |
| `.github/workflows/release.yml` | Tag-driven NuGet and GitHub release |
| `.github/workflows/codeql.yml` | CodeQL code scanning |
| `.github/workflows/dependency-review.yml` | PR dependency review |
| `.github/codeql/codeql-config.yml` | CodeQL paths and query filters |
| `.github/dependabot.yml` | Dependabot version updates |
| `global.json` | SDK pin (`10.0.100`, `latestFeature`) |

---

## 14. Definition of done

- [ ] `git status` clean; `master` pushed.
- [ ] Build: 0 warnings, 0 errors (`-warnaserror`).
- [ ] All tests pass (currently **81**).
- [ ] InspectCode: 0 findings (solution and library project).
- [ ] Version bumped in both projects and matching `WhatsNew.md` section added.
- [ ] READMEs updated when behavior/requirements changed.
- [ ] Local `.nupkg` validated.
- [ ] `ci.yml` and `codeql.yml` green on the release commit.
- [ ] Tag `v<version>` pushed; `release.yml` green.
- [ ] NuGet shows `<version>`; GitHub release has `LibFuseSharp.<version>.nupkg` and notes.
- [ ] Security features remain enabled (Dependabot, secret scanning/push protection, CodeQL,
      dependency review, private vulnerability reporting).
