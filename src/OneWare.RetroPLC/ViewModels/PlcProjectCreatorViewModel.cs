using Microsoft.Extensions.Logging;
using OneWare.Essentials.Controls;
using OneWare.Essentials.Models;
using OneWare.Essentials.Services;
using OneWare.Essentials.ViewModels;
using OneWare.RetroPLC.Models;
using OneWare.RetroPLC.Services;
using OneWare.RetroPLC.Templates;
using OneWare.Settings.ViewModels;

namespace OneWare.RetroPLC.ViewModels;

public sealed class PlcProjectCreatorViewModel : FlexibleWindowViewModelBase
{
    private readonly PlcProjectFactory _factory;
    private readonly IMainDockService _dock;
    private readonly ILogger _logger;
    private readonly TextBoxSetting _name = new("Name", "", "Enter name...");
    private readonly ComboBoxSetting _template = new("Template", PlcProjectTemplates.Starter, [PlcProjectTemplates.Starter]);
    private readonly FolderPathSetting _location;
    private readonly CheckBoxSetting _createFolder = new("Create new Folder", true);
    private readonly ComboBoxSetting _target = new("Hardware target", PlcProjectRoot.ArduinoOptaLabel,
        [PlcProjectRoot.ArduinoOptaLabel]);
    private bool _creating;

    public PlcProjectCreatorViewModel(IPaths paths, IMainDockService dock, ILogger logger, PlcProjectFactory factory)
    {
        Paths = paths;
        _dock = dock;
        _logger = logger;
        _factory = factory;
        _location = new FolderPathSetting("Location", paths.ProjectsDirectory, "Select a directory...",
            paths.ProjectsDirectory, Directory.Exists);
        foreach (var setting in new TitledSetting[] { _name, _template, _location, _createFolder, _target })
            SettingsCollection.SettingModels.Add(setting);
    }

    public IPaths Paths { get; }
    public SettingsCollectionViewModel SettingsCollection { get; } = new("Project Properties") { ShowTitle = false };

    public async Task SaveAsync(FlexibleWindow window)
    {
        if (_creating) return;
        _creating = true;
        try
        {
            var result = await _factory.CreateAsync((string)_name.Value, (string)_location.Value,
                (bool)_createFolder.Value, (string)_template.Value,
                _target.Value is PlcProjectRoot.ArduinoOptaLabel ? PlcProjectRoot.TargetArduinoOpta : "");
            Close(window);
            await _dock.OpenFileAsync(result.MainSourceFile);
        }
        catch (Exception e) when (e is PlcProjectCreationException or IOException or UnauthorizedAccessException or ArgumentException)
        {
            _logger.Error(e.Message, e, true, true, window.Host);
        }
        finally
        {
            _creating = false;
        }
    }
}
