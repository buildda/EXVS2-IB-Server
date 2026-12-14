namespace WebUIInfinite.Shared.Dto.Player;

public class PlayerLevelProfile
{
    // Retained for older API clients; current server always returns zero/false.
    public uint RoundLevel { get; set; } = 0;
    public uint PlayerLevel { get; set; } = 0;
    public uint CurrentExp { get; set; } = 0;
    public bool AbleToStepUpRound { get; set; } = false;
    public ExpRequirement ExpRequirement { get; set; } = new();

    /// <summary>Route battle badge (exvs2ob_battle_player_level.BadgeId).</summary>
    public uint BadgeId { get; set; } = 0;

    /// <summary>Route battle badge exp (exvs2ob_battle_player_level.BadgeExp), may be negative.</summary>
    public int BadgeExp { get; set; } = 0;
}
