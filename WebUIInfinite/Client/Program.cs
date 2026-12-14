using Blazorise;
using Blazorise.Bootstrap5;
using Blazorise.Icons.FontAwesome;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.AspNetCore.Components.WebAssembly.Hosting;
using MudBlazor;
using MudBlazor.Services;
using WebUIInfinite.Client;
using WebUIInfinite.Client.Command.CustomizeCard.Fill;
using WebUIInfinite.Client.Command.CustomizeCard.Save;
using WebUIInfinite.Client.Command.ViewCard.Filler;
using WebUIInfinite.Client.Extensions;
using WebUIInfinite.Client.Services;
using WebUIInfinite.Client.Services.Badge;
using WebUIInfinite.Client.Services.Common;
using WebUIInfinite.Client.Services.CustomizeComment;
using WebUIInfinite.Client.Services.CustomMessage;
using WebUIInfinite.Client.Services.Display;
using WebUIInfinite.Client.Services.Gamepad;
using WebUIInfinite.Client.Services.Mastery;
using WebUIInfinite.Client.Services.MS;
using WebUIInfinite.Client.Services.Name;
using WebUIInfinite.Client.Services.Navi;
using WebUIInfinite.Client.Services.Preview;
using WebUIInfinite.Client.Services.Selector;
using WebUIInfinite.Client.Services.Stamp;
using WebUIInfinite.Client.Services.Sticker;
using WebUIInfinite.Client.Services.Team;
using WebUIInfinite.Client.Services.Title;
using WebUIInfinite.Client.Services.Triad;
using WebUIInfinite.Client.Validator;

var builder = WebAssemblyHostBuilder.CreateDefault(args);
builder.RootComponents.Add<App>("#app");
builder.RootComponents.Add<HeadOutlet>("head::after");

builder.Services.AddSingleton(sp => new HttpClient { BaseAddress = new Uri(builder.HostEnvironment.BaseAddress) });
builder.Services.AddMudServices();

builder.Services
    .AddBlazorise(options => options.Immediate = true)
    .AddBootstrap5Providers()
    .AddFontAwesomeIcons();

builder.Services.AddSingleton<INameService, NameService>();
builder.Services.AddSingleton<IGeneralPreviewService, GeneralPreviewService>();

builder.Services.AddSingleton<IResponseSnackService, ResponseSnackService>();

builder.Services.AddSingleton<IBadgeDataService, BadgeDataService>();
builder.Services.AddSingleton<ICommonDataService, CommonDataService>();
builder.Services.AddSingleton<IFamiliarityDataService, FamiliarityDataService>();
builder.Services.AddSingleton<IDisplayOptionDataService, DisplayOptionDataService>();
builder.Services.AddSingleton<ITitleDataService, TitleDataService>();
builder.Services.AddSingleton<INaviDataService, NaviDataService>();
builder.Services.AddSingleton<IMobileSuitDataService, MobileSuitDataService>();
builder.Services.AddSingleton<IStampDataService, StampDataService>();
builder.Services.AddSingleton<ICustomMessageTemplateService, CustomMessageTemplateService>();
builder.Services.AddSingleton<ICustomizeCommentService, CustomizeCommentService>();
builder.Services.AddSingleton<IStickerService, StickerService>();
builder.Services.AddSingleton<ITriadDataService, TriadDataService>();
builder.Services.AddSingleton<ITeamDataService, TeamDataService>();
builder.Services.AddSingleton<IGamepadDataService, GamepadDataService>();
builder.Services.AddSingleton<ITriadStageDataService, TriadStageDataService>();

builder.Services.AddSingleton<INameValidator, NameValidator>();

builder.Services.AddSingleton<BasicProfileFiller, BasicProfileFiller>();
builder.Services.AddSingleton<PlayerLevelProfileFiller, PlayerLevelProfileFiller>();
builder.Services.AddSingleton<NaviProfileFiller, NaviProfileFiller>();
builder.Services.AddSingleton<MsSkillGroupAggregator, MsSkillGroupAggregator>();
builder.Services.AddSingleton<FavouriteMobileSuitFiller, FavouriteMobileSuitFiller>();
builder.Services.AddSingleton<MsAlternativeCostumeAggregator, MsAlternativeCostumeAggregator>();
builder.Services.AddSingleton<MsAlternativeSkinAggregator, MsAlternativeSkinAggregator>();
builder.Services.AddSingleton<CustomMessageGroupFiller, CustomMessageGroupFiller>();
builder.Services.AddSingleton<DefaultStickerSettingFiller, DefaultStickerSettingFiller>();
builder.Services.AddSingleton<MobileSuitStickersSettingFiller, MobileSuitStickersSettingFiller>();
builder.Services.AddSingleton<CpuTriadPartnerFiller, CpuTriadPartnerFiller>();
builder.Services.AddSingleton<TeamResponseFiller, TeamResponseFiller>();
builder.Services.AddSingleton<GamepadConfigFiller, GamepadConfigFiller>();
builder.Services.AddSingleton<TrainingProfileFiller, TrainingProfileFiller>();

