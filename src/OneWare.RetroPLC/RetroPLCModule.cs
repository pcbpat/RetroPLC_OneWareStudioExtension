using Microsoft.Extensions.DependencyInjection;
using OneWare.Essentials.Services;
using OneWare.RetroPLC.Language;

namespace OneWare.RetroPLC;

public class RetroPLCModule : OneWareModuleBase
{
    public override void RegisterServices(IServiceCollection services)
    {
    }

    public override void Initialize(IServiceProvider serviceProvider)
    {
        var languages = serviceProvider.Resolve<ILanguageManager>();
        languages.RegisterTextMateLanguage(LanguageServiceSTruCpp.LanguageId,
            "avares://OneWare.RetroPLC/Assets/Grammars/structured-text.tmLanguage.json", ".st");
        serviceProvider.Resolve<IErrorService>().RegisterErrorSource(LanguageServiceSTruCpp.ServiceName);
        serviceProvider.Resolve<IFileIconService>().RegisterFileIcon("FileIcon.Document", ".st");
        languages.RegisterService(typeof(LanguageServiceSTruCpp), true, ".st");
    }
}
