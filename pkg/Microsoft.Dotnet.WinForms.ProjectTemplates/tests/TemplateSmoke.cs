// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

using System.Diagnostics;
using System.Globalization;
using System.Runtime.ExceptionServices;
using System.Text.Json;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.WinForms;

/// <summary>
///  Exercises the generated entry point and observes its host without adding application test hooks.
/// </summary>
internal sealed class TemplateSmoke : IObserver<DiagnosticListener>, IObserver<KeyValuePair<string, object?>>, IDisposable
{
    private readonly List<IDisposable> _subscriptions = [];
    private readonly IDisposable _listeners;
    private IHost? _host;

    private TemplateSmoke()
    {
        _listeners = DiagnosticListener.AllListeners.Subscribe(this);
    }

    [STAThread]
    private static int Main(string[] args)
    {
        try
        {
            string scenario = args[0];
            switch (scenario)
            {
                case "services":
                    CheckUi(scenario, CheckServices);
                    break;
                case "settings-write":
                case "settings-read":
                    int value = int.Parse(args[1], CultureInfo.InvariantCulture);
                    CheckUi(scenario, host => CheckSettings(host, scenario == "settings-write", value, args[2]));

                    break;
                case "custom":
                    CheckUi(scenario, CheckDisabledServices);
                    break;
                case "designer":
                    using (Form1 form = new())
                    {
                        Check(!form.IsHandleCreated && form.Text == "Form1", "Parameterless construction must be UI-only.");
                    }

                    break;
                case "ui":
                case "host-stop":
                    CheckUi(scenario);
                    break;
                default:
                    throw new ArgumentException("Unknown template smoke scenario.");
            }

            Console.WriteLine($"PASS C#: {scenario}");

            return 0;
        }
        catch (Exception exception)
        {
            Console.Error.WriteLine(exception);

            return 1;
        }
    }

    private static void CheckServices(IHost host)
    {
        Check(host.Services.GetServices<ILoggerProvider>()
            .OfType<Microsoft.Extensions.Logging.Debug.DebugLoggerProvider>().Count() == 1,
            "The WinForms logging helper must register one Debug provider.");
        _ = host.Services.GetRequiredService<WinFormsExceptionLogging>();
        _ = host.Services.GetRequiredService<IUserSettingsService<Dictionary<string, JsonElement>>>();
    }

    private static void CheckDisabledServices(IHost host)
    {
        Check(!host.Services.GetServices<ILoggerProvider>()
            .OfType<Microsoft.Extensions.Logging.Debug.DebugLoggerProvider>().Any(),
            "The disabled Debug logging provider was registered.");
        Check(host.Services.GetService<WinFormsExceptionLogging>() is null
            && host.Services.GetService<IUserSettingsService<Dictionary<string, JsonElement>>>() is null,
            "A disabled service was registered.");
    }

    private static void CheckSettings(IHost host, bool write, int value, string applicationId)
    {
        var settings = host.Services.GetRequiredService<IUserSettingsService<Dictionary<string, JsonElement>>>();
        Task.Run(async () =>
        {
            const string Key = "test-value";
            Dictionary<string, JsonElement> preferences = await settings.LoadAsync().ConfigureAwait(false);
            if (write)
            {
                Check(preferences.Count == 0, "A new application must not see another application's settings.");
                preferences[Key] = JsonSerializer.SerializeToElement(value);
                UserSettingsCommit commit = await settings.SaveAsync(preferences).ConfigureAwait(false);
                await commit.NotificationCompletion.ConfigureAwait(false);
                Check(File.Exists(JsonUserSettingsOptions<Dictionary<string, JsonElement>>.GetSettingsPath(
                    applicationId)), "Settings were not saved to the generated application's store.");
            }
            else
            {
                Check(preferences.TryGetValue(Key, out JsonElement stored) && stored.GetInt32() == value,
                    "The app did not reload its own settings value.");
            }
        }).GetAwaiter().GetResult();
    }

    private static void CheckUi(string scenario, Action<IHost>? checkHost = null)
    {
        using TemplateSmoke capture = new();
        bool dispatched = false;
        bool disposed = false;
        Exception? failure = null;
        EventHandler idle = (_, _) =>
        {
            if (dispatched || Application.OpenForms.Count == 0)
            {
                return;
            }

            dispatched = true;
            Form form = Application.OpenForms[0]!;
            form.Disposed += (_, _) => disposed = true;
            try
            {
                Check(form is Form1 && form.Text == "Form1", "The generated startup form was not shown.");
                bool custom = scenario == "custom";
                Check(Application.HighDpiMode == (custom ? HighDpiMode.PerMonitorV2 : HighDpiMode.SystemAware)
                    && Application.ColorMode == (custom ? SystemColorMode.Dark : SystemColorMode.System)
                    && Application.DefaultFormRevealMode == (custom ? FormRevealMode.Classic : FormRevealMode.Deferred)
                    && Application.DefaultVisualStylesMode == (custom ? VisualStylesMode.Classic : VisualStylesMode.Net11),
                    "The fluent startup configuration was not applied.");
                IHost host = capture._host ?? throw new InvalidOperationException("The generated host was not built.");
                checkHost?.Invoke(host);

                if (scenario == "host-stop")
                {
                    host.Services.GetRequiredService<IHostApplicationLifetime>().StopApplication();
                }
                else
                {
                    form.Close();
                }
            }
            catch (Exception exception)
            {
                failure = exception;
                form.Close();
            }
        };
        Application.Idle += idle;
        try
        {
            Program.Main();
        }
        finally
        {
            Application.Idle -= idle;
        }

        if (failure is not null)
        {
            ExceptionDispatchInfo.Throw(failure);
        }

        Check(dispatched && disposed && Application.OpenForms.Count == 0, "UI dispatch/cleanup failed.");
    }

    private static void Check(bool condition, string message)
    {
        if (!condition)
        {
            throw new InvalidOperationException(message);
        }
    }

    public void OnNext(DiagnosticListener listener)
    {
        if (listener.Name == "Microsoft.Extensions.Hosting")
        {
            _subscriptions.Add(listener.Subscribe(this));
        }
    }

    public void OnNext(KeyValuePair<string, object?> notification)
    {
        if (notification.Key == "HostBuilt" && notification.Value is IHost host)
        {
            _host = host;
        }
    }

    public void OnCompleted()
    {
    }

    public void OnError(Exception error) => ExceptionDispatchInfo.Throw(error);

    public void Dispose()
    {
        _listeners.Dispose();
        foreach (IDisposable subscription in _subscriptions)
        {
            subscription.Dispose();
        }
    }
}
