using Avalonia.Platform.Storage;
using CommunityToolkit.Mvvm.Input;
using Microsoft.Extensions.DependencyInjection;
using OneWare.Essentials.Models;
using OneWare.Essentials.Services;
using OneWare.RetroPLC.Models;
using OneWare.RetroPLC.Services;
using OneWare.RetroPLC.ViewModels;

namespace OneWare.RetroPLC;

public class RetroPLCModule : OneWareModuleBase
{
    public override void RegisterServices(IServiceCollection services)
    {
        services.AddSingleton<PlcProjectManager>();
        services.AddSingleton<PlcProjectFactory>();
        services.AddTransient<PlcProjectCreatorViewModel>();
        services.AddTransient<PlcProjectSettingsViewModel>();
    }

    public override void Initialize(IServiceProvider serviceProvider)
    {
        serviceProvider.Resolve<ILanguageManager>()
            .RegisterLanguageExtensionLink(PlcProjectRoot.ProjectFileExtension, ".json");

        var manager = serviceProvider.Resolve<PlcProjectManager>();
        serviceProvider.Resolve<IProjectManagerService>().RegisterProjectManager(PlcProjectRoot.ProjectType, manager);
        var explorer = serviceProvider.Resolve<IProjectExplorerService>();
        var picker = new FilePickerFileType("PLC Project (*.plcproj)") { Patterns = ["*.plcproj"] };
        var newProject = new AsyncRelayCommand(manager.NewProjectDialogAsync);
        var openProject = new AsyncRelayCommand(() => explorer.LoadProjectFileDialogAsync(manager, picker));
        var welcome = serviceProvider.Resolve<IWelcomeScreenService>();
        welcome.RegisterItemToNew("new_plc_project",
            new WelcomeScreenStartItem("new_plc_project", "New PLC Project...", newProject)
            {
                Priority = 4,
                Icon = new IconModel("UniversalProject")
            });
        welcome.RegisterItemToOpen("open_plc_project",
            new WelcomeScreenStartItem("open_plc_project", "Open PLC Project...", openProject)
            {
                Priority = 4,
                Icon = new IconModel("UniversalProject")
            });

        var windows = serviceProvider.Resolve<IWindowService>();
        windows.RegisterMenuItem("MainWindow_MainMenu/File/New", CreateProjectMenuItem(newProject));
        windows.RegisterMenuItem("MainWindow_MainMenu/File/Open", CreateProjectMenuItem(openProject));
    }
    private static MenuItemModel CreateProjectMenuItem(AsyncRelayCommand command) => new(PlcProjectRoot.ProjectType)
    {
        Header = "PLC Project",
        Priority = 4,
        Icon = new IconModel("UniversalProject"),
        Command = command
    };
}
