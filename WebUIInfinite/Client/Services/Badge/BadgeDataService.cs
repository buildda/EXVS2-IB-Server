using System.Net.Http.Json;
using WebUIInfinite.Shared.Dto.Common;

namespace WebUIInfinite.Client.Services.Badge;

public class BadgeDataService : IBadgeDataService
{
    private static readonly GeneralPreview[] FallbackBadges =
    {
        new() { Id = 0, Value = "Default" }
    };

    private readonly HttpClient _client;
    private readonly ILogger<BadgeDataService> _logger;

    private List<GeneralPreview> _badges = new();
    private Dictionary<uint, GeneralPreview> _badgesById = new();

    public BadgeDataService(HttpClient client, ILogger<BadgeDataService> logger)
    {
        _client = client;
        _logger = logger;
    }

    public async Task InitializeAsync()
    {
        try
        {
            // Same shape as data/lock_on_markers/lock_on_markers.json: [{ "Id": 0, "Value": "..." }]
            var badgeList = await _client.GetFromJsonAsync<List<GeneralPreview>>("data/badge/badge.json");
            _badges = badgeList is null
                ? FallbackBadges.ToList()
                : badgeList.OrderBy(x => x.Id).ToList();
        }
        catch (Exception exception)
        {
            // Missing / broken badge.json must not break the WebUI startup.
            _logger.LogWarning(exception, "Failed to load data/badge/badge.json, falling back to a minimal list");
            _badges = FallbackBadges.ToList();
        }

        _badgesById = BuildMap(_badges);
    }

    public IReadOnlyList<GeneralPreview> GetBadges()
    {
        if (_badges.Count == 0)
        {
            _badges = FallbackBadges.ToList();
            _badgesById = BuildMap(_badges);
        }

        return _badges;
    }

    public GeneralPreview? GetBadgeById(uint badgeId)
    {
        return _badgesById.GetValueOrDefault(badgeId);
    }

    /// <summary>Duplicate ids in a hand-edited badge.json must not throw (keeps the first one).</summary>
    private static Dictionary<uint, GeneralPreview> BuildMap(IEnumerable<GeneralPreview> badges)
    {
        var map = new Dictionary<uint, GeneralPreview>();

        foreach (var badge in badges)
        {
            map.TryAdd(badge.Id, badge);
        }

        return map;
    }
}
