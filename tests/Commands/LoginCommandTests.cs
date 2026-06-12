using Marv.Core.Platform;
using Marv.Core.Plugin;
using Marv.Core.Protocol;
using Marv.Plugins.IdleRpg.Commands;
using Marv.Plugins.IdleRpg.Models;
using Marv.Plugins.IdleRpg.Security;
using Marv.Plugins.IdleRpg.Services;
using Marv.Plugins.IdleRpg.Engine;
using Marv.Plugins.IdleRpg.Tests.Services;
using NSubstitute;
using Xunit;

namespace Marv.Plugins.IdleRpg.Tests.Commands;

public class LoginCommandTests
{
    private readonly IBot _bot;
    private readonly IdleRpgConfig _config;
    private readonly GameState _state;
    private readonly ChannelTracker _channelTracker;
    private readonly LoginCommand _command;

    public LoginCommandTests()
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
        _command = new LoginCommand(_state, _config, _bot, new PasswordService(), messenger, _channelTracker);
    }

    private CommandContext MakeCtx(params string[] args)
    {
        var sender = Substitute.For<IUser>();
        sender.Nick.Returns("TestNick");
        sender.Hostmask.Returns("TestNick!user@host.com");

        return new CommandContext
        {
            Command = "login",
            ArgString = string.Join(" ", args),
            Args = args.ToList(),
            Channel = null,
            Sender = sender,
            Bot = _bot,
            RawMessage = new IrcMessage("PRIVMSG", []),
        };
    }

    [Fact]
    public async Task Success_SetsOnline()
    {
        _channelTracker.TrackJoin("TestNick", 0);
        _state.Players.Add(new Player
        {
            Name = "Hero",
            Pass = DESCrypt.Crypt("secret", "ab"),
            Level = 5,
            Class = "Warrior",
            Next = 1000,
        });

        var ctx = MakeCtx("Hero", "secret");
        await _command.Execute(ctx, CancellationToken.None);

        Assert.True(_state.Players["Hero"]!.Online);
        Assert.Equal("TestNick", _state.Players["Hero"]!.Nick);

        await _bot.Received().SendNoticeAsync("TestNick",
            Arg.Is<string>(s => s.StartsWith("Logon successful.")),
            Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task WrongPassword_Rejects()
    {
        _channelTracker.TrackJoin("TestNick", 0);
        _state.Players.Add(new Player
        {
            Name = "Hero",
            Pass = DESCrypt.Crypt("secret", "ab"),
        });

        var ctx = MakeCtx("Hero", "wrongpass");
        await _command.Execute(ctx, CancellationToken.None);

        await _bot.Received().SendNoticeAsync("TestNick",
            "Wrong password.", Arg.Any<CancellationToken>());
        Assert.False(_state.Players["Hero"]!.Online);
    }

    [Fact]
    public async Task NoSuchAccount_Rejects()
    {
        var ctx = MakeCtx("Nobody", "pass");
        await _command.Execute(ctx, CancellationToken.None);

        await _bot.Received().SendNoticeAsync("TestNick",
            "Sorry, no such account name. Note that account names are case sensitive.",
            Arg.Any<CancellationToken>());
    }

    [Fact]
    public void HashPassword_VerifyPassword_RoundTrips()
    {
        var passwords = new PasswordService();
        var hash = passwords.HashPassword("test123");
        Assert.True(passwords.VerifyPassword("test123", hash));
        Assert.False(passwords.VerifyPassword("wrong", hash));
    }

    [Fact]
    public void VerifyPassword_UnixCrypt_Works()
    {
        var passwords = new PasswordService();
        var hash = DESCrypt.Crypt("secret", "ab");
        Assert.True(passwords.VerifyPassword("secret", hash));
        Assert.False(passwords.VerifyPassword("wrong", hash));
    }
}
