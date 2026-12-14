namespace WebUIInfinite.Shared.Dto.Card;

/// <summary>
/// 卡片凭据信息（访问码 / 卡ID / 创建时间），用于「卡片信息」页。
/// </summary>
public class CardCredentialsDto
{
    public string AccessCode { get; set; } = string.Empty;
    public string ChipId { get; set; } = string.Empty;
    public DateTime CreatedAt { get; set; } = DateTime.MinValue;
}

/// <summary>
/// 修改访问码 / 卡ID。修改访问码时服务器会同步刷新 SessionId。
/// </summary>
public class UpdateCardCredentialsRequest
{
    public string AccessCode { get; set; } = string.Empty;
    public string ChipId { get; set; } = string.Empty;
    public string NewAccessCode { get; set; } = string.Empty;
    public string NewChipId { get; set; } = string.Empty;
}
