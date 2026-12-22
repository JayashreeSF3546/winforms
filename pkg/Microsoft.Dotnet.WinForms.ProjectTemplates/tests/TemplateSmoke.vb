' Licensed to the .NET Foundation under one or more agreements.
' The .NET Foundation licenses this file to you under the MIT license.

Imports System
Imports System.Collections.Generic
Imports System.Diagnostics
Imports System.Globalization
Imports System.IO
Imports System.Linq
Imports System.Runtime.ExceptionServices
Imports System.Text.Json
Imports System.Threading.Tasks
Imports Microsoft.Extensions.DependencyInjection
Imports Microsoft.Extensions.Hosting
Imports Microsoft.Extensions.Logging
Imports Microsoft.Extensions.WinForms

''' <summary>
'''  Exercises the generated entry point and observes its host without adding application test hooks.
''' </summary>
Friend NotInheritable Class TemplateSmoke
    Implements IObserver(Of DiagnosticListener), IObserver(Of KeyValuePair(Of String, Object)), IDisposable

    Private ReadOnly _subscriptions As New List(Of IDisposable)()
    Private ReadOnly _listeners As IDisposable
    Private _host As IHost

    Private Sub New()
        _listeners = DiagnosticListener.AllListeners.Subscribe(Me)
    End Sub

    <STAThread>
    Public Shared Function Main(args As String()) As Integer
        Try
            Dim scenario As String = args(0)
            Select Case scenario
                Case "services"
                    CheckUi(scenario, AddressOf CheckServices)
                Case "settings-write", "settings-read"
                    Dim value As Integer = Integer.Parse(args(1), CultureInfo.InvariantCulture)
                    CheckUi(scenario, Sub(host) CheckSettings(host, scenario = "settings-write", value, args(2)))
                Case "custom"
                    CheckUi(scenario, AddressOf CheckDisabledServices)
                Case "designer"
                    Using form As New Form1()
                        Check(Not form.IsHandleCreated AndAlso form.Text = "Form1", "Parameterless construction must be UI-only.")
                    End Using
                Case "ui", "host-stop"
                    CheckUi(scenario)
                Case Else
                    Throw New ArgumentException("Unknown template smoke scenario.")
            End Select

            Console.WriteLine($"PASS VB: {scenario}")

            Return 0
        Catch exception As Exception
            Console.Error.WriteLine(exception)

            Return 1
        End Try
    End Function

    Private Shared Sub CheckServices(host As IHost)
        Check(host.Services.GetServices(Of ILoggerProvider)().
            OfType(Of Microsoft.Extensions.Logging.Debug.DebugLoggerProvider)().Count() = 1,
            "The WinForms logging helper must register one Debug provider.")
        host.Services.GetRequiredService(Of WinFormsExceptionLogging)()
        host.Services.GetRequiredService(Of IUserSettingsService(Of Dictionary(Of String, JsonElement)))()
    End Sub

    Private Shared Sub CheckDisabledServices(host As IHost)
        Check(Not host.Services.GetServices(Of ILoggerProvider)().
            OfType(Of Microsoft.Extensions.Logging.Debug.DebugLoggerProvider)().Any(),
            "The disabled Debug logging provider was registered.")
        Check(host.Services.GetService(Of WinFormsExceptionLogging)() Is Nothing AndAlso
              host.Services.GetService(Of IUserSettingsService(Of Dictionary(Of String, JsonElement)))() Is Nothing,
              "A disabled service was registered.")
    End Sub

    Private Shared Sub CheckSettings(host As IHost, write As Boolean, value As Integer, applicationId As String)
        Dim settings = host.Services.GetRequiredService(Of IUserSettingsService(Of Dictionary(Of String, JsonElement)))()
        Task.Run(
            Async Function()
                Const Key As String = "test-value"
                Dim preferences As Dictionary(Of String, JsonElement) = Await settings.LoadAsync().ConfigureAwait(False)
                If write Then
                    Check(preferences.Count = 0, "A new application must not see another application's settings.")
                    preferences(Key) = JsonSerializer.SerializeToElement(value)
                    Dim commit As UserSettingsCommit = Await settings.SaveAsync(preferences).ConfigureAwait(False)
                    Await commit.NotificationCompletion.ConfigureAwait(False)
                    Check(File.Exists(JsonUserSettingsOptions(Of Dictionary(Of String, JsonElement)).GetSettingsPath(
                        applicationId)), "Settings were not saved to the generated application's store.")
                Else
                    Dim stored As JsonElement
                    Check(preferences.TryGetValue(Key, stored) AndAlso stored.GetInt32() = value,
                          "The app did not reload its own settings value.")
                End If
            End Function).GetAwaiter().GetResult()
    End Sub

    Private Shared Sub CheckUi(scenario As String, Optional checkHost As Action(Of IHost) = Nothing)
        Using capture As New TemplateSmoke()
            Dim dispatched As Boolean = False
            Dim disposed As Boolean = False
            Dim failure As Exception = Nothing
            Dim idle As EventHandler =
                Sub(sender, arguments)
                    If dispatched OrElse Application.OpenForms.Count = 0 Then
                        Return
                    End If

                    dispatched = True
                    Dim form As Form = Application.OpenForms(0)
                    AddHandler form.Disposed, Sub(disposedSender, disposedArguments) disposed = True
                    Try
                        Check(TypeOf form Is Form1 AndAlso form.Text = "Form1", "The generated startup form was not shown.")
                        Dim custom As Boolean = scenario = "custom"
                        Check(Application.HighDpiMode = If(custom, HighDpiMode.PerMonitorV2, HighDpiMode.SystemAware) AndAlso
                              Application.ColorMode = If(custom, SystemColorMode.Dark, SystemColorMode.System) AndAlso
                              Application.DefaultFormRevealMode = If(custom, FormRevealMode.Classic, FormRevealMode.Deferred) AndAlso
                              Application.DefaultVisualStylesMode = If(custom, VisualStylesMode.Classic, VisualStylesMode.Net11),
                              "The fluent startup configuration was not applied.")
                        Dim host As IHost = capture._host
                        Check(host IsNot Nothing, "The generated host was not built.")
                        checkHost?.Invoke(host)

                        If scenario = "host-stop" Then
                            host.Services.GetRequiredService(Of IHostApplicationLifetime)().StopApplication()
                        Else
                            form.Close()
                        End If
                    Catch exception As Exception
                        failure = exception
                        form.Close()
                    End Try
                End Sub
            AddHandler Application.Idle, idle
            Try
                Program.Main()
            Finally
                RemoveHandler Application.Idle, idle
            End Try

            If failure IsNot Nothing Then
                ExceptionDispatchInfo.Throw(failure)
            End If

            Check(dispatched AndAlso disposed AndAlso Application.OpenForms.Count = 0, "UI dispatch/cleanup failed.")
        End Using
    End Sub

    Private Shared Sub Check(condition As Boolean, message As String)
        If Not condition Then
            Throw New InvalidOperationException(message)
        End If
    End Sub

    Public Sub OnNext(listener As DiagnosticListener) Implements IObserver(Of DiagnosticListener).OnNext
        If listener.Name = "Microsoft.Extensions.Hosting" Then
            _subscriptions.Add(listener.Subscribe(Me))
        End If
    End Sub

    Public Sub OnNext(notification As KeyValuePair(Of String, Object)) Implements IObserver(Of KeyValuePair(Of String, Object)).OnNext
        If notification.Key = "HostBuilt" AndAlso TypeOf notification.Value Is IHost Then
            _host = DirectCast(notification.Value, IHost)
        End If
    End Sub

    Public Sub OnCompleted() Implements IObserver(Of DiagnosticListener).OnCompleted,
        IObserver(Of KeyValuePair(Of String, Object)).OnCompleted
    End Sub

    Public Sub OnError(exception As Exception) Implements IObserver(Of DiagnosticListener).OnError,
        IObserver(Of KeyValuePair(Of String, Object)).OnError
        ExceptionDispatchInfo.Throw(exception)
    End Sub

    Public Sub Dispose() Implements IDisposable.Dispose
        _listeners.Dispose()
        For Each subscription As IDisposable In _subscriptions
            subscription.Dispose()
        Next
    End Sub
End Class
