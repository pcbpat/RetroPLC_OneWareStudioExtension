using CommunityToolkit.Mvvm.Input;
using Microsoft.Extensions.Logging;
using OneWare.Essentials.Models;
using OneWare.Essentials.Services;
using OneWare.RetroPLC.Models;
using OneWare.RetroPLC.ViewModels;
using OneWare.RetroPLC.Views;

namespace OneWare.RetroPLC;

public sealed class PlcProjectManager : IProjectManager
{
    private readonly IProjectExplorerService _explorer;
    private readonly IMainDockService _dock;
    private readonly IWindowService _windows;
    private readonly ILogger _logger;

    public PlcProjectManager(IProjectExplorerService explorer, IMainDockService dock, IWindowService windows,
        ILogger logger)
    {
        _explorer = explorer;
        _dock = dock;
        _windows = windows;
        _logger = logger;
        explorer.RegisterConstructContextMenu(ConstructContextMenu);
    }

    public string Extension => PlcProjectRoot.ProjectFileExtension;

    public async Task<IProjectRoot?> LoadProjectAsync(string path)
    {
        if (!Path.GetExtension(path).Equals(Extension, StringComparison.OrdinalIgnoreCase)) return null;
        var root = new PlcProjectRoot(Path.GetFullPath(path));
        if (!await root.LoadAsync()) return null;
        WarnUnsupportedTarget(root);
        await root.InitializeAsync();
        return root;
    }

    public async Task ReloadProjectAsync(IProjectRoot project)
    {
        if (project is not PlcProjectRoot root) return;
        if (!await root.LoadAsync())
        {
            _logger.Warning($"Could not reload PLC project '{root.ProjectFilePath}'.");
            return;
        }
        WarnUnsupportedTarget(root);
        await root.InitializeAsync();
    }

    public async Task<bool> SaveProjectAsync(IProjectRoot root) =>
        root is PlcProjectRoot plc && await plc.SaveAsync();

    public async Task NewProjectDialogAsync()
    {
        await _windows.ShowDialogAsync(new PlcProjectCreatorView
        {
            DataContext = ContainerLocator.Container.Resolve<PlcProjectCreatorViewModel>()
        });
    }

    public async Task OpenSettingsDialogAsync(PlcProjectRoot root)
    {
        await _windows.ShowDialogAsync(new PlcProjectSettingsView
        {
            DataContext = ContainerLocator.Container.Resolve<PlcProjectSettingsViewModel>((typeof(PlcProjectRoot), root))
        });
    }

    private void WarnUnsupportedTarget(PlcProjectRoot root)
    {
        if (root.Target != PlcProjectRoot.TargetArduinoOpta)
            _logger.Warning($"PLC project '{root.ProjectFilePath}' uses unsupported hardware target '{root.Target}'.");
    }

    private void ConstructContextMenu(IReadOnlyList<IProjectExplorerNode> selected, IList<MenuItemModel> items)
    {
        if (selected is not [PlcProjectRoot root]) return;

        items.Add(new MenuItemModel("Save")
        {
            Header = "Save",
            Command = new AsyncRelayCommand(() => SaveProjectAsync(root)),
            Icon = new IconModel("VsImageLib.Save16XMd")
        });
        items.Add(new MenuItemModel("Reload")
        {
            Header = "Reload",
            Command = new AsyncRelayCommand(() => _explorer.ReloadProjectAsync(root)),
            Icon = new IconModel("VsImageLib.RefreshGrey16X")
        });
        items.Add(new MenuItemModel("ProjectSettings")
        {
            Header = "Project Settings",
            Command = new AsyncRelayCommand(() => OpenSettingsDialogAsync(root)),
            Icon = new IconModel("Material.SettingsOutline")
        });
        items.Add(new MenuItemModel("Edit")
        {
            Header = $"Edit {Path.GetFileName(root.ProjectFilePath)}",
            Command = new AsyncRelayCommand(() => _dock.OpenFileAsync(root.ProjectFilePath))
        });
    }
}
