using Microsoft.Extensions.Logging;
using OmniSharp.Extensions.LanguageServer.Protocol.Models;
using OneWare.Essentials.LanguageService;
using OneWare.Essentials.Services;
using OneWare.Essentials.ViewModels;
using OneWare.RetroPLC.Helpers;

namespace OneWare.RetroPLC.Language;

public sealed class LanguageServiceSTruCpp(string workspace, IPaths paths, ILogger logger)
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
            return $"Install the OneWare NodeJS NativeTool under '{paths.NativeToolsDirectory}'.";

        _strucppHome = Environment.GetEnvironmentVariable("STRUCPP_HOME")
                       ?? Path.Combine(paths.NativeToolsDirectory, "STruCpp");
        if (!Path.IsPathFullyQualified(_strucppHome) ||
            !File.Exists(Path.Combine(_strucppHome, "package.json")) ||
            !File.Exists(Path.Combine(_strucppHome, "node_modules", "strucpp", "package.json")) ||
            !File.Exists(Path.Combine(_strucppHome, "node_modules", "strucpp", "dist", "browser-server.js")))
            return $"Expected a provisioned STruCpp installation at '{_strucppHome}'. " +
                   "For development, run 'pixi run setup-strucpp' and set STRUCPP_HOME to the absolute STruCpp directory.";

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
