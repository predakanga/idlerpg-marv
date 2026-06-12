using Marv.Core.Plugin;
using Marv.Plugins.IdleRpg.Models;

namespace Marv.Plugins.IdleRpg;

/// <summary>
/// Configuration for the IdleRPG plugin, corresponding to the settings
/// in the original <c>.irpg.conf</c> file.
/// </summary>
[PluginConfig(Section = "IdleRpg")]
public sealed class IdleRpgConfig
{
    /// <summary>Bot's primary channel (without key).</summary>
    public string BotChan { get; set; } = "#idlerpg";

    /// <summary>Base time in seconds to reach level 1 (default 600 = 10 minutes).</summary>
    public int RpBase { get; set; } = 600;

    /// <summary>Base time in seconds for item degradation on the map (default 600).</summary>
    public int RpItemBase { get; set; } = 600;

    /// <summary>
    /// Exponential step for leveling: time to next level = <see cref="RpBase"/> * (<see cref="RpStep"/> ^ level).
    /// </summary>
    public double RpStep { get; set; } = 1.16;

    /// <summary>
    /// Exponential step for penalties: penalty = base_penalty * (<see cref="RpPenStep"/> ^ level).
    /// </summary>
    public double RpPenStep { get; set; } = 1.14;

    /// <summary>Player database file path.</summary>
    public string DbFile { get; set; } = "irpg.db";

    /// <summary>Item database file path.</summary>
    public string ItemDbFile { get; set; } = "items.db";

    /// <summary>Events file path (quests, godsends, calamities).</summary>
    public string EventsFile { get; set; } = "events.txt";

    /// <summary>Modifier log file path.</summary>
    public string ModsFile { get; set; } = "modifiers.txt";

    /// <summary>URL to send users for help.</summary>
    public string HelpUrl { get; set; } = "http://idlerpg.net/";

    /// <summary>URL for admin command help.</summary>
    public string AdminCommUrl { get; set; } = "http://idlerpg.net/admincomms.txt";

    /// <summary>URL for the online quest map.</summary>
    public string MapUrl { get; set; } = "";

    /// <summary>Voice users on login/register.</summary>
    public bool VoiceOnLogin { get; set; } = true;

    /// <summary>Disallow control codes in usernames and classes.</summary>
    public bool NoCcodes { get; set; } = true;

    /// <summary>Disallow non-printable characters in usernames and classes.</summary>
    public bool NoNonp { get; set; } = true;

    /// <summary>Allow the STATUS command for non-admin users.</summary>
    public bool StatusCmd { get; set; }

    /// <summary>Allow non-admin users an INFO command.</summary>
    public bool AllowUserInfo { get; set; } = true;

    /// <summary>Enable netsplit detection and auto-relogin.</summary>
    public bool DetectSplits { get; set; } = true;

    /// <summary>Seconds to wait for netsplit users to return.</summary>
    public int SplitWait { get; set; } = 900;

    /// <summary>Use URL-type banning for non-logged-in newcomers.</summary>
    public bool DoBan { get; set; } = true;

    /// <summary>URLs containing these terms are exempt from the advertisement ban.</summary>
    public List<string> OkUrl { get; set; } = [];

    /// <summary>
    /// Silent mode: 0 = all messages, 1 = no channel messages,
    /// 2 = no user privmsgs, 3 = no messages at all.
    /// </summary>
    public SilentModeFlags SilentMode { get; set; }

    /// <summary>Write quest info to a file for external tools.</summary>
    public bool WriteQuestFile { get; set; } = true;

    /// <summary>Quest info filename.</summary>
    public string QuestFilename { get; set; } = "questinfo.txt";

    /// <summary>
    /// Require case-insensitive uniqueness for character names.
    /// </summary>
    public bool CaseMatters { get; set; } = true;

    /// <summary>
    /// Disable event frequency scaling by online player count
    /// and use fixed probabilities instead.
    /// </summary>
    public bool NoScale { get; set; }

    /// <summary>Username of the bot owner (cannot be de-admined).</summary>
    public string Owner { get; set; } = "";

    /// <summary>Only the owner can use MKADMIN.</summary>
    public bool OwnerAddOnly { get; set; } = true;

    /// <summary>Only the owner can use DELADMIN.</summary>
    public bool OwnerDelOnly { get; set; } = true;

    /// <summary>Send the list of auto-logged-in users on restart.</summary>
    public bool SendUserList { get; set; } = true;

    /// <summary>
    /// Maximum penalty seconds for a single event. 0 = unlimited.
    /// Default 604800 = 1 week.
    /// </summary>
    public int LimitPen { get; set; } = 604800;

    /// <summary>Map width.</summary>
    public int MapX { get; set; } = 500;

    /// <summary>Map height.</summary>
    public int MapY { get; set; } = 500;

    /// <summary>Maximum number of mode changes per MODE command.</summary>
    public int ModesPerLine { get; set; } = 3;

    /// <summary>
    /// Internal clock interval in seconds. Controls the tick rate for
    /// game events, movement, and message queue flushing.
    /// </summary>
    public int SelfClock { get; set; } = 3;

    /// <summary>Auto-login users on reconnect based on saved user@host.</summary>
    public bool AutoLogin { get; set; }

    /// <summary>Ban users who post URLs within 90 seconds of joining.</summary>
    public bool AdvertBan { get; set; }

    /// <summary>Pause mode: when true, database writes are suppressed.</summary>
    public bool PauseMode { get; set; }

    /// <summary>
    /// Copies all property values from another config instance onto this one,
    /// allowing in-place updates so all consumers sharing this reference see
    /// the new values.
    /// </summary>
    public void CopyFrom(IdleRpgConfig source)
    {
        BotChan = source.BotChan;
        RpBase = source.RpBase;
        RpItemBase = source.RpItemBase;
        RpStep = source.RpStep;
        RpPenStep = source.RpPenStep;
        DbFile = source.DbFile;
        ItemDbFile = source.ItemDbFile;
        EventsFile = source.EventsFile;
        ModsFile = source.ModsFile;
        HelpUrl = source.HelpUrl;
        AdminCommUrl = source.AdminCommUrl;
        MapUrl = source.MapUrl;
        VoiceOnLogin = source.VoiceOnLogin;
        NoCcodes = source.NoCcodes;
        NoNonp = source.NoNonp;
        StatusCmd = source.StatusCmd;
        AllowUserInfo = source.AllowUserInfo;
        DetectSplits = source.DetectSplits;
        SplitWait = source.SplitWait;
        DoBan = source.DoBan;
        OkUrl = source.OkUrl;
        SilentMode = source.SilentMode;
        WriteQuestFile = source.WriteQuestFile;
        QuestFilename = source.QuestFilename;
        CaseMatters = source.CaseMatters;
        NoScale = source.NoScale;
        Owner = source.Owner;
        OwnerAddOnly = source.OwnerAddOnly;
        OwnerDelOnly = source.OwnerDelOnly;
        SendUserList = source.SendUserList;
        LimitPen = source.LimitPen;
        MapX = source.MapX;
        MapY = source.MapY;
        ModesPerLine = source.ModesPerLine;
        SelfClock = source.SelfClock;
        AutoLogin = source.AutoLogin;
        AdvertBan = source.AdvertBan;
        PauseMode = source.PauseMode;
    }
}
