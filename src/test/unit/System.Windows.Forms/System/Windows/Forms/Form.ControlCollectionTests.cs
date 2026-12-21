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

    [WinFormsTheory]
    [InlineData(false, false)]
    [InlineData(true, false)]
    [InlineData(true, true)]
    public void ControlCollection_Add_TabPage_ThrowsWithoutChangingParentOrCollection(bool hasParent, bool createHandles)
    {
        using Form form = new();
        using TabControl tabControl = new();
        using TabPage sibling = new();
        using TabPage page = new();
        using Button button = new();
        form.Controls.Add(button);

        if (hasParent)
        {
            tabControl.TabPages.Add(sibling);
            tabControl.TabPages.Add(page);
            tabControl.SelectedTab = page;
        }

        IntPtr pageHandle = IntPtr.Zero;
        HWND nativeParent = default;
        if (createHandles)
        {
            _ = form.Handle;
            _ = tabControl.Handle;
            pageHandle = page.Handle;
            nativeParent = PInvoke.GetParent(page);
            Assert.Equal(tabControl.HWND, nativeParent);
        }

        int parentChangedCount = 0;
        int controlRemovedCount = 0;
        page.ParentChanged += (_, _) => parentChangedCount++;
        tabControl.ControlRemoved += (_, _) => controlRemovedCount++;
        form.ControlAdded += (_, e) => Assert.NotSame(page, e.Control);

        Assert.Throws<ArgumentException>(() => form.Controls.Add(page));
        Assert.Same(button, Assert.Single(form.Controls));
        Assert.Same(hasParent ? tabControl : null, page.Parent);
        Assert.Equal(0, parentChangedCount);
        Assert.Equal(0, controlRemovedCount);
        Assert.Equal(createHandles, page.IsHandleCreated);
        if (createHandles)
        {
            Assert.Equal(pageHandle, page.Handle);
            Assert.Equal(nativeParent, PInvoke.GetParent(page));
        }

        if (hasParent)
        {
            Assert.Collection(tabControl.TabPages.Cast<TabPage>(),
                tab => Assert.Same(sibling, tab),
                tab => Assert.Same(page, tab));
            Assert.Same(page, tabControl.SelectedTab);
        }

        form.Controls.Clear();

        Assert.Empty(form.Controls);
        Assert.Null(button.Parent);
    }
}
