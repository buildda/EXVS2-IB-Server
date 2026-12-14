using System.Globalization;
using System.Net.Http.Json;
using Microsoft.AspNetCore.Components;
using Microsoft.JSInterop;
using MudBlazor;
using Throw;
using WebUIInfinite.Client.Context.Usage;
using WebUIInfinite.Client.Pages.Dialogs;
using WebUIInfinite.Shared.Dto.Common;
using WebUIInfinite.Shared.Dto.Usage;

namespace WebUIInfinite.Client.Pages;

public partial class MobileSuitUsages
{
    [Inject] 
    private IJSRuntime? _jsRuntime { get; set; }

    [Inject]
    private IDialogService DialogService { get; set; } = null!;

    private uint? _selectedCost;

    private uint? _selectedUsageCost;

    private readonly Dictionary<uint, int> _rankByMobileSuitId = new();

    private readonly Dictionary<uint, double> _usageRateByMobileSuitId = new();

    private double GetUsageRate(uint mobileSuitId)
    {
        return _usageRateByMobileSuitId.GetValueOrDefault(mobileSuitId);
    }

    /// <summary>使用率页：某机体总场次 ÷ 全部机体总场次，按使用率降序。</summary>
    private List<UsageRateRow> GetUsageRateRows()
    {
        var allMobileSuits = _mobileSuitUsageContext.AggregetedMobileSuits
            .Where(mobileSuit => mobileSuit.Id > 0)
            .ToList();

        var totalBattles = allMobileSuits.Sum(mobileSuit => mobileSuit.TotalBattleCount);

        var rows = allMobileSuits
            .Where(mobileSuit => _selectedUsageCost is null || mobileSuit.Cost == _selectedUsageCost)
            .Select(mobileSuit => new UsageRateRow
            {
                MobileSuitId = mobileSuit.Id,
                Name = string.IsNullOrWhiteSpace(mobileSuit.ValueCN) ? mobileSuit.Value : mobileSuit.ValueCN,
                Cost = mobileSuit.Cost,
                TotalBattleCount = mobileSuit.TotalBattleCount,
                WinCount = mobileSuit.WinCount,
                WinRate = mobileSuit.WinRate,
                UsageRate = totalBattles == 0 ? 0 : Math.Round(100.0 * mobileSuit.TotalBattleCount / totalBattles, 2)
            })
            .OrderByDescending(row => row.UsageRate)
            .ThenByDescending(row => row.TotalBattleCount)
            .ThenBy(row => row.MobileSuitId)
            .ToList();

        for (var index = 0; index < rows.Count; index++)
        {
            rows[index].Rank = index + 1;
        }

        return rows;
    }

    private async Task OnUsageRateRowClick(TableRowClickEventArgs<UsageRateRow> args)
    {
        if (args.Item is null)
        {
            return;
        }

        await ShowPlayerRankingDialog(args.Item.MobileSuitId, "usage");
    }

    public sealed class UsageRateRow
    {
        public uint MobileSuitId { get; init; }
        public string Name { get; init; } = string.Empty;
        public uint Cost { get; init; }
        public double TotalBattleCount { get; init; }
        public double WinCount { get; init; }
        public double WinRate { get; init; }
        public double UsageRate { get; init; }
        public int Rank { get; set; }
    }

    private List<MobileSuit> GetFilteredMobileSuits()
    {
        var mobileSuits = _mobileSuitUsageContext.AggregetedMobileSuits
            .Where(mobileSuit => mobileSuit.Id > 0)
            .Where(mobileSuit => _selectedCost is null || mobileSuit.Cost == _selectedCost)
            .OrderByDescending(mobileSuit => mobileSuit.TotalBattleCount)
            .ThenByDescending(mobileSuit => mobileSuit.WinCount)
            .ThenBy(mobileSuit => mobileSuit.Id)
            .ToList();

        _rankByMobileSuitId.Clear();

        var totalBattles = _mobileSuitUsageContext.AggregetedMobileSuits
            .Where(mobileSuit => mobileSuit.Id > 0)
            .Sum(mobileSuit => mobileSuit.TotalBattleCount);

        _usageRateByMobileSuitId.Clear();

        foreach (var mobileSuit in _mobileSuitUsageContext.AggregetedMobileSuits.Where(mobileSuit => mobileSuit.Id > 0))
        {
            _usageRateByMobileSuitId[mobileSuit.Id] = totalBattles == 0
                ? 0
                : Math.Round(100.0 * mobileSuit.TotalBattleCount / totalBattles, 2);
        }

        for (var index = 0; index < mobileSuits.Count; index++)
        {
            _rankByMobileSuitId[mobileSuits[index].Id] = index + 1;
        }

        return mobileSuits;
    }

