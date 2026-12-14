namespace WebUIInfinite.Shared.Dto.Request;

public class UpdateBadgeRequest
{
    public string AccessCode { get; set; } = string.Empty;
    public string ChipId { get; set; } = string.Empty;
    public uint BadgeId { get; set; } = 0;
}
