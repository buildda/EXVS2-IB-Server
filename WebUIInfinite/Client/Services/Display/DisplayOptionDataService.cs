using System.Net.Http.Json;
using WebUIInfinite.Shared.Dto.Common;

namespace WebUIInfinite.Client.Services.Display;

public class DisplayOptionDataService : IDisplayOptionDataService
{
    private readonly HttpClient _client;
    private readonly ILogger<DisplayOptionDataService> _logger;
    
    private Dictionary<uint, IdValuePair> _displayOptions = new();
    
    private List<IdValuePair> _sortedDisplayOptionList = new();
    
    public DisplayOptionDataService(HttpClient client, ILogger<DisplayOptionDataService> logger)
    {
        _client = client;
        _logger = logger;
    }

    public Task InitializeAsync()
    {
        // data/display 已不再随包发布：这里不再发起请求，避免 404 噪音。
        return Task.CompletedTask;
    }

    public IReadOnlyList<IdValuePair> GetDisplayOptionsSortedById()
    {
        return _sortedDisplayOptionList;
    }
}
