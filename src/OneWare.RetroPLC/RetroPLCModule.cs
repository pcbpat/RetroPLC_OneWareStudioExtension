using Microsoft.Extensions.DependencyInjection;
using OneWare.Essentials.Models;
using OneWare.Essentials.Services;
using OneWare.RetroPLC.Helpers;
using OneWare.RetroPLC.Language;

namespace OneWare.RetroPLC;

public class RetroPLCModule : OneWareModuleBase
{
    public const string STruCppPathSetting = "RetroPLC_STruCppPath";

    public override void RegisterServices(IServiceCollection services)
    {
    }

    public override void Initialize(IServiceProvider serviceProvider)
    {
        var paths = serviceProvider.Resolve<IPaths>();
        serviceProvider.Resolve<ISettingsService>().RegisterSetting("Languages", "Structured Text", STruCppPathSetting,
            new FolderPathSetting("STruCpp installation directory", "", "Automatic (NativeTools/STruCpp)",
                paths.NativeToolsDirectory,
                directory => string.IsNullOrWhiteSpace(directory) || STruCppLocator.Validate(directory) is null)
            {
                HoverDescription = "Select the absolute folder containing package.json, package-lock.json and " +
                                   "node_modules/strucpp with its language server and compiler. Clear the path " +
                                   "to use NativeTools/STruCpp."
            });

        var languages = serviceProvider.Resolve<ILanguageManager>();
        languages.RegisterTextMateLanguage(LanguageServiceSTruCpp.LanguageId,
            "avares://OneWare.RetroPLC/Assets/Grammars/structured-text.tmLanguage.json", ".st");
        serviceProvider.Resolve<IErrorService>().RegisterErrorSource(LanguageServiceSTruCpp.ServiceName);
        serviceProvider.Resolve<IFileIconService>().RegisterFileIcon("FileIcon.Document", ".st");
        languages.RegisterService(typeof(LanguageServiceSTruCpp), true, ".st");
    }
}
