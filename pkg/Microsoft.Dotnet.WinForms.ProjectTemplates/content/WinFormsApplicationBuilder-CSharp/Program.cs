#if (UseUserSettings)
using System.Text.Json;
using System.Text.Json.Serialization;
#endif
using System.Windows.Forms.VisualStyles;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.WinForms;

namespace Company.WinFormsBuilderApp1;

/// <summary>
///  Configures optional builder services and startup defaults before creating the main form.
/// </summary>
internal static class Program
{
#if (UseUserSettings)
    internal const string SettingsApplicationId = "WinFormsApp.9e5e07e6-0d1b-4661-9395-454a2335f647";
#endif

    [STAThread]
    internal static void Main()
    {
        WinFormsApplicationBuilder builder = WinFormsApplication.CreateBuilder().UseHost(new HostBuilder());

#if (UseUserSettings)
        builder.Services.AddWinFormsUserSettingsService(
            applicationId: SettingsApplicationId,
            schemaVersion: 1,
            typeInfo: SettingsJsonContext.Default.DictionaryStringJsonElement,
            createDefaults: static () => new Dictionary<string, JsonElement>());
#endif
#if (UseExceptionService)
        builder.Services.AddWinFormsExceptionService();
#endif
#if (UseLogging)
        builder.Logging.UseWinFormsLogging();
#endif

        builder.UseStartupForm<Form1>()
            .UseHighDpiMode(HighDpiMode.SystemAware)
            .UseColorMode(SystemColorMode.System)
            .UseTextRendering(false)
            .UseLegacyVisualStyles()
            .UseFormRevealMode(FormRevealMode.Deferred)
            .UseVisualStylesMode(VisualStylesMode.Net11)
            .UseDefaultFont(SystemFonts.DefaultFont)
            .UseUnhandledExceptionMode(UnhandledExceptionMode.CatchException)
            .UseVisualStyleState(VisualStyleState.ClientAndNonClientAreasEnabled);

        using WinFormsApplication app = builder.Build();
        app.Run();
    }
}

#if (UseUserSettings)
/// <summary>
///  Provides JSON metadata for the default settings dictionary.
/// </summary>
[JsonSerializable(typeof(Dictionary<string, JsonElement>))]
internal sealed partial class SettingsJsonContext : JsonSerializerContext
{
}
#endif
