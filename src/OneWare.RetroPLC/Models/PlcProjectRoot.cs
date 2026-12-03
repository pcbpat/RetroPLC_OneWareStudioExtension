using System.Text.Json.Nodes;
using OneWare.ProjectSystem.Models;

namespace OneWare.RetroPLC.Models;

public sealed class PlcProjectRoot(string projectFilePath) : UniversalProjectRoot(projectFilePath)
{
    public const string ProjectFileExtension = ".plcproj";
    public const string ProjectType = "RetroPLCProject";
    public const string TargetArduinoOpta = "arduino_opta/stm32h747xx/m7";
    public const string ArduinoOptaLabel = "Arduino Opta";
    public const string SerialTransport = "serial";
    public const string UdpTransport = "udp";
    public const int DefaultBaudRate = 115200;
    public const int DefaultUdpPort = 1337;
    public const int DefaultTimeoutMilliseconds = 10000;
    internal const string SourceFolder = "ProjectFiles";

    public override string ProjectTypeId => ProjectType;
    public string SourceDirectory => Path.Combine(RootFolderPath, SourceFolder);
    public string BuildDirectory => Path.Combine(RootFolderPath, "Build");

    // The native folder loader also queries absolute directory paths.
    public override bool IsPathIncluded(string path) =>
        base.IsPathIncluded(Path.IsPathFullyQualified(path) ? Path.GetRelativePath(RootFolderPath, path) : path);

    public string Target
    {
        get => Properties.GetString("target") ?? TargetArduinoOpta;
        set => Properties.SetString("target", value);
    }

    public string Transport
    {
        get => Properties.GetString("device/transport") ?? SerialTransport;
        set => Properties.SetString("device/transport", value);
    }

    public string? SerialPort
    {
        get => Properties.GetString("device/serialPort");
        set => SetOptional("device/serialPort", value);
    }

    public int BaudRate
    {
        get => ReadInt("device/baudRate", DefaultBaudRate);
        set => Properties.SetNode("device/baudRate", JsonValue.Create(value));
    }

    public string? UdpHost
    {
        get => Properties.GetString("device/udpHost");
        set => SetOptional("device/udpHost", value);
    }

    public int UdpPort
    {
        get => ReadInt("device/udpPort", DefaultUdpPort);
        set => Properties.SetNode("device/udpPort", JsonValue.Create(value));
    }

    public int TimeoutMilliseconds
    {
        get => ReadInt("device/timeoutMilliseconds", DefaultTimeoutMilliseconds);
        set => Properties.SetNode("device/timeoutMilliseconds", JsonValue.Create(value));
    }

    private int ReadInt(string key, int fallback) =>
        Properties.GetNode(key) is JsonValue value && value.TryGetValue<int>(out var number) ? number : fallback;

    private void SetOptional(string key, string? value)
    {
        if (string.IsNullOrWhiteSpace(value)) Properties.RemoveValue(key, out _);
        else Properties.SetString(key, value);
    }
}
