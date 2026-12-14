using System.Net.Http.Json;
using Microsoft.AspNetCore.Components;
using Microsoft.JSInterop;
using MudBlazor;
using Throw;
using WebUIInfinite.Shared.Dto.Response;

namespace WebUIInfinite.Client.Pages;

public partial class SingularCardMenu
{
    [Parameter]
    public string ChipId { get; set; } = string.Empty;
    
    [Parameter]
    public string AccessCode { get; set; } = string.Empty;
    
    [Inject]
    private IJSRuntime? _jsRuntime { get; set; }
    
    private BareboneCardProfile _cardProfile = new BareboneCardProfile()
    {
        CardId = 0,
        ChipId = "",
        UserName = ""
    };
    
    private string? errorMessage = null;
    
    protected override async Task OnInitializedAsync()
    {
        await base.OnInitializedAsync();
        errorMessage = null;

        try
        {
            AccessCode = await _jsRuntime.InvokeAsync<string>("accessCode.get");
        }
        catch (Exception)
        {
            AccessCode = string.Empty;
        }

        if (string.IsNullOrEmpty(AccessCode))
        {
            Snackbar.Add(localizer["invalid_user_login"], Severity.Error);
            errorMessage = localizer["invalid_user_login"];
            return;
        }

        try
        {
            var cardProfileResponse = await Http.GetFromJsonAsync<BareboneCardProfile>($"ui/card/getBy/{AccessCode}");

            if (cardProfileResponse is null)
            {
                errorMessage = localizer["invalid_user_login"];
                return;
            }

            _cardProfile = cardProfileResponse;
        }
        catch (Exception)
        {
            Snackbar.Add(localizer["invalid_user_login"], Severity.Error);
            errorMessage = localizer["invalid_user_login"];
            return;
        }

        if (_cardProfile.CardId == 0)
        {
            Snackbar.Add(localizer["invalid_user_login"], Severity.Error);
            errorMessage = localizer["invalid_user_login"];
        }
    }
    
    private void OnEditCardClicked()
    {
        NavManager.NavigateTo($"Cards/Customize/{ChipId}"); 
    }
    
    private void OnViewCardClicked()
    {
        NavManager.NavigateTo($"Cards/ViewDetail/{ChipId}"); 
    }
}