using Marv.Core;
using Marv.Core.Events;
using Marv.Core.Platform;
using Marv.Plugins.IdleRpg.Engine;
using Marv.Testing;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using NSubstitute;
using Xunit;

namespace Marv.Plugins.IdleRpg.Tests;

/// <summary>
/// Integration tests exercising the plugin through the Marv.Testing harness.
/// These tests verify the full wiring of event dispatch and command handling.
/// </summary>
public class IntegrationTests
{
    private static PluginTestHarness<IdleRpgPlugin> CreateHarness()
    {
        var config = new IdleRpgConfig
        {
            BotChan = "#test",
            RpBase = 600,
            VoiceOnLogin = true,
            DetectSplits = true,
            AutoLogin = false,
            WriteQuestFile = false,
        };

        var bot = MockBot.Create("IdleBot");

        var monitor = Substitute.For<IOptionsMonitor<IdleRpgConfig>>();
        monitor.CurrentValue.Returns(config);

        var marvConfig = Options.Create(new MarvConfiguration { Nick = "IdleBot" });

        return PluginTestHarness<IdleRpgPlugin>.Create(
            services =>
            {
                services.AddSingleton(monitor);
                services.AddSingleton(marvConfig);
            },
            bot);
    }

    [Fact]
    public async Task Register_Via_Harness()
    {
        var harness = CreateHarness();
        var bot = harness.Bot;

        var ctx = CommandContextBuilder.Create("register", "TestChar secret Wizard")
            .From("TestNick")
            .WithBot(bot)
            .Build();

        // Player needs to be on channel for registration
        await harness.Plugin.OnRegister(ctx, CancellationToken.None);

        // Without being on channel, registration should fail
        await bot.Received().SendMessageAsync("TestNick",
            Arg.Is<string>(s => s.Contains("#test")),
            Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task JoinEvent_Dispatched_Through_Plugin()
    {
        var harness = CreateHarness();

        var evt = EventBuilder<UserJoinedEvent>.Create(raw => new UserJoinedEvent
        {
            User = MockUser.Create("SomeUser"),
            Channel = MockChannel.Create("#test"),
            RawMessage = raw,
        }).Build();

        await harness.Plugin.OnUserJoined(evt, CancellationToken.None);

        // The handler should have processed the join without error
        // (no assertions on internal state, just verifying no exceptions)
    }

    [Fact]
    public async Task QuitEvent_NetsplitPattern_NoException()
    {
        var harness = CreateHarness();

        var evt = EventBuilder<UserQuitEvent>.Create(raw => new UserQuitEvent
        {
            User = MockUser.Create("SomeUser"),
            Reason = "irc.server.one irc.server.two",
            AffectedChannels = [],
            RawMessage = raw,
        }).Build();

        await harness.Plugin.OnUserQuit(evt, CancellationToken.None);
    }

    [Fact]
    public async Task ChannelMessage_NoOnlinePlayer_NoException()
    {
        var harness = CreateHarness();

        var evt = EventBuilder<MessageEvent>.Create(raw => new MessageEvent
        {
            Sender = MockUser.Create("RandomUser"),
            Channel = MockChannel.Create("#test"),
            Text = "hello world",
            RawMessage = raw,
        }).Build();

        await harness.Plugin.OnChannelMessage(evt, CancellationToken.None);
    }

    [Fact]
    public async Task GameTick_NoPlayers_NoException()
    {
        var harness = CreateHarness();

        await harness.Plugin.OnGameTick(CancellationToken.None);
    }

    [Fact]
    public async Task Help_ReturnsUrl()
    {
        var harness = CreateHarness();
        var bot = harness.Bot;

        var ctx = CommandContextBuilder.Create("help")
            .From("TestNick")
            .WithBot(bot)
            .Build();

        await harness.Plugin.OnHelp(ctx, CancellationToken.None);

        await bot.Received().SendMessageAsync("TestNick",
            Arg.Is<string>(s => s.Contains("http")),
            Arg.Any<CancellationToken>());
    }
}
