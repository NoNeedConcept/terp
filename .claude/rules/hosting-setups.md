---
paths:
  - "src/Terp/Hosting/**"
  - "src/Terp.Akka/Hosting/**"
  - "src/Terp.Example/**"
  - "src/Terp.Akka.Example/**"
---

# Hosting setups

## Setups (namespace Terp.Hosting, in Terp)

- `ISetup` is a marker; `ISetup<in TTarget>` has one method, always `Setup(TTarget target, SetupContext context)`. A class implements it once per target.
  The target is what may be changed, `SetupContext` is read-only (`Configuration`, `Environment`). Classes are named `XxxSetup`.
- Which `ISetup<T>` for what: `IConfigurationManager` (configuration sources), `ILoggingBuilder`, `IServiceCollection`, `IMetricsBuilder`,
  `IHostApplicationBuilder` / `WebApplicationBuilder` (full builder access, explicit exception), `WebApplication` / any `IHost` (after `Build()`, `app.Setups().Add(...)`).
- Ordering: `builder.Setups().Add(s)` runs immediately, in call order. Inside one setup the targets run in a fixed internal order: configuration, logging, services, metrics, builder.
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
