using Marv.Core.Platform;
using Marv.Core.Plugin;
using Marv.Core.Protocol;
using Marv.Plugins.IdleRpg.Commands;
using Marv.Plugins.IdleRpg.Security;
using Marv.Plugins.IdleRpg.Services;
using Marv.Plugins.IdleRpg.Engine;
using Marv.Plugins.IdleRpg.Models;
using Marv.Plugins.IdleRpg.Tests.Services;
using NSubstitute;
using Xunit;

namespace Marv.Plugins.IdleRpg.Tests.Commands;

public class RegisterCommandTests
{
    private readonly IBot _bot;
    private readonly IdleRpgConfig _config;
    private readonly GameState _state;
    private readonly ChannelTracker _channelTracker;
    private readonly RegisterCommand _command;

    public RegisterCommandTests()
    {
        _bot = Substitute.For<IBot>();
        var self = Substitute.For<IUser>();
        self.Nick.Returns("IdleBot");
        _bot.Self.Returns(self);

        _config = new IdleRpgConfig { BotChan = "#test" };
        var levelCalc = new LevelCalculator(_config.RpBase, _config.RpStep, _config.RpPenStep);

        _state = new GameState
        {
            Clock = new TestGameClock(),
            Players = new PlayerRepository(),
            LevelCalc = levelCalc,
            ModLog = new ModifierLog(null),
            PrimNick = "IdleBot",
        };

        var messenger = new ChannelMessenger(_bot, _config, _state.ModLog, _state);
        _channelTracker = new ChannelTracker();
        _command = new RegisterCommand(_state, _config, _bot, new PasswordService(), messenger, _channelTracker);
    }

    private CommandContext MakeCtx(params string[] args)
    {
        var sender = Substitute.For<IUser>();
        sender.Nick.Returns("TestNick");
        sender.Hostmask.Returns("TestNick!user@host.com");

        return new CommandContext
        {
            Command = "register",
            ArgString = string.Join(" ", args),
            Args = args.ToList(),
            Channel = null,
            Sender = sender,
            Bot = _bot,
            RawMessage = new IrcMessage("PRIVMSG", []),
        };
    }

    [Fact]
    public async Task TooFewArgs_ShowsUsage()
    {
        var ctx = MakeCtx("Poseidon", "pass");
        await _command.Execute(ctx, CancellationToken.None);

        await _bot.Received().SendMessageAsync("TestNick",
            "Try: REGISTER <char name> <password> <class>", Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task NameTooLong_Rejects()
    {
        _channelTracker.TrackJoin("TestNick", 0);
        var ctx = MakeCtx("VeryLongCharacterName", "pass", "Warrior");
        await _command.Execute(ctx, CancellationToken.None);

        await _bot.Received().SendMessageAsync("TestNick",
            "Sorry, character names must be < 17 and > 0 chars long.", Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task NotInChannel_Rejects()
    {
        var ctx = MakeCtx("Hero", "pass", "Fighter");
        await _command.Execute(ctx, CancellationToken.None);

        await _bot.Received().SendMessageAsync("TestNick",
            "Sorry, you're not in #test.", Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Success_CreatesPlayer()
    {
        _channelTracker.TrackJoin("TestNick", 0);
        var ctx = MakeCtx("Hero", "pass", "God", "of", "War");
        await _command.Execute(ctx, CancellationToken.None);

        var player = _state.Players["Hero"];
        Assert.NotNull(player);
        Assert.Equal("God of War", player.Class);
        Assert.Equal("TestNick", player.Nick);
        Assert.True(player.Online);
        Assert.Equal(0, player.Level);
        Assert.Equal(_config.RpBase, player.Next);
    }

    [Fact]
    public async Task DuplicateName_Rejects()
    {
        _channelTracker.TrackJoin("TestNick", 0);
        _state.Players.Add(new Player { Name = "Hero" });

        var ctx = MakeCtx("Hero", "pass", "Fighter");
        await _command.Execute(ctx, CancellationToken.None);

        await _bot.Received().SendMessageAsync("TestNick",
            "Sorry, that character name is already in use.", Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task BotName_Rejects()
    {
        _channelTracker.TrackJoin("TestNick", 0);
        var ctx = MakeCtx("IdleBot", "pass", "Bot");
        await _command.Execute(ctx, CancellationToken.None);

        await _bot.Received().SendMessageAsync("TestNick",
            "Sorry, that character name cannot be registered.", Arg.Any<CancellationToken>());
    }
}
