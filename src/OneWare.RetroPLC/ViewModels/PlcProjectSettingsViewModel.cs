using System.Collections.ObjectModel;
using System.Globalization;
using Microsoft.Extensions.Logging;
using OneWare.Essentials.Controls;
using OneWare.Essentials.Models;
using OneWare.Essentials.Services;
using OneWare.Essentials.ViewModels;
using OneWare.RetroPLC.Models;
using OneWare.Settings.ViewModels;

namespace OneWare.RetroPLC.ViewModels;

public sealed class PlcProjectSettingsViewModel : FlexibleWindowViewModelBase
{
    private readonly PlcProjectRoot _root;
    private readonly PlcProjectManager _manager;
    private readonly ILogger _logger;
    private readonly ComboBoxSetting _target;
    private readonly ComboBoxSetting _transport;
    private readonly TextBoxSetting _serialPort;
    private readonly TextBoxSetting _baudRate;
    private readonly TextBoxSetting _udpHost;
    private readonly TextBoxSetting _udpPort;
    private readonly TextBoxSetting _timeout;
    private readonly SettingsCollectionViewModel _hardware = new("Hardware") { ShowTitle = false };
    private readonly SettingsCollectionViewModel _device = new("Device connection") { ShowTitle = false };
    private string _selectedCategory = "Hardware";
    private bool _saving;

    public PlcProjectSettingsViewModel(PlcProjectRoot root, PlcProjectManager manager, ILogger logger)
    {
        _root = root;
        Title = $"{root.Header} Settings";
        _manager = manager;
        _logger = logger;
        var target = root.Target == PlcProjectRoot.TargetArduinoOpta
            ? PlcProjectRoot.ArduinoOptaLabel : $"Unsupported ({root.Target})";
        _target = new ComboBoxSetting("Hardware target", target,
            target == PlcProjectRoot.ArduinoOptaLabel ? [target] : [target, PlcProjectRoot.ArduinoOptaLabel]);
        _hardware.SettingModels.Add(_target);

        var transport = root.Transport switch
        {
            PlcProjectRoot.SerialTransport => "Serial",
            PlcProjectRoot.UdpTransport => "UDP",
            _ => $"Unsupported ({root.Transport})"
        };
        _transport = new ComboBoxSetting("Transport", transport,
            transport is "Serial" or "UDP" ? ["Serial", "UDP"] : [transport, "Serial", "UDP"]);
        _serialPort = new TextBoxSetting("Serial port", root.SerialPort ?? "", "Optional");
        _baudRate = NumberSetting("Serial baud rate", root.BaudRate);
        _udpHost = new TextBoxSetting("UDP host", root.UdpHost ?? "", "Optional");
        _udpPort = NumberSetting("UDP port", root.UdpPort);
        _timeout = NumberSetting("Connection timeout (ms)", root.TimeoutMilliseconds);
        foreach (var setting in new TitledSetting[] { _transport, _serialPort, _baudRate, _udpHost, _udpPort, _timeout })
            _device.SettingModels.Add(setting);
    }

    public ObservableCollection<string> SettingCategories { get; } = ["Hardware", "Device connection"];
    public SettingsCollectionViewModel SettingsCollection => SelectedCategory == "Hardware" ? _hardware : _device;

    public string SelectedCategory
    {
        get => _selectedCategory;
        set
        {
            if (SetProperty(ref _selectedCategory, value))
                OnPropertyChanged(nameof(SettingsCollection));
        }
    }

    public async Task SaveAndCloseAsync(FlexibleWindow window)
    {
        if (_saving) return;
        if (_transport.Value is not ("Serial" or "UDP") ||
            !ReadPositive(_baudRate, int.MaxValue, out var baud) ||
            !ReadPositive(_udpPort, 65535, out var port) ||
            !ReadPositive(_timeout, int.MaxValue, out var timeout))
        {
            _logger.Error("Select Serial or UDP, enter positive baud and timeout values, and use a UDP port from 1 to 65535.",
                null, true, true, window.Host);
            return;
        }

        _saving = true;
        var oldTarget = _root.Properties.GetNode("target")?.DeepClone();
        var oldDevice = _root.Properties.GetNode("device")?.DeepClone();
        var saved = false;
        try
        {
            if (_target.Value is PlcProjectRoot.ArduinoOptaLabel)
                _root.Target = PlcProjectRoot.TargetArduinoOpta;
            _root.Transport = _transport.Value is "Serial" ? PlcProjectRoot.SerialTransport : PlcProjectRoot.UdpTransport;
            _root.SerialPort = ((string)_serialPort.Value).Trim();
            _root.BaudRate = baud;
            _root.UdpHost = ((string)_udpHost.Value).Trim();
            _root.UdpPort = port;
            _root.TimeoutMilliseconds = timeout;
            saved = await _manager.SaveProjectAsync(_root);
            if (saved) Close(window);
            else _logger.Error("Could not save PLC project settings.", null, true, true, window.Host);
        }
        finally
        {
            if (!saved)
            {
                Restore("target", oldTarget);
                Restore("device", oldDevice);
            }
            _saving = false;
        }
    }

    private void Restore(string key, System.Text.Json.Nodes.JsonNode? value)
    {
        if (value is null) _root.Properties.RemoveValue(key, out _);
        else _root.Properties.SetNode(key, value);
    }

    private static TextBoxSetting NumberSetting(string title, int value) =>
        new(title, value.ToString(CultureInfo.InvariantCulture), null);

    private static bool ReadPositive(TextBoxSetting setting, int maximum, out int number) =>
        int.TryParse(setting.Value as string, NumberStyles.Integer, CultureInfo.InvariantCulture, out number) &&
        number > 0 && number <= maximum;
}
