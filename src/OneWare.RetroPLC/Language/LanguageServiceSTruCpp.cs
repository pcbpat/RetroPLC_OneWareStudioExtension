using Microsoft.Extensions.Logging;
using OmniSharp.Extensions.LanguageServer.Protocol.Models;
using OneWare.Essentials.LanguageService;
using OneWare.Essentials.Services;
using OneWare.Essentials.ViewModels;
using OneWare.RetroPLC.Helpers;

namespace OneWare.RetroPLC.Language;

public sealed class LanguageServiceSTruCpp(string workspace, IPaths paths, ISettingsService settings, ILogger logger)
    : LanguageServiceLsp(ServiceName, workspace)
{
    internal const string ServiceName = "STruCpp";
    internal const string LanguageId = "structured-text";

    private string? _node;
    private string? _strucppHome;
    private string? _reportedProblem;

    public override Task ActivateAsync()
    {
        if (IsActivated)
            return Task.CompletedTask;

        var problem = ResolveLaunchPaths();
        if (problem is null)
        {
            _reportedProblem = null;
            return base.ActivateAsync();
        }

        if (problem != _reportedProblem)
        {
            _reportedProblem = problem;
            logger.Warning($"STruCpp language server unavailable. {problem}");
        }

        return Task.CompletedTask;
    }

    private string? ResolveLaunchPaths()
    {
        if (!OperatingSystem.IsLinux() && !OperatingSystem.IsMacOS())
            return "The bundled language-server launcher requires Linux or macOS.";

        _node = NodeLocator.Find(paths);
        if (_node is null)
        {
            var nodeDirectory = Path.Combine(paths.NativeToolsDirectory, "NodeJS");
            return Directory.Exists(nodeDirectory)
                ? $"No NodeJS executable found under '{nodeDirectory}'. Reinstall NodeJS through OneWare's Extension Manager."
                : $"NodeJS NativeTool directory '{nodeDirectory}' is missing or inaccessible. " +
                  "Install NodeJS through OneWare's Extension Manager.";
        }

        _strucppHome = STruCppLocator.Find(paths, settings, out var problem);
        if (_strucppHome is null)
            return problem;

        var adapterDirectory = Path.Combine(
            Path.GetDirectoryName(typeof(LanguageServiceSTruCpp).Assembly.Location)!, "LanguageServer");
        var launcher = Path.Combine(adapterDirectory, "launch-language-server.sh");
        if (!File.Exists(launcher) || !File.Exists(Path.Combine(adapterDirectory, "language-server.mjs")))
            return $"The bundled launcher or adapter is missing from '{adapterDirectory}'. Rebuild the extension.";

        ExecutablePath = launcher;
        return null;
    }

    public override IReadOnlyCollection<KeyValuePair<string, string>> GetExtraEnvironmentVariables() =>
    [
        new("NODE_EXECUTABLE", _node!),
        new("STRUCPP_HOME", _strucppHome!)
    ];

    public override ITypeAssistance GetTypeAssistance(IEditor editor) => new TypeAssistanceSTruCpp(editor, this);

    // STruCpp 0.8.1 can replace the entire declaration when renaming a variable.
    public override Task<RangeOrPlaceholderRange?> PrepareRenameAsync(string fullPath, Position pos) =>
        Task.FromResult<RangeOrPlaceholderRange?>(null);

    public override Task<WorkspaceEdit?> RequestRenameAsync(string fullPath, Position pos, string newName) =>
        Task.FromResult<WorkspaceEdit?>(null);
}
