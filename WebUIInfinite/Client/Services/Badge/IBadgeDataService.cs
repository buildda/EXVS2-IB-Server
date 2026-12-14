using WebUIInfinite.Shared.Dto.Common;

namespace WebUIInfinite.Client.Services.Badge;

public interface IBadgeDataService
{
    Task InitializeAsync();

    /// <summary>All badges from wwwroot/data/badge/badge.json, ordered by id.</summary>
    IReadOnlyList<GeneralPreview> GetBadges();

    GeneralPreview? GetBadgeById(uint badgeId);
}
