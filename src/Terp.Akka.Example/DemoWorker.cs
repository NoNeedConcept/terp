using Akka.Actor;
using Akka.Hosting;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace Terp.Akka.Example;

internal sealed class DemoWorker(ActorSystem system, IActorRegistry registry, IHostApplicationLifetime lifetime,
    ILogger<DemoWorker> logger, TimeProvider timeProvider) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        var greeter = await registry.GetAsync<GreeterActor>(stoppingToken).ConfigureAwait(false);   // waits until the actor system has started
        var reply = await greeter.Ask<Done>(new Greet("Terp"), TimeSpan.FromSeconds(5), stoppingToken).ConfigureAwait(false);
        logger.LogInformation("Greeter says: {Reply}", reply.Result);

        // The backoff supervisor restarts the failing child with growing delays (100ms, 200ms, 400ms, ...).
        var result = new TaskCompletionSource<string>(TaskCreationOptions.RunContinuationsAsynchronously);
        var flaky = system.ActorOf(Props.Create(() => new FlakyActor(result))
            .BackoffOnFailure("flaky", TimeSpan.FromMilliseconds(100), TimeSpan.FromSeconds(1), randomFactor: 0.1));

        // Keep poking until the child is back and finally succeeds (messages during a backoff go to dead letters).
        using var timeout = CancellationTokenSource.CreateLinkedTokenSource(stoppingToken);
        timeout.CancelAfter(TimeSpan.FromSeconds(20));
        using var pokes = new PeriodicTimer(TimeSpan.FromMilliseconds(300), timeProvider);
        while (!result.Task.IsCompleted && !timeout.IsCancellationRequested)
        {
            flaky.Tell(new Run());
            var tick = pokes.WaitForNextTickAsync(timeout.Token).AsTask();
            await Task.WhenAny(result.Task, tick).ConfigureAwait(false);
        }

        logger.LogInformation("Flaky actor {Result}", result.Task.IsCompleted ? await result.Task.ConfigureAwait(false) : "never succeeded");

        lifetime.StopApplication();
    }
}
