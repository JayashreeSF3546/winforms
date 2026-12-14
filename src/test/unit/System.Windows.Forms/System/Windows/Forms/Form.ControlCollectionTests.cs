// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

#nullable disable

namespace System.Windows.Forms.Tests;

public class Form_ControlCollection
{
    [WinFormsFact]
    public void ControlCollection_Ctor_Control()
    {
        using Form owner = new();
        Form.ControlCollection collection = new(owner);

        Assert.Empty(collection);
        Assert.False(collection.IsReadOnly);
        Assert.Same(owner, collection.Owner);
    }

    [WinFormsFact]
    public void ControlCollection_Ctor_NullOwner_ThrowsArgumentNullException()
    {
        Assert.Throws<ArgumentNullException>("owner", () => new Form.ControlCollection(null));
    }

    [WinFormsFact]
    public void ControlCollection_Add_InvalidTabPageParent_DoesNotLeaveHalfAddedControl()
    {
        using Form form = new();
        using TabPage tabPage = new();

        int oldCount = form.Controls.Count;

        Assert.Throws<ArgumentException>(() => form.Controls.Add(tabPage));

        Assert.Equal(oldCount, form.Controls.Count);
        Assert.False(form.Controls.Contains(tabPage));
        Assert.Null(tabPage.Parent);
    }

    [WinFormsFact]
    public void ControlCollection_Add_InvalidTabPageParent_RestoresOriginalParent()
    {
        using Form form = new();
        using TabControl tabControl = new();
        using TabPage firstTabPage = new();
        using TabPage tabPage = new() { TabIndex = 5 };
        using TabPage lastTabPage = new();

        tabControl.TabPages.AddRange([firstTabPage, tabPage, lastTabPage]);

        int originalPageIndex = tabControl.TabPages.IndexOf(tabPage);
        int originalTabIndex = tabPage.TabIndex;

        Assert.Throws<ArgumentException>(() => form.Controls.Add(tabPage));

        Assert.Empty(form.Controls);
        Assert.Same(tabControl, tabPage.Parent);
        Assert.Same(tabPage, tabControl.TabPages[originalPageIndex]);
        Assert.Equal(originalTabIndex, tabPage.TabIndex);
    }

    [WinFormsFact]
    public void ControlCollection_Add_InvalidTabPageParent_RestoresPageAfterSiblingRemoved()
    {
        using Form form = new();
        using TabControl tabControl = new();
        using TabPage firstPage = new();
        using TabPage secondPage = new();
        using TabPage movedPage = new();
        tabControl.TabPages.AddRange([firstPage, secondPage, movedPage]);
        tabControl.ControlRemoved += (_, e) =>
        {
            if (e.Control == movedPage)
            {
                tabControl.TabPages.Remove(firstPage);
            }
        };

        Assert.Throws<ArgumentException>(() => form.Controls.Add(movedPage));

        Assert.Empty(form.Controls);
        Assert.Null(firstPage.Parent);
        Assert.Same(tabControl, movedPage.Parent);
        Assert.Equal<TabPage>([secondPage, movedPage], tabControl.TabPages.Cast<TabPage>());
        Assert.Equal<Control>([secondPage, movedPage], tabControl.Controls.Cast<Control>());
    }

    [WinFormsTheory]
    [InlineData(true)]
    [InlineData(false)]
    public void ControlCollection_Add_InvalidTabPageParent_RollbackCallbackPreservesParentingAndVisibility(bool moveSelectedPage)
    {
        using Form form = new();
        using TabControl tabControl = new();
        using TabPage movedPage = new() { TabIndex = 5 };
        using TabPage otherPage = new();
        tabControl.TabPages.AddRange([movedPage, otherPage]);
        form.Controls.Add(tabControl);
        form.Show();
        tabControl.SelectedTab = moveSelectedPage ? movedPage : otherPage;
        _ = movedPage.Handle;
        _ = otherPage.Handle;

        Assert.True(tabControl.Visible);
        Assert.Equal(moveSelectedPage, movedPage.Visible);
        Assert.Equal(!moveSelectedPage, otherPage.Visible);

        bool rollbackCallbackCalled = false;
        movedPage.ParentChanged += (_, _) =>
        {
            if (movedPage.Parent == tabControl)
            {
                rollbackCallbackCalled = true;
                throw new InvalidOperationException();
            }
        };

        Assert.Throws<ArgumentException>(() => form.Controls.Add(movedPage));

        Assert.True(rollbackCallbackCalled);
        Assert.Same(tabControl, Assert.Single(form.Controls));
        Assert.Same(tabControl, movedPage.Parent);
        Assert.Same(tabControl, otherPage.Parent);
        Assert.Equal<TabPage>([movedPage, otherPage], tabControl.TabPages.Cast<TabPage>());
        Assert.Equal<Control>([movedPage, otherPage], tabControl.Controls.Cast<Control>());
        Assert.Equal(5, movedPage.TabIndex);
        Assert.Equal(tabControl.Handle, PInvoke.GetParent(movedPage));
        Assert.Equal(tabControl.Handle, PInvoke.GetParent(otherPage));
        Assert.Same(tabControl.SelectedTab, Assert.Single(tabControl.TabPages.Cast<TabPage>(), page => page.Visible));
        Assert.Equal(movedPage.Visible, (bool)PInvoke.IsWindowVisible(movedPage));
        Assert.Equal(otherPage.Visible, (bool)PInvoke.IsWindowVisible(otherPage));
    }

    [WinFormsFact]
    public void ControlCollection_Clear_AfterFailedTabPageAdd_DoesNotHang()
    {
        using Form form = new();
        using Button button = new();
        using TabPage tabPage = new();

        form.Controls.Add(button);

        Assert.Throws<ArgumentException>(() => form.Controls.Add(tabPage));

        // Check the invariant before Clear so a regression fails instead of hanging.
        Assert.Same(button, Assert.Single(form.Controls));
        Assert.Null(tabPage.Parent);

        form.Controls.Clear();

        Assert.Empty(form.Controls);
        Assert.Null(button.Parent);
        Assert.Null(tabPage.Parent);
    }

    [WinFormsTheory]
    [InlineData(null, 8)]
    [InlineData(3, 3)]
    public void ControlCollection_Add_InvalidTabPageParent_PreservesTabIndexForValidParent(int? tabIndex, int expectedTabIndex)
    {
        using Form form = new();
        using TabPage tabPage = new();
        using TabControl tabControl = new();
        using TabPage existingTabPage = new() { TabIndex = 7 };

        if (tabIndex is int index)
        {
            tabPage.TabIndex = index;
        }

        Assert.Throws<ArgumentException>(() => form.Controls.Add(tabPage));

        Assert.Empty(form.Controls);
        Assert.Null(tabPage.Parent);
        Assert.Equal(tabIndex ?? 0, tabPage.TabIndex);

        tabControl.Controls.Add(existingTabPage);
        tabControl.Controls.Add(tabPage);

        Assert.Same(tabControl, tabPage.Parent);
        Assert.Equal(expectedTabIndex, tabPage.TabIndex);
    }

    [WinFormsTheory]
    [InlineData(false)]
    [InlineData(true)]
    public void ControlCollection_Add_ParentChangedThrows_PreservesAssignedParent(bool createHandle)
    {
        using Form form = new();
        using Button existingControl = new() { TabIndex = 5 };
        using Control control = new();
        InvalidOperationException exception = new();

        form.Controls.Add(existingControl);

        if (createHandle)
        {
            form.CreateControl(ignoreVisible: true);
            _ = control.Handle;
            Assert.True(form.Created);
            Assert.NotEqual(form.Handle, PInvoke.GetParent(control));
        }

        void ParentChangedHandler(object sender, EventArgs e) => throw exception;

        control.ParentChanged += ParentChangedHandler;
        try
        {
            Assert.Same(exception, Assert.Throws<InvalidOperationException>(() => form.Controls.Add(control)));
        }
        finally
        {
            control.ParentChanged -= ParentChangedHandler;
        }

        Assert.Same(form, control.Parent);
        Assert.Contains(control, form.Controls.Cast<Control>());
        Assert.Equal(6, control.TabIndex);
        Assert.Equal(createHandle, control.IsHandleCreated);

        if (createHandle)
        {
            Assert.Equal(form.Handle, PInvoke.GetParent(control));
        }
    }

    [WinFormsFact]
    public void ControlCollection_Add_ParentChangedRemovesControl_DoesNotReattachNativeWindow()
    {
        using Panel source = new();
        using Form destination = new();
        using Control control = new();
        source.Controls.Add(control);
        source.CreateControl();
        destination.CreateControl(ignoreVisible: true);
        Assert.Equal(source.Handle, PInvoke.GetParent(control));

        control.ParentChanged += (_, _) =>
        {
            if (control.Parent == destination)
            {
                destination.Controls.Remove(control);
            }
        };

        destination.Controls.Add(control);

        Assert.Null(control.Parent);
        Assert.Empty(source.Controls);
        Assert.Empty(destination.Controls);
        Assert.True(control.IsHandleCreated);
        Assert.NotEqual(destination.Handle, PInvoke.GetParent(control));
    }
}
