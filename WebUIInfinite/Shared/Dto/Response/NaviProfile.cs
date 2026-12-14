using WebUIInfinite.Shared.Dto.Common;

namespace WebUIOVer.Shared.Dto.Response;

public class NaviProfile
{
    public uint DefaultUiNaviId { get; set; } = 0;
    public uint DefaultBattleNaviId { get; set; } = 0;
    public bool BattleNavAdviseFlag { get; set; } = true;
    public bool BattleNavNotifyFlag { get; set; } = true;

    /// <summary>
    /// "Show navigator in battle" switch. When it is on, DefaultUiNaviId is written into the
    /// battle navigator field on save; when it is off that field is written as 0.
    /// </summary>
    public bool ShowNaviInBattle { get; set; } = false;

    public List<Navi> UserNavis { get; set; } = new();
}
