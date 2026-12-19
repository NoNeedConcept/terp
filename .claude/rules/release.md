---
paths:
  - ".github/workflows/release.yml"
  - "release-please-config.json"
  - ".release-please-manifest.json"
---

# Release setup

## Release setup (one-time)

Publishing uses NuGet trusted publishing (OIDC), the same as Signal.Bot and WebSocket.Rx. The publish job lives in `release.yml` itself
(the OIDC `job_workflow_ref` must match the policy), so no API key is stored.

1. GitHub: create the environment `nuget` (Settings, Environments) and the repository secret `NUGET_USER` (the NuGet.org user name that owns the policy).
2. NuGet.org: create a trusted publishing policy for the owner account with repository `NoNeedConcept/terp`, workflow `release.yml`, environment `nuget`.
   Do this for both package IDs `Terp` and `Terp.Akka`. If NuGet.org does not allow a policy before the package ID exists, the first push of each package needs a
   one-off API key instead: add a repository secret `NUGET_API_KEY` (scope Push, glob `Terp*`) and temporarily pass it as `--api-key` in the `Push released packages to NuGet`
   step in place of the `NuGet/login` output; switch back once the policies exist.
3. GitHub: allow Actions to create pull requests (Settings, Actions, General, Workflow permissions) so release-please can open its PRs.
4. If `main` is protected, the release-please PRs must be mergeable by you (required checks `dotnet` and `commits` run on them like on any PR).

### First release (0.1.0)

The first release (0.1.0) is done: `release-please-config.json` no longer contains `"release-as"` and `.release-please-manifest.json` is past 0.1.0. Do not re-add `"release-as"`.

Symbols are embedded in the assemblies (`DebugType` embedded, SourceLink via `PublishRepositoryUrl`/`EmbedUntrackedSources`), so there is no separate `.snupkg`.
The package README is the root `README.md`, packed by `src/Directory.Build.props` for every packable project.
