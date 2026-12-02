# AGENTS.md

## Project

Terp – a monorepo of small .NET foundation libraries by [NoNeedConcept](https://github.com/NoNeedConcept).
Two NuGet packages (`Terp`, `Terp.Akka`), sharing one version, released via release-please.
Documentation at [terp.noneedconcept.org](https://terp.noneedconcept.org).

## Conventions reference

Anvil (https://anvil.st0o0.net) is binding for all C# in this repository. It is a requirement, not background reading.

- Index of pages: https://anvil.st0o0.net/llms.txt (full text: https://anvil.st0o0.net/llms-full.txt)
- Look conventions and library docs up with the `snotra` MCP tools (`search_docs`, `read_page`, `list_pages`) before fetching URLs; the sources are listed in `.snotra.json`.
- Read the matching Anvil page before writing or changing code in an area. If the `anvil` Claude Code plugin is installed it hands the page over on the first edit per topic; otherwise read it yourself.
- When delegating C# work to a subagent, state in the prompt that Anvil is binding.

Below are Terp-specific extensions and overrides. When a rule here conflicts with Anvil, this file wins.

## Hard rules

These rules are binding and repeat the most-violated parts of Anvil. They are not the whole of Anvil: read the matching page (snotra `read_page`) before working in an area.

### Always

- Every new enum starts with `Unknown = 0`; every member of a persistence enum has an explicit `int` value that is never changed, reused or reordered.
- Convert between enum types only with an exhaustive `switch` expression whose `_ => throw new ArgumentOutOfRangeException(...)` arm covers `Unknown`; never `(Target)(int)source`.
- Never use `string` for a value from a known finite set and never call `.ToString()` on an enum in a response.
- Never add `<NoWarn>` or `#pragma warning disable`; fix the code. Do not modify `.editorconfig` (it is the unmodified .NET default plus three settings) and do not suppress anything. The build stays at 0 warnings; run `dotnet format` after editing `.cs` files.
- Add and remove packages only with `dotnet add package` / `dotnet remove package`, never by editing `.csproj` or `Directory.Packages.props` by hand.
- No `async void`, `.Result` or `.Wait()`; pass a `CancellationToken` through wherever the signature allows one; inject `TimeProvider`, never read `DateTime.Now` / `DateTime.UtcNow`.
- Tests assert the exact value (never only "not null" or "did not throw"), never use `Thread.Sleep` / `Task.Delay`, and pass `TestContext.Current.CancellationToken`.

Details: `/csharp/coding-standards/`, `/csharp/async-patterns/`, `/csharp/type-design/`, `/csharp/enum-conventions/`, `/testing/philosophy/`, `/testing/assertions/`, `/getting-started/project-scaffolding/`.

### Akka.NET

- Domain state lives in its own `sealed class <Actor>State` (never as fields on the actor), mutated only through `Apply(...)` overloads; reply with `GetSnapshot()`, never the state object.
- Never pass `IActorRef` as a constructor parameter; resolve actors with `Context.GetActor<TMarker>()` or `IActorRegistry`, and create actors with DI dependencies via `resolver.Props<T>()` (children: `Context.ResolveChildActor<T>(name)`).
- Use `PipeTo(Self, success:, failure:)` with a project-owned `XxxFailed(Exception Cause)` record; never `ContinueWith`.
- Akka.Streams: check the built-in stages first (for asking an actor the `.Ask<T>(actor, timeout)` stage); write a custom `GraphStage` or `SelectAsync` + `actor.Ask` only when no built-in stage does the job.
- Akka.Streams: stage lambdas use only their parameters and injected services; never close over actor fields, `Context`, `Sender` or other mutable state. A stream continues after a failing element only via `.ResumeOnError(log)`; never a silent resume strategy.
- Persistence: snapshot only `_state.GetPersistenceState()` at an interval (`LastSequenceNr % SnapshotInterval == 0`), never unconditionally; persistence DTOs are extend-only records. Never call `Persist`/`PersistAll` inside a `DeferAsync` callback: the events are written, but commands are no longer stashed and the actor stops processing commands afterwards.
- A backoff supervisor is optional; if a persistent actor is wrapped, use `BackoffOnStop`, never `BackoffOnFailure`; shard and region entities are never wrapped.
- Actors log with `ILoggingAdapter` (`Context.GetLogger()`), never `ILogger`; test actors with `TestProbe`s and never mock actors.

Details: `/akka/actor-design/`, `/akka/state-management/`, `/akka/messaging/`, `/akka/persistence/`, `/akka/streams/`, `/akka/supervision/`, `/akka/cluster/`, `/testing/actor-testing/`, `/observability/logging/`.

## Solution structure

```
src/
  Terp.slnx
  Terp/                      # Foundation helpers incl. host setups and startup gates (NuGet package, folder Hosting = namespace Terp.Hosting)
  Terp.Akka/                 # Akka.NET helpers on Akka.Hosting (NuGet package; subfolders Hosting/ and Entities/ map to namespaces)
  Terp.Tests/ Terp.Akka.Tests/  # Unit tests
  Terp.Example/ Terp.Akka.Example/  # Runnable demo apps (IsPackable=false, not shipped); Terp.Example is the Native AOT proof (PublishAot)
```

Namespaces: `Terp` has `Terp.Diagnostics` (metrics helpers: `TimerScope`, `TimeAsync`/`HistogramTimerExtensions`, `TerpHttpMetricsHandler`), `Terp.Resilience`, `Terp.Network`,
`Terp.Threading` (`AsyncLock`, `AsyncLockScope`),
`Terp.Hosting` (`ISetup`, `ISetup<T>`, `SetupContext`, `SetupExtensions`, `ApplicationSetupExtensions`) and `Terp.Hosting.Gates` (`IStartupGate`, `AddStartupGate`).
A typical host needs `using Terp.Hosting;` plus `Terp.Hosting.Gates` at most.
`Terp.Akka` holds registry lookups, resolve extensions, backoff helpers, context extensions, `Option<T>` matching and `IWithEntityId`.
`Terp.Akka.Hosting` holds `ActorSystemSetup`, `IActorRegistration` (modular actor topology) and `ActorRegistrationExtensions`.
`Terp.Akka.Entities` holds `EntityRegionActor` (child-per-entity routing with passivation, `Passivate`, `IEntityMessageExtractor`, `WithEntityRegion<TKey>`), `EntityIdExtractor`, `EntityRegionOptions` and `EntityRegionExtensions`.
There are exactly two packages (`Terp` <- `Terp.Akka`); new functionality goes into one of them.

## Build & test

The build command runs from the repo root; `dotnet test` and `dotnet format` (which use `Terp.slnx` without a path) run from `src/`:

```powershell
dotnet build src/Terp.slnx   # add -p:ContinuousIntegrationBuild=true to treat warnings as errors like CI
dotnet test --solution Terp.slnx   # run from src/ (global.json selects Microsoft.Testing.Platform)
```

Always use the solution file, never individual csproj files.

## Guardrails

- **Central Package Management.** All package versions live in
  `src/Directory.Packages.props`. Do not add `Version=` attributes in csproj files.
- **Shared version.** Both packages share one version via release-please (`".": "<version>"` in `.release-please-manifest.json`). CI passes `/p:Version=...` to the build. Never write a version into a csproj or props file.
- **Dependency-light.** `Terp` depends on the Microsoft.Extensions
  *abstractions* only (Hosting.Abstractions, Logging.Abstractions; DI.Abstractions
  transitively). No ASP.NET Core reference, no `FrameworkReference`, no concrete
  Microsoft.Extensions.Hosting in library code (it is a test-only package). Do not add
  NuGet packages without good reason; these are libraries consumed by others.
- **Hosting.** Startup gates are registered only via `services.AddStartupGate...` or `AddSingleton<IStartupGate>`; there is no builder-level overload, no options and no lifecycle-hook API (use `IHostApplicationLifetime` / `IHostedLifecycleService`). `ActorSystemSetup` allows one actor system per host.
- **Conventional Commits** are enforced by commitlint (base CI/commit rules: see Anvil conventions).
- **Minimum versions.** Library dependencies in `src/Directory.Packages.props` use
  `[x.y.z,)` floors; Renovate must not raise them. Raise a floor only when the code
  needs a newer API. A `ProjectReference` between Terp packages packs as `>=` the
  referenced version. Both packages are always released together with the same version.
- **Public API.** The public API of `Terp` and `Terp.Akka` is pinned by Microsoft.CodeAnalysis.PublicApiAnalyzers
  (`PublicAPI.Shipped.txt` / `PublicAPI.Unshipped.txt` next to each csproj). A new public member goes into
  `PublicAPI.Unshipped.txt` (IDE code fix or `dotnet format analyzers --diagnostics RS0016`). Removing or changing a shipped
  member is a breaking change: it needs a `*REMOVED*` entry and a `feat!:` / `fix!:` commit so release-please bumps the major
  version. At release the unshipped entries move to `PublicAPI.Shipped.txt`. Standing owner rule: the public API stays exactly as it is;
  no removals, renames, `[Obsolete]` markings or new members unless the owner asks for it.

## Setups (namespace Terp.Hosting, in Terp)

- `ISetup` is a marker; `ISetup<in TTarget>` has one method, always `Setup(TTarget target, SetupContext context)`. A class implements it once per target.
  The target is what may be changed, `SetupContext` is read-only (`Configuration`, `Environment`). Classes are named `XxxSetup`.
- Which `ISetup<T>` for what: `IConfigurationManager` (configuration sources), `ILoggingBuilder`, `IServiceCollection`, `IMetricsBuilder`,
  `IHostApplicationBuilder` / `WebApplicationBuilder` (full builder access, explicit exception), `WebApplication` / any `IHost` (after `Build()`, `app.Setup(...)`).
- Ordering: `builder.Setup(s)` runs immediately, in call order. Inside one setup the targets run in a fixed internal order: configuration, logging, services, metrics, builder.
  There are no public phase numbers, no discovery (`SetupAll*`, source generator) and no `[SetupOrder]`/`[SetupIgnore]`; setups are listed explicitly. Discovery, a generator and
  the target registry (`AddSetupTarget`) exist on branch `archive/generator` and can return if a real need appears.
- Dispatch is pure pattern matching (`setup is ISetup<IServiceCollection>` ...; the builder target is `ISetup<TBuilder>` with the static receiver type, so contravariance makes
  `ISetup<IHostApplicationBuilder>` fit every builder). It is reflection-free and trim/AOT-safe; do not add reflection. `Terp.Example` publishes with Native AOT and 0 warnings to prove it.
  A setup matching no target throws `InvalidOperationException`; a mismatching extra builder target next to a matching one cannot be detected without reflection and is ignored (tested).
- Startup gates (`Terp.Hosting.Gates`): `IStartupGate`, `AddStartupGate<T>()`, `AddStartupGate(name, check)`; one internal hosted service polls the open gates in `StartingAsync` with `Terp.Resilience.Backoff`
  and fixed constants (1 s initial, 30 s max, 10 s per check). No options.
- `ActorSystemSetup` (`Terp.Akka.Hosting`, abstract, `ISetup<IServiceCollection>`) owns the one actor system: abstract `ActorSystemName` (validated eagerly) and `BuildSystem(AkkaConfigurationBuilder, IServiceProvider)`.
  Domain actors are added in `BuildSystem`. Libraries declare actors via `IActorRegistration` (`Terp.Akka.Hosting`, registered as `AddSingleton<IActorRegistration>` or `AddActorRegistration<T>()`);
  the host dispatches them with `builder.ApplyRegistrations(provider)` at the desired point in `BuildSystem`. There are no general contributor setups for `ISetup<T>` targets.

## C# conventions

`.editorconfig` is authoritative; violations are build warnings, and CI (`GITHUB_ACTIONS` /
`ContinuousIntegrationBuild`) turns all warnings into errors. Fix warnings locally with
`dotnet format Terp.slnx` and check with `dotnet format Terp.slnx --verify-no-changes` (both from `src/`).

Base rules: see Anvil C# Conventions. Additional Terp rules:

- Primary constructors only for pure forwarders.
- DTOs and options are immutable records / `init` properties; a mutable class only for `IOptions`-bound configuration.
- `ArgumentNullException.ThrowIfNull` on all public parameters.
- XML docs on all public API (`summary`, `param`, `exception`); `<inheritdoc />` for implementations.
- `ConfigureAwait(false)` in library code, examples and tests (a convention checked in review; the default `.editorconfig` does not enforce CA2007; where a test must resume on its context use `ConfigureAwait(true)`).
- Helpers without state are `static` classes (CA1052); types are `sealed` by default (CA1852).
- Test classes: `XxxTests`, `public sealed`, file name = class name; async tests use `TestContext.Current.CancellationToken`.
- Warnings are errors in CI. Never suppress them: no `#pragma`, no `.editorconfig` changes.
- Do not add analyzer NuGet packages except `Microsoft.CodeAnalysis.PublicApiAnalyzers` (public API pinning); the SDK analyzers (`AnalysisLevel` `latest-recommended`) are enough otherwise.
- Enum-to-string: explicit `switch` with `ArgumentOutOfRangeException` default, not `ToString().ToLower()`.

## Akka conventions

Base rules (actor design, messaging, persistence, state management): see Anvil Akka.NET conventions. Apply when writing actors in `Terp.Akka` or consumer projects.
Message naming: see Anvil Akka.NET conventions. Additional Terp rules:

- **Passivation**: entity sends `Context.Parent.Tell(Passivate.Instance)` (or `Passivate(customStopMessage)`) to its parent region.
- `EventStream.Subscribe` is allowed only in tests.
- Resolve actors via `Context.GetActor<T>()` / `TryGetActor<T>()`.

## Metrics conventions

Base metrics pattern (one meter per domain, naming, tags): see Anvil Observability conventions. Additional Terp rules:

- Use `histogram.TimeAsync(...)` for async timing; `histogram.StartTimer(...)` for sync or cross-message timing.

## Test assertion conventions

Base assertion and test philosophy rules: see Anvil Testing conventions. Terp-specific patterns:

- Test method names: `Method_Scenario_ExpectedResult` (PascalCase, FunkArr style, e.g. `PostResourceAsync_SuccessResponse_ReturnsIdAndName`).
- Bounded waits: `TaskCompletionSource` + `WaitAsync`, `AwaitAssert`, `ExpectMsg`.
- Actor tests: collaborators as `CreateTestProbe()` registered via `ActorRegistry.For(Sys).Register<T>(probe)`.
- State records are tested as plain unit tests, separate from actor message-routing tests.

## CI

- `TreatWarningsAsErrors` is enabled unconditionally in `src/Directory.Build.props`, locally and in CI.
  `ContinuousIntegrationBuild=true` (set automatically on GitHub Actions) only adds deterministic-build settings; `-p:ContinuousIntegrationBuild=true` (use `-p:`, not `/p:`, in Git Bash) reproduces CI.
- `EnforceCodeStyleInBuild` is on, so code-style rules from `.editorconfig` (IDE*) fail the CI build too.
- Documentation file: `src/Directory.Build.props` sets `GenerateDocumentationFile=true` for every project; the two test projects (`Terp.Tests`, `Terp.Akka.Tests`) turn it off in their csproj, the example projects keep it on. Nowhere is CS1591 silenced: `src/.editorconfig` is the unmodified .NET default plus three settings, and the repository-root `.editorconfig` relaxations for `**.Tests` and `**.Example` are not applied to `src/**`, because `src/.editorconfig` sets `root = true`. CS1591 does not fire in the examples because their types are `internal`. CA2007 and the naming/type rules above (`ConfigureAwait`, `static` helpers, `sealed` types) are conventions checked in review, not build-enforced.
- `.github/workflows/extra-ci.yml` publishes `Terp.Example` with Native AOT on every pull request, so trim/AOT warnings in `Terp` fail CI.
  The shared `dotnet-ci.yml` only builds, tests and formats, it does not run ILC. Locally this needs the MSVC toolchain (a VS developer shell on Windows).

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

`release-please-config.json` pins `"release-as": "0.1.0"`, so the first release PR proposes 0.1.0 regardless of the commit history.
After merging it, remove the `"release-as"` line (commit `ci: remove release-as after first release`). Otherwise release-please keeps proposing 0.1.0.

Symbols are embedded in the assemblies (`DebugType` embedded, SourceLink via `PublishRepositoryUrl`/`EmbedUntrackedSources`), so there is no separate `.snupkg`.
The package README is the root `README.md`, packed by `src/Directory.Build.props` for every packable project.

## Brand

Colour: Mud `#C98B2B`, Mud deep `#8F5F14`, Ink `#1A1813`, Paper `#F3EFE6`.
Type: Geist (headings/body), Geist Mono (code). Both bundled with the docs site.
The full CI design kit (mark, NuGet icons, favicons, README headers, social preview) lives in `docs/brand/`;
see `docs/brand/BRAND.md` for usage rules. Each NuGet package has its own icon in its project directory.
