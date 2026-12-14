using System.Net.Http.Json;
using Microsoft.Extensions.Localization;
using MudBlazor;
using Throw;
using WebUIInfinite.Client.Context.CustomizeCard;
using WebUIInfinite.Client.Services;
using WebUIInfinite.Shared.Dto.Request;
using WebUIInfinite.Shared.Dto.Response;
using WebUIInfinite.Shared.Resources;

namespace WebUIInfinite.Client.Command.CustomizeCard.Save;

/// <summary>
/// Persists the route-battle badge (exvs2ob_battle_player_level.BadgeId) for the General Card Info
/// card: the badge picked in <c>ChangeBadgeDialog</c> is only written when the card's save button
/// or SAVE ALL runs, same as every other customize card.
/// </summary>
public class BadgeSaver : ICustomizeCardContentSaver
{
    private readonly HttpClient _httpClient;
    private readonly IResponseSnackService _responseSnackService;
    private readonly IStringLocalizer<Resource> _localizer;

    public BadgeSaver(HttpClient httpClient, IResponseSnackService responseSnackService,
        IStringLocalizer<Resource> localizer)
    {
        _httpClient = httpClient;
        _responseSnackService = responseSnackService;
        _localizer = localizer;
    }

    public async Task Save(CustomizeCardContext customizeCardContext, ProgressContext progressContext,
        ISnackbar snackbar, Action stateHasChanged)
    {
        progressContext.HideProfileProgress = "visible";
        stateHasChanged.Invoke();

        var dto = new UpdateBadgeRequest()
        {
            AccessCode = customizeCardContext.AccessCode,
            ChipId = customizeCardContext.ChipId,
            BadgeId = customizeCardContext.PlayerLevelProfile.BadgeId
        };

        var response = await _httpClient.PostAsJsonAsync("/ui/player-level/updatePlayerBadge", dto);
        var result = await response.Content.ReadFromJsonAsync<BasicResponse>();
        result.ThrowIfNull();

        _responseSnackService.ShowBasicResponseSnack(snackbar, result, _localizer["save_hint_badge"]);

        progressContext.HideProfileProgress = "invisible";
        stateHasChanged.Invoke();
    }
}
