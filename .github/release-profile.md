---
schema: "1"
process: "publish-a-release"
skill-version: "1.0.0"
updated: "2026-12-18"
---

# Release profile: CommunityToolkit/Maui.Markup

The team's release process for CommunityToolkit.Maui.Markup, used by the `maui-toolkit-release` skill. A value marked `[confirm]` is asked at the next run.

## Packages and tags

| Package | Version group | Tag pattern | Title pattern | Latest | Notes also listed in | Path globs |
|---|---|---|---|---|---|---|
| CommunityToolkit.Maui.Markup | Markup | `X.Y.Z` (bare, no `v`) | `vX.Y.Z: <Headline>` | yes | | `src/CommunityToolkit.Maui.Markup/**`, `src/CommunityToolkit.Maui.Markup.SourceGenerators/**`, `src/CommunityToolkit.Maui.Markup.SourceGenerators.Internal/**`, `src/CommunityToolkit.Maui.Markup.Analyzers*/**` |

The source generator ships inside the package; it is not a separate package. So do the analyzer and its code fixes that Markup#553 adds. `SourceGenerators.Internal` isn't packed, but the methods and XML docs it generates ship in the DLL. The old tags `v8.0.0` and `v1.0.0-pre1` are not the pattern.

Shared build files that count for the package: `Directory.Build.props`, `Directory.Build.targets`, `Directory.Packages.props`, `global.json`.

## Versioning

- Rules: major for a new .NET target framework, a raised MAUI minimum or a breaking API change; minor for features; patch for fixes and dependency floors.
- A change of behavior without an API break: a maintainer decides whether it gets the `breaking change` label and needs a major. That depends on the impact on existing apps, and on whether it is a bug fix that only affects apps that used the library incorrectly. If it has no label, ask before you classify it. The notes list it either way, with what to do.
- Version source: `tag`; changelog: none. CI sets the package version from the tag. The `Version` in the csproj (`1.0.0-pre1`) is a placeholder.
- Cadence so far: one major per .NET major (November), a mid-year release for .NET compatibility, patches as needed.
- Non-tag builds are `99.0.0-preview<run number>`.

## Classification evidence

- ApiCompat on the single `net11.0` target framework against nuget.org. It is not in CI; run it by hand each round.
- Dependency diff of the nuspec (`Microsoft.Maui.Controls` floor) and the Roslyn minimum for the source generator.
- Known item for the next release: `main` has `MauiPackageVersion` 11.0.20, while the published 9.0.0 nuspec depends on `Microsoft.Maui.Controls` 11.0.0. The next release raises the MAUI floor. That is a Setup break: apps from the template pin the older version and fail restore with NU1605. Write a Setup bullet with the exact `PackageReference`.
- Before the next release, `main` must use .NET MAUI 11.0.30 or later (`MauiPackageVersion` in `Directory.Build.props`). It fixes two bugs that Markup doesn't work around: a `Picker` writes null to its source while its list is empty (dotnet/maui#42625), and a null `Color` for a border's stroke or a shadow's brush crashes the app (dotnet/maui#42628). If `main` is older, stop and raise it first. Delete this line after that release.
- The `MauiCommunityToolkitPackageVersion` dependency is used only by the sample and tests, so it does not gate a Markup release. Check that a pending Dependabot bump for it has merged anyway.

## Release notes

- Layout: by feature, like CommunityToolkit.Maui: the opening line, the hint line, an intro with highlights, then the by-feature section (one `<details>` per feature area), What's Changed, Housekeeping, New Contributors and the Full Changelog line.
- Opening line: a catchy, fun celebration, written fresh for each release and never a copy of an earlier one.
- Footer (team rule), after the Full Changelog line and one blank line: `🤖 Generated with help from [<agent>](<agent link>) (<model>)`. Each maintainer fills in their own agent, link and model through their personal preferences. Release notes carry no opener.
- Dependabot PRs go under Housekeeping.
- Hint line, plain text: `(Scroll down to see Updates, Bug Fixes and Breaking Changes by Feature)`. The wording names only what the release has.
- Release v9.0.0 used GitHub's generated "What's Changed" under hand-written "Breaking Changes" and "Notes" sections. The by-feature layout replaces it from the next release.

## Checks

- Always: GitHub render, tag balance, every PR listed, compare link, docs links and anchors, samples compile.

## Docs

- Docs repo: `MicrosoftDocs/CommunityToolkit`, pages under `docs/maui/markup/`. URL rule: `https://learn.microsoft.com/dotnet/communitytoolkit/=docs/{path}.md`.
- One combined docs PR per round: with the toolkit's docs when Markup ships together with the toolkit, otherwise for Markup alone. Drafts of the same release change the same sentences, so check the combined text against the code, also where Git reports no conflict. Patch releases usually need no docs change.
- Draft until the release is created.
- Pages are organized by control, layout and topic. Check each docs PR against `.github/instructions/docs.instructions.md`: the right pages, the format, samples that compile and run. Release notes link to those pages, never to the old `markup/extensions/...` addresses.

## Before release

- Unit tests and the sample build are green. There are no device tests.
- Build a new-template app with the CI-built package before publishing (standard check).

## CI gate

- The `Build` run (`dotnet-build.yml`) at the target commit is green. It builds on Windows and macOS (Xcode), runs unit tests with coverage, and packs.
- A merge to the default branch cancels the previous run.

## Publish

- Publish trigger: `push tag`. No workflow creates the release: creating it creates the tag, and the tag build follows.
- An Announcements discussion titled like the release.

## After publish

- The tag build signs the package, then the `release` job waits at the `nuget-release-gate` environment. Approver: Gerald Versluis (@jfversluis) approves the NuGet publish at the gate and merges the docs PR. Order: create the release; mark the docs PR ready and post closing comments (if there is a docs PR); then tag him on the discussion once the run is `waiting`.
- Coverage celebration on every release, on the release discussion, in CommunityToolkit.Maui's layout: the top comment with the package, a reply with the analyzer, code fixes and source generator, then the final reply with the scale line and "How this report is made". The source is the `code-coverage-report` artifact (`summary.md`) of the `Build` run at the target. Markup#553 (open on 2026-12-18) adds that artifact; before it merges, CI writes coverage only to the job summary.
- After approval: check nuget.org versions and dependencies, and build a new-template app with the published package.
- After the docs merge: check the Learn pages are live and the notes' links resolve.
- Watch new issues that mention the new version for a few days. For a major, list open PRs labeled `breaking change`.

## Next time

- Before the next release: check that Markup#553 has merged and the target's `Build` run has the `code-coverage-report` artifact; if not, add the artifact first. The first time, check the output of `split-coverage.py` (`--strip-prefix "CommunityToolkit.Maui.Markup."`) against the report.

## Last round

- None run by the skill. The first run starts from 9.0.0 (2026-11-10, "v9.0.0: Update for .NET 11").

## Decisions

- 2026-12-17: profile drafted from the repo's past releases and workflow.
- 2026-12-18: Gerald is the approver and docs merger; by-feature notes, robot footer, Dependabot under Housekeeping, titles `vX.Y.Z: <Headline>`; no coverage post until CI uploads a coverage report; standard after-publish checks.
- 2026-12-18: the notes get the same opening line, hint line and by-feature section as CommunityToolkit.Maui; coverage celebration on every release, starting once CI uploads the report.
