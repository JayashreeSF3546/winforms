Imports System.Drawing
Imports System.Threading
Imports System.Threading.Tasks

''' <summary>
'''  Displays startup progress while the application initializes.
''' </summary>
Friend NotInheritable Class StartupSplash
    Inherits Form

    Friend Sub New()
        Text = "Starting application"
        StartPosition = FormStartPosition.CenterScreen
        FormBorderStyle = FormBorderStyle.FixedDialog
        ShowInTaskbar = False
        MaximizeBox = False
        MinimizeBox = False
        AutoScaleMode = AutoScaleMode.Font
        ClientSize = New Size(360, 120)
        Padding = New Padding(24)

        Controls.Add(New Label With {
            .Dock = DockStyle.Fill,
            .Text = "Getting things ready...",
            .TextAlign = ContentAlignment.MiddleCenter
        })
        Controls.Add(New ProgressBar With {
            .Dock = DockStyle.Bottom,
            .Style = ProgressBarStyle.Marquee,
            .AccessibleName = "Startup progress"
        })
    End Sub

    Protected Overrides ReadOnly Property ShowWithoutActivation As Boolean
        Get
            Return True
        End Get
    End Property

    Friend Shared Function InitializeAsync(cancellationToken As CancellationToken) As Task
        ' Replace this example workload with your application's asynchronous initialization.
        Return Task.Delay(TimeSpan.FromSeconds(1), cancellationToken)
    End Function
End Class