    private List<MobileSuit> GetWinRankedMobileSuits()
    {
        var mobileSuits = _mobileSuitUsageContext.AggregetedMobileSuits
            .Where(mobileSuit => mobileSuit.Id > 0)
            .Where(mobileSuit => _selectedCost is null || mobileSuit.Cost == _selectedCost)
            .OrderByDescending(mobileSuit => mobileSuit.WinCount)
            .ThenByDescending(mobileSuit => mobileSuit.TotalBattleCount)
            .ThenBy(mobileSuit => mobileSuit.Id)
            .ToList();

        _rankByMobileSuitId.Clear();

        for (var index = 0; index < mobileSuits.Count; index++)
        {
            _rankByMobileSuitId[mobileSuits[index].Id] = index + 1;
        }

        return mobileSuits;
    }

    private List<MobileSuit> GetWinRateRankedMobileSuits()
    {
        var mobileSuits = _mobileSuitUsageContext.AggregetedMobileSuits
            .Where(mobileSuit => mobileSuit.Id > 0)
            .Where(mobileSuit => _selectedCost is null || mobileSuit.Cost == _selectedCost)
            .OrderByDescending(mobileSuit => mobileSuit.WinRate)
            .ThenByDescending(mobileSuit => mobileSuit.TotalBattleCount)
            .ThenBy(mobileSuit => mobileSuit.Id)
            .ToList();

        _rankByMobileSuitId.Clear();

        for (var index = 0; index < mobileSuits.Count; index++)
        {
            _rankByMobileSuitId[mobileSuits[index].Id] = index + 1;
        }

        return mobileSuits;
    }

    private int GetRank(uint mobileSuitId)
    {
        return _rankByMobileSuitId.TryGetValue(mobileSuitId, out var rank) ? rank : 0;
    }

    private static string FormatRate(double value)
    {
        return value.ToString("0.00", CultureInfo.InvariantCulture) + "%";
    }

    private async Task OnMobileSuitRowClick(TableRowClickEventArgs<MobileSuit> args)
    {
        if (args.Item is null || args.Item.Id == 0)
        {
            return;
        }

        await ShowPlayerRankingDialog(args.Item.Id, "winrate");
    }

    private async Task ShowPlayerRankingDialog(uint mobileSuitId, string mode)
    {
        var parameters = new DialogParameters
        {
            { nameof(MobileSuitPlayerRankingDialog.MstMobileSuitId), mobileSuitId },
            { nameof(MobileSuitPlayerRankingDialog.Mode), mode }
        };

        await DialogService.ShowAsync<MobileSuitPlayerRankingDialog>(localizer["server_mobile_suit_usages_hint"], parameters,
            new DialogOptions { MaxWidth = MaxWidth.ExtraExtraLarge, FullWidth = true, CloseOnEscapeKey = true });
    }

    private readonly List<BreadcrumbItem> breadcrumbs = new();

    private string? errorMessage = null;
    private bool _loading = true;
    private MobileSuitUsageContext _mobileSuitUsageContext = new();
    private int _burstTypePieChartIndex = -1;
    private int _costPieChartIndex = -1;
    
