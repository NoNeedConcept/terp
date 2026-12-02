using Akka.Actor;
using Akka.Hosting;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Terp.Akka.Hosting;
using Terp.Hosting;

namespace Terp.Akka.Tests.Hosting;

public sealed class ActorSystemSetupTests
{
    public sealed class TestActorSystemSetup(string name = "test-system") : ActorSystemSetup
    {
        protected override string ActorSystemName => name;

        protected override void BuildSystem(AkkaConfigurationBuilder builder, IServiceProvider serviceProvider)
        {
        }
    }

    [Fact(Timeout = 30000)]
    public async Task Setup_ValidSetup_RegistersActorSystemAvailableOnStart()
    {
        var builder = Host.CreateApplicationBuilder();
        builder.Setups().Add(new TestActorSystemSetup());
        using var host = builder.Build();

        await host.StartAsync(TestContext.Current.CancellationToken);

        Assert.Equal("test-system", host.Services.GetRequiredService<ActorSystem>().Name);
        await host.StopAsync(TestContext.Current.CancellationToken);
    }

    [Fact]
    public void Setup_SecondActorSystemSetup_ThrowsInvalidOperationException()
    {
        var builder = Host.CreateApplicationBuilder();
        builder.Setups().Add(new TestActorSystemSetup("first"));

        var ex = Assert.Throws<InvalidOperationException>(
            () => builder.Setups().Add(new TestActorSystemSetup("second")));

        Assert.Contains("second", ex.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void Setup_SameContainerAppliedTwice_ThrowsInvalidOperationException()
    {
        var builder = Host.CreateApplicationBuilder();
        var container = new TestActorSystemSetup();
        builder.Setups().Add(container);

        var ex = Assert.Throws<InvalidOperationException>(() => builder.Setups().Add(container));

        Assert.Multiple(
            () => Assert.Contains("already registered", ex.Message, StringComparison.Ordinal),
            () => Assert.Contains("'test-system'", ex.Message, StringComparison.Ordinal));
    }

    public static TheoryData<string> ValidNames =>
    [
        "a",
        "1abc",
        "A",
        "9",
        "my-system",
        "my-system-2",
        "trailing-",
        "UPPER-lower-123",
        "a--b",
    ];

    public static TheoryData<string> InvalidNames =>
    [
        "",
        " ",
        "  ",
        "-leading-dash",
        "-",
        "_leading-underscore",
        "my-system_2",
        "trailing_",
        "has space",
        "has/slash",
        "dot.ted",
        "umlaut-ä",
        "ä",
        "tab\tname",
        "with:colon",
        "with@at",
        "٣",
    ];

    [Theory(Timeout = 30000)]
    [MemberData(nameof(ValidNames))]
    public async Task Setup_ValidActorSystemName_StartsActorSystemUnderThatName(string name)
    {
        var builder = Host.CreateApplicationBuilder();
        builder.Setups().Add(new TestActorSystemSetup(name));
        using var host = builder.Build();

        await host.StartAsync(TestContext.Current.CancellationToken).ConfigureAwait(true);

        Assert.Equal(name, host.Services.GetRequiredService<ActorSystem>().Name);
        await host.StopAsync(TestContext.Current.CancellationToken).ConfigureAwait(true);
    }

    [Theory]
    [MemberData(nameof(InvalidNames))]
    public void Setup_InvalidActorSystemName_ThrowsArgumentException(string name)
    {
        var builder = Host.CreateApplicationBuilder();

        var ex = Assert.Throws<ArgumentException>(() => builder.Setups().Add(new TestActorSystemSetup(name)));

        Assert.Equal("name", ex.ParamName);
    }

    [Fact]
    public void Setup_NullActorSystemName_ThrowsArgumentException()
    {
        var builder = Host.CreateApplicationBuilder();

        var ex = Assert.Throws<ArgumentException>(() => builder.Setups().Add(new TestActorSystemSetup(null!)));

        Assert.Equal("name", ex.ParamName);
    }

    [Fact]
    public void Setup_InvalidActorSystemName_MessageNamesTheAllowedCharacters()
    {
        var builder = Host.CreateApplicationBuilder();

        var ex = Assert.Throws<ArgumentException>(() => builder.Setups().Add(new TestActorSystemSetup("my-system_2")));

        Assert.StartsWith(
            "Invalid actor system name 'my-system_2': only ASCII letters, digits and '-' are allowed, and it must start with a letter or digit.",
            ex.Message,
            StringComparison.Ordinal);
    }

    [Theory]
    [MemberData(nameof(InvalidNames))]
    public void ActorSystemCreate_InvalidActorSystemName_AkkaRejectsTheSameNames(string name)
    {
        var ex = Assert.Throws<ArgumentException>(() => ActorSystem.Create(name));

        Assert.Equal("name", ex.ParamName);
    }

    [Fact]
    public void Setup_NullServices_ThrowsArgumentNullException()
    {
        var environment = Host.CreateApplicationBuilder().Environment;

        var ex = Assert.Throws<ArgumentNullException>(() => new TestActorSystemSetup().Setup(null!, new SetupContext(new ConfigurationBuilder().Build(), environment)));

        Assert.Equal("services", ex.ParamName);
    }

    private sealed class EchoActor : ReceiveActor
    {
        public EchoActor()
        {
            ReceiveAny(m => Sender.Tell(m));
        }
    }

    private sealed class EchoMarker;

    private sealed class ActorRegisteringSetup : ActorSystemSetup
    {
        public IServiceProvider? Provider { get; private set; }

        protected override string ActorSystemName => "building";

        protected override void BuildSystem(AkkaConfigurationBuilder builder, IServiceProvider serviceProvider)
        {
            Provider = serviceProvider;
            builder.WithActors((system, registry, _) =>
                registry.Register<EchoMarker>(system.ActorOf(Props.Create(() => new EchoActor()), "echo")));
        }
    }

    [Fact(Timeout = 30000)]
    public async Task Setup_BuildSystem_ReceivesTheHostProviderAndConfiguresTheSystem()
    {
        var setup = new ActorRegisteringSetup();
        var builder = Host.CreateApplicationBuilder();
        builder.Setups().Add(setup);
        using var host = builder.Build();

        await host.StartAsync(TestContext.Current.CancellationToken);

        Assert.Multiple(
            () => Assert.Equal("echo", host.Services.GetRequiredService<IActorRegistry>().Get<EchoMarker>().Path.Name),
            () => Assert.NotNull(setup.Provider));
        await host.StopAsync(TestContext.Current.CancellationToken);
    }
}
