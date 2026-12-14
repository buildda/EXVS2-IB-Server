using Microsoft.AspNetCore.Components;
using Microsoft.JSInterop;
using MudBlazor;
using WebUIInfinite.Client.Command.ViewCard.Filler;
using WebUIInfinite.Client.Context.ViewCard;

namespace WebUIInfinite.Client.Pages;

public partial class ViewCard
{
    [Parameter]
    public string ChipId { get; set; } = string.Empty;
    
    [Parameter]
    public string AccessCode { get; set; } = string.Empty;

    // Blazor 的查询字符串绑定不支持 uint?/int? 这类可空数值，改成 string 后手动解析。
    [SupplyParameterFromQuery(Name = "msId")]
    public string? MsIdQuery { get; set; }

    [SupplyParameterFromQuery(Name = "battleId")]
    public string? BattleIdQuery { get; set; }

    public uint? MsId => uint.TryParse(MsIdQuery, out var mobileSuitId) ? mobileSuitId : null;

    public int? BattleId => int.TryParse(BattleIdQuery, out var battleHistoryId) ? battleHistoryId : null;

    private int _activeTabIndex;

    [Inject]
    private IJSRuntime? _jsRuntime { get; set; }
    
    private string? errorMessage = null;
    
    private readonly List<BreadcrumbItem> breadcrumbs = new();
    
    private readonly ViewCardContext _viewCardContext = new();
    
    [Inject] private TriadCourseOverallResultFiller _triadCourseOverallResultFiller { get; set; }

    
    private bool _loading = true;
    
    protected override async Task OnInitializedAsync()
    {
        await base.OnInitializedAsync();
        breadcrumbs.Add(new BreadcrumbItem("Menu", href: $"Cards/SingularCardMenu/{ChipId}", disabled: false));

        try
        {
            AccessCode = await _jsRuntime.InvokeAsync<string>("accessCode.get");
        }
        catch (Exception exception)
        {
            Logger.LogWarning(exception, "Failed to read access code from localStorage.");
            AccessCode = string.Empty;
        }

        if (string.IsNullOrEmpty(AccessCode))
        {
            errorMessage = localizer["invalid_user_login"];
            return;
        }

        _viewCardContext.AccessCode = AccessCode;
        _viewCardContext.ChipId = ChipId;

        try
        {
            await _triadCourseOverallResultFiller.Fill(_viewCardContext);
        }
        catch (Exception exception)
        {
            Logger.LogWarning(exception, "Failed to load triad course results.");
        }
    }
    
    protected override void OnParametersSet()
    {
        _loading = false;

        if (MsId is not null || BattleId is not null)
        {
            // Tabs: 战绩(0) 使用率(1) 场数(2) 胜场(3) 胜率(4) 街机(5) 对战记录(6) 截图(7)
            _activeTabIndex = 6;
        }
        else
        {
            _activeTabIndex = 0;
        }
    }

}