// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.


namespace WinFormsControlsTest;

[DesignerCategory("code")]
public partial class MainForm : Form
{
    public MainForm()
    {
        var addButton = new Button { Text = "1. Add TabPage", Dock = DockStyle.Top };
        var clearButton = new Button { Text = "2. Clear controls", Dock = DockStyle.Top };
        var page = new TabPage("Invalid child");

        addButton.Click += (sender, e) =>
        {
            try
            {
                Controls.Add(page);
            }
            catch (ArgumentException ex)
            {
                MessageBox.Show(
                    $"{ex.GetType().Name}\n" +
                    $"In Form.Controls: {Controls.Contains(page)}\n" +
                    $"Parent is null: {page.Parent is null}");
            }
        };

        clearButton.Click += (sender, e) =>
        {
            MessageBox.Show($"Before Clear: {Controls.Count}");
            Controls.Clear();
            MessageBox.Show($"After Clear: {Controls.Count}");
        };

        Controls.Add(clearButton);
        Controls.Add(addButton);
    }
}