    protected override async Task OnInitializedAsync()
    {
        await base.OnInitializedAsync();
        breadcrumbs.Add(new BreadcrumbItem(localizer["server_mobile_suit_usages"], href: "/ServerMobileSuitUsages", disabled: false));
        
        List<MobileSuitUsageDto> mobileSuitUsages;
        List<BurstUsageDto> burstUsages;

        try
        {
            mobileSuitUsages = await Http.GetFromJsonAsync<List<MobileSuitUsageDto>>("/ui/usage/mobile-suit-stats/getMobileSuitUsages")
                               ?? new List<MobileSuitUsageDto>();
            burstUsages = await Http.GetFromJsonAsync<List<BurstUsageDto>>("/ui/usage/mobile-suit-stats/getBurstUsages")
                          ?? new List<BurstUsageDto>();
        }
        catch (Exception exception)
        {
            // 数据接口失败时显示错误文本，避免未处理异常导致整页报错。
            errorMessage = exception.Message;
            _loading = false;
            return;
        }

        _mobileSuitUsageContext.MobileSuitUsages = mobileSuitUsages;
        _mobileSuitUsageContext.BurstUsages = burstUsages;
        
        MobileSuitDataService.GetWritableMobileSuitSortedById()
            .ForEach(ms =>
            {
                if (ms.Id is < 1 or >= 50001)
                {
                    return;
                }
                
                var aggregatedMobileSuit = (MobileSuit)ms.Clone();
                
                var usageRecord = _mobileSuitUsageContext.MobileSuitUsages
                    .FirstOrDefault(usage => usage.MstMobileSuitId == aggregatedMobileSuit.Id);

                if (usageRecord is null)
                {
                    aggregatedMobileSuit.TotalBattleCount = 0;
                    aggregatedMobileSuit.WinCount = 0;
                    aggregatedMobileSuit.WinRate = 0;
                }
                else
                {
                    aggregatedMobileSuit.TotalBattleCount = usageRecord.AggregatedTotalBattle;
                    aggregatedMobileSuit.WinCount = usageRecord.AggregatedTotalWin;
                    aggregatedMobileSuit.WinRate = 100 * aggregatedMobileSuit.WinCount / aggregatedMobileSuit.TotalBattleCount;
                }
                
                _mobileSuitUsageContext.AggregetedMobileSuits.Add(aggregatedMobileSuit);

                if (aggregatedMobileSuit.Cost == 1500)
                {
                    _mobileSuitUsageContext.CostChartData[0] += aggregatedMobileSuit.TotalBattleCount;
                    _mobileSuitUsageContext.CostWinData[0] += aggregatedMobileSuit.WinCount;
                }
                
                if (aggregatedMobileSuit.Cost == 2000)
                {
                    _mobileSuitUsageContext.CostChartData[1] += aggregatedMobileSuit.TotalBattleCount;
                    _mobileSuitUsageContext.CostWinData[1] += aggregatedMobileSuit.WinCount;
                }
                
                if (aggregatedMobileSuit.Cost == 2500)
                {
                    _mobileSuitUsageContext.CostChartData[2] += aggregatedMobileSuit.TotalBattleCount;
                    _mobileSuitUsageContext.CostWinData[2] += aggregatedMobileSuit.WinCount;
                }
                
                if (aggregatedMobileSuit.Cost == 3000)
                {
                    _mobileSuitUsageContext.CostChartData[3] += aggregatedMobileSuit.TotalBattleCount;
                    _mobileSuitUsageContext.CostWinData[3] += aggregatedMobileSuit.WinCount;
                }
            });

        _mobileSuitUsageContext.BurstPieChartData = _mobileSuitUsageContext.BurstUsages
            .Select(usage => (double) usage.AggregatedTotalBattle)
            .ToArray();

        var aggregatedBurstWinRate = _mobileSuitUsageContext.BurstUsages
            .Select(usage =>
            {
                double burstWinRate = 0;

                if (usage.AggregatedTotalBattle != 0)
                {
                    burstWinRate = 100 * ((double)usage.AggregatedTotalWin) / ((double)usage.AggregatedTotalBattle);
                }

                return GetBurstChartSeries(usage.BurstType, burstWinRate);
            });

        var burstBarCharData = new List<ChartSeries>();
        burstBarCharData.Add(new ChartSeries() { Name = "", Data = new double[] { 0, 0, 0, 0, 0} });
        burstBarCharData.AddRange(aggregatedBurstWinRate);
        burstBarCharData.Add(new ChartSeries() { Name = "", Data = new double[] { 0, 0, 0, 0, 0} });

        _mobileSuitUsageContext.BurstBarChartData = burstBarCharData;

        if (_mobileSuitUsageContext.CostWinData[0] > 0)
        {
            _mobileSuitUsageContext.CostBarChartData[1].Data[1] =  100 * _mobileSuitUsageContext.CostWinData[0] / _mobileSuitUsageContext.CostChartData[0];
        }
        
        if (_mobileSuitUsageContext.CostWinData[1] > 0)
        {
            _mobileSuitUsageContext.CostBarChartData[2].Data[2] =  100 * _mobileSuitUsageContext.CostWinData[1] / _mobileSuitUsageContext.CostChartData[1];
        }
        
        if (_mobileSuitUsageContext.CostWinData[2] > 0)
        {
            _mobileSuitUsageContext.CostBarChartData[3].Data[3] =  100 * _mobileSuitUsageContext.CostWinData[2] / _mobileSuitUsageContext.CostChartData[2];
        }
        
        if (_mobileSuitUsageContext.CostWinData[3] > 0)
        {
            _mobileSuitUsageContext.CostBarChartData[4].Data[4] =  100 * _mobileSuitUsageContext.CostWinData[3] / _mobileSuitUsageContext.CostChartData[3];
        }
    }
    
    protected override void OnParametersSet()
    {
        if (_mobileSuitUsageContext == new MobileSuitUsageContext())
        {
            _loading = true;
            return;
        }

        if (_mobileSuitUsageContext.AggregetedMobileSuits.Count == 0)
        {
            _loading = true;
            return;
        }
        
        _loading = false;
    }

    protected ChartSeries GetBurstChartSeries(uint burstType, double burstWinRate)
    {
        // Layout: [padding, Extend, Fighting, Shooting, padding]
        if (burstType == 1)
        {
            return new ChartSeries() { Name = "Fighting", Data = [0, 0, burstWinRate, 0, 0] };
        }

        if (burstType == 2)
        {
            return new ChartSeries() { Name = "Shooting", Data = [0, 0, 0, burstWinRate, 0] };
        }

        return new ChartSeries() { Name = "Extend", Data = [0, burstWinRate, 0, 0, 0] };
    }
}