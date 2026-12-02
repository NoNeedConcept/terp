using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Terp.Akka.Example;
using Terp.Hosting;

var builder = Host.CreateApplicationBuilder(args);

builder.Setups()
    .Add<ExampleServicesSetup>()
    .Add<ExampleActorSystem>();

using var host = builder.Build();

host.Services.GetRequiredService<IHostApplicationLifetime>().ApplicationStopping
    .Register(() => Console.WriteLine("Stopping: the actor system shuts down with the host"));

await host.RunAsync().ConfigureAwait(false);
