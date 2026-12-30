namespace Company.WinFormsBuilderApp1;

/// <summary>
///  Displays startup progress while the application initializes.
/// </summary>
internal sealed class StartupSplash : Form
{
    internal StartupSplash()
    {
        Text = "Starting application";
        StartPosition = FormStartPosition.CenterScreen;
        FormBorderStyle = FormBorderStyle.FixedDialog;
        ShowInTaskbar = false;
        MaximizeBox = false;
        MinimizeBox = false;
        AutoScaleMode = AutoScaleMode.Font;
        ClientSize = new Size(360, 120);
        Padding = new Padding(24);

        Controls.Add(new Label
        {
            Dock = DockStyle.Fill,
            Text = "Getting things ready...",
            TextAlign = ContentAlignment.MiddleCenter
        });
        Controls.Add(new ProgressBar
        {
            Dock = DockStyle.Bottom,
            Style = ProgressBarStyle.Marquee,
            AccessibleName = "Startup progress"
        });
    }

    protected override bool ShowWithoutActivation => true;

    internal static Task InitializeAsync(CancellationToken cancellationToken)
        // Replace this example workload with your application's asynchronous initialization.
        => Task.Delay(TimeSpan.FromSeconds(1), cancellationToken);
}