builder.Services.AddSingleton<BasicProfileSaver, BasicProfileSaver>();
builder.Services.AddSingleton<BadgeSaver, BadgeSaver>();
builder.Services.AddSingleton<NaviProfileSaver, NaviProfileSaver>();
builder.Services.AddSingleton<NaviCostumeSaver, NaviCostumeSaver>();
builder.Services.AddSingleton<FavouriteMobileSuitSaver, FavouriteMobileSuitSaver>();
builder.Services.AddSingleton<MsCostumeSaver, MsCostumeSaver>();
builder.Services.AddSingleton<MsSkinSaver, MsSkinSaver>();
builder.Services.AddSingleton<CustomMessageGroupSaver, CustomMessageGroupSaver>();
builder.Services.AddSingleton<DefaultStickerSettingSaver, DefaultStickerSettingSaver>();
builder.Services.AddSingleton<MobileSuitStickerSettingsSaver, MobileSuitStickerSettingsSaver>();
builder.Services.AddSingleton<CpuTriadPartnerSaver, CpuTriadPartnerSaver>();
builder.Services.AddSingleton<TeamSaver, TeamSaver>();
builder.Services.AddSingleton<GamepadConfigSaver, GamepadConfigSaver>();
builder.Services.AddSingleton<TrainingProfileSaver, TrainingProfileSaver>();

builder.Services.AddSingleton<TriadCourseOverallResultFiller, TriadCourseOverallResultFiller>();
builder.Services.AddSingleton<BattleHistoriesFiller, BattleHistoriesFiller>();

builder.Services.AddSingleton<ISelectorService, SelectorService>();

builder.Services.AddLocalization();
builder.Services.AddTransient<MudLocalizer, ResXMudLocalizer>();

var host = builder.Build();

var badgeDataService = host.Services.GetRequiredService<IBadgeDataService>();
try { await badgeDataService.InitializeAsync(); } catch (Exception ex) { Console.WriteLine("Startup initialization failed (badgeDataService): " + ex.Message); }

var commonDataService = host.Services.GetRequiredService<ICommonDataService>();
try { await commonDataService.InitializeAsync(); } catch (Exception ex) { Console.WriteLine("Startup initialization failed (commonDataService): " + ex.Message); }

var familiarityDataService = host.Services.GetRequiredService<IFamiliarityDataService>();
try { await familiarityDataService.InitializeAsync(); } catch (Exception ex) { Console.WriteLine("Startup initialization failed (familiarityDataService): " + ex.Message); }

var displayOptionDataService = host.Services.GetRequiredService<IDisplayOptionDataService>();
try { await displayOptionDataService.InitializeAsync(); } catch (Exception ex) { Console.WriteLine("Startup initialization failed (displayOptionDataService): " + ex.Message); }

var titleDataService = host.Services.GetRequiredService<ITitleDataService>();
try { await titleDataService.InitializeAsync(); } catch (Exception ex) { Console.WriteLine("Startup initialization failed (titleDataService): " + ex.Message); }

var naviDataService = host.Services.GetRequiredService<INaviDataService>();
try { await naviDataService.InitializeAsync(); } catch (Exception ex) { Console.WriteLine("Startup initialization failed (naviDataService): " + ex.Message); }

var mobileSuitDataService = host.Services.GetRequiredService<IMobileSuitDataService>();
try { await mobileSuitDataService.InitializeAsync(); } catch (Exception ex) { Console.WriteLine("Startup initialization failed (mobileSuitDataService): " + ex.Message); }

var stampDataService = host.Services.GetRequiredService<IStampDataService>();
try { await stampDataService.InitializeAsync(); } catch (Exception ex) { Console.WriteLine("Startup initialization failed (stampDataService): " + ex.Message); }

var customMessageTemplateService = host.Services.GetRequiredService<ICustomMessageTemplateService>();
try { await customMessageTemplateService.InitializeAsync(); } catch (Exception ex) { Console.WriteLine("Startup initialization failed (customMessageTemplateService): " + ex.Message); }

var customizeCommentService = host.Services.GetRequiredService<ICustomizeCommentService>();
try { await customizeCommentService.InitializeAsync(); } catch (Exception ex) { Console.WriteLine("Startup initialization failed (customizeCommentService): " + ex.Message); }

var stickerService = host.Services.GetRequiredService<IStickerService>();
try { await stickerService.InitializeAsync(); } catch (Exception ex) { Console.WriteLine("Startup initialization failed (stickerService): " + ex.Message); }

var triadDataService = host.Services.GetRequiredService<ITriadDataService>();
try { await triadDataService.InitializeAsync(); } catch (Exception ex) { Console.WriteLine("Startup initialization failed (triadDataService): " + ex.Message); }

var teamDataService = host.Services.GetRequiredService<ITeamDataService>();
try { await teamDataService.InitializeAsync(); } catch (Exception ex) { Console.WriteLine("Startup initialization failed (teamDataService): " + ex.Message); }

var gamepadDataService = host.Services.GetRequiredService<IGamepadDataService>();
try { await gamepadDataService.InitializeAsync(); } catch (Exception ex) { Console.WriteLine("Startup initialization failed (gamepadDataService): " + ex.Message); }

var triadStageDataService = host.Services.GetRequiredService<ITriadStageDataService>();
try { await triadStageDataService.InitializeAsync(); } catch (Exception ex) { Console.WriteLine("Startup initialization failed (triadStageDataService): " + ex.Message); }

await host.SetDefaultCulture();

await host.RunAsync();