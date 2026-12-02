---
title: Stream supervision
description: Let a long-lived Akka.Streams stream continue after a failing element, with the failure logged.
---

# Stream supervision

`StreamSupervisionExtensions` (package `Terp.Akka`) provides `ResumeOnError` for `Source` and `Flow`. When a stage throws, the failing element is dropped, the stage state is preserved and the stream continues. The materialized value of the source or flow is preserved.

There are two overloads:

- `ResumeOnError(log)` makes dropped elements visible: every failure is logged, transient exceptions (`AskTimeoutException`, `OperationCanceledException`, `TimeoutException`, `HttpRequestException`) as a warning, all others as an error. A single-element `AggregateException` is unwrapped first.
- `ResumeOnError()` drops the element without logging.

```csharp
using Akka.Event;
using Terp.Akka;
```

```csharp
var log = Context.GetLogger();

Source.From(readings)
    .Select(Parse)
    .ResumeOnError(log)
    .RunWith(Sink.ForEach<Reading>(Apply), Context.Materializer());
```

Pass the actor's `ILoggingAdapter` once, when the stream is built. Use it for long-lived streams where one bad element must not end the stream. Inside stages keep logging with the `.Log(...)` operator.

Prefer the overload that logs: a stream that drops elements without a trace hides data loss and bugs. Do not rebuild the silent form with `Deciders.ResumingDecider` or `Directive.Resume`, and do not use `Recover` or `RecoverWithRetries` to swallow a failure without logging it.
