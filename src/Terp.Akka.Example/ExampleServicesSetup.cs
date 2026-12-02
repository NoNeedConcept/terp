using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Terp.Akka.Hosting;
using Terp.Hosting;

namespace Terp.Akka.Example;

internal sealed class ExampleServicesSetup : ISetup<ILoggingBuilder>, ISetup<IServiceCollection>
{
    public void Setup(ILoggingBuilder logging, SetupContext context)
    {
        logging.ClearProviders().AddSimpleConsole(o => o.SingleLine = true);
    }

    public void Setup(IServiceCollection services, SetupContext context)
    {
        services.TryAddSingleton(TimeProvider.System);
        services.AddSingleton<IGreeter, Greeter>();     // dependency injected into the actor
        services.AddActorRegistration<GreeterActorRegistration>();
        services.AddHostedService<DemoWorker>();
    }
}
