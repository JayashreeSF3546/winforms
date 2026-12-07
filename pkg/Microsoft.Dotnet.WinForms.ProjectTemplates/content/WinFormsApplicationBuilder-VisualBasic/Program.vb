Imports System
Imports System.Drawing
Imports System.Windows.Forms.VisualStyles
Imports Microsoft.Extensions.DependencyInjection
Imports Microsoft.Extensions.Hosting
Imports Microsoft.Extensions.Logging
Imports Microsoft.Extensions.WinForms

''' <summary>
'''  Configures optional builder services and startup defaults before creating the main form.
''' </summary>
Friend Module Program
    <STAThread>
    Friend Sub Main()
        Dim builder As WinFormsApplicationBuilder = WinFormsApplication.CreateBuilder().UseHost(New HostBuilder())

        builder.Services.AddWinFormsUserSettingsService()
        builder.Services.AddWinFormsExceptionService()
        builder.ConfigureLogging(Sub(logging) logging.UseWinFormsLogging())

        builder.UseStartupForm(Of Form1)().
            UseHighDpiMode(HighDpiMode.SystemAware).
            UseColorMode(SystemColorMode.System).
            UseTextRendering(False).
            UseLegacyVisualStyles().
            UseFormRevealMode(FormRevealMode.Deferred).
            UseVisualStylesMode(VisualStylesMode.Net11).
            UseDefaultFont(SystemFonts.DefaultFont).
            UseUnhandledExceptionMode(UnhandledExceptionMode.CatchException).
            UseVisualStyleState(VisualStyleState.ClientAndNonClientAreasEnabled)

        Using app As WinFormsApplication = builder.Build()
            app.Run()
        End Using
    End Sub

End Module
