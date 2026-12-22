Imports System
Imports System.Drawing
#If (UseUserSettings) Then
Imports System.Collections.Generic
Imports System.Text.Json
Imports System.Text.Json.Serialization.Metadata
#End If
Imports System.Windows.Forms.VisualStyles
Imports Microsoft.Extensions.DependencyInjection
Imports Microsoft.Extensions.Hosting
Imports Microsoft.Extensions.Logging
Imports Microsoft.Extensions.WinForms

''' <summary>
'''  Configures optional builder services and startup defaults before creating the main form.
''' </summary>
Friend Module Program
#If (UseUserSettings) Then
    Friend Const SettingsApplicationId As String = "WinFormsApp.9e5e07e6-0d1b-4661-9395-454a2335f647"
#End If

    <STAThread>
    Friend Sub Main()
        Dim builder As WinFormsApplicationBuilder = WinFormsApplication.CreateBuilder().UseHost(New HostBuilder())

#If (UseUserSettings) Then
        Dim typeInfo = DirectCast(JsonSerializerOptions.Default.GetTypeInfo(GetType(Dictionary(Of String, JsonElement))),
                                  JsonTypeInfo(Of Dictionary(Of String, JsonElement)))
        builder.Services.AddWinFormsUserSettingsService(
            applicationId:=SettingsApplicationId,
            schemaVersion:=1,
            typeInfo:=typeInfo,
            createDefaults:=Function() New Dictionary(Of String, JsonElement)())
#End If
#If (UseExceptionService) Then
        builder.Services.AddWinFormsExceptionService()
#End If
#If (UseLogging) Then
        builder.ConfigureLogging(Sub(logging) logging.UseWinFormsLogging())
#End If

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
