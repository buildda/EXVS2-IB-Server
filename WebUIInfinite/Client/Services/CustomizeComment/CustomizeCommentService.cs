using System.Net.Http.Json;
using WebUIInfinite.Shared.Dto.Common;

namespace WebUIInfinite.Client.Services.CustomizeComment;

public class CustomizeCommentService : ICustomizeCommentService
{
    private readonly HttpClient _client;
    private readonly ILogger<CustomizeCommentService> _logger;
    
    private Dictionary<uint, IdValuePair> _customizeCommentSentences = new();
    private Dictionary<uint, IdValuePair> _customizeCommentPhrases = new();
    private List<IdValuePair> _customizeCommentSentenceList = new();
    private List<IdValuePair> _customizeCommentPhraseList = new();

    public CustomizeCommentService(HttpClient client, ILogger<CustomizeCommentService> logger)
    {
        _client = client;
        _logger = logger;
    }

    public Task InitializeAsync()
    {
        // data/comment 已不再随包发布：这里不再发起请求，避免 404 噪音。
        // 如需恢复选项数据，把 JSON 放回 wwwroot/data/comment 并在此重新加载即可。
        return Task.CompletedTask;
    }

    public IdValuePair? GetCustomizeCommentSentenceById(uint id)
    {
        return _customizeCommentSentences.GetValueOrDefault(id);
    }

    public IReadOnlyList<IdValuePair> GetCustomizeCommentSentenceSortedById()
    {
        return _customizeCommentSentenceList;
    }
    
    public IdValuePair? GetCustomizeCommentPhraseById(uint id)
    {
        return _customizeCommentPhrases.GetValueOrDefault(id);
    }

    public IReadOnlyList<IdValuePair> GetCustomizeCommentPhraseSortedById()
    {
        return _customizeCommentPhraseList;
    }
    
    public string GetCustomizeCommentSentenceName(uint id)
    {
        var customizeCommentSentence = GetCustomizeCommentSentenceById(id);
        if (customizeCommentSentence is null)
        {
            return "Unknown Sentence";
        }
            
        return customizeCommentSentence.Value;
    }
        
    public string GetCustomizeCommentPhraseName(uint id)
    {
        var customizeCommentSentence = GetCustomizeCommentPhraseById(id);
        if (customizeCommentSentence is null)
        {
            return "Unknown Phrase";
        }
            
        return customizeCommentSentence.Value;
    }
}
