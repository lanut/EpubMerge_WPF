using System.Collections.ObjectModel;
using System.Collections.Specialized;
using EpubMerge.Gui;
using EpubMerge.Gui.WinUI;
using Xunit;

namespace EpubMerge.Presentation.Tests;

public sealed class FileListAdapterTests
{
    [Theory]
    [InlineData(0, 3)]
    [InlineData(3, 0)]
    [InlineData(1, 2)]
    [InlineData(2, 1)]
    [InlineData(1, 1)]
    public void Move_emits_only_local_changes_and_guards_the_entire_update(int oldIndex, int newIndex)
    {
        var source = CreateFiles();
        using var adapter = new FileListAdapter(source);
        var moved = source[oldIndex];
        var changes = new List<NotifyCollectionChangedEventArgs>();
        var completed = 0;
        ((INotifyCollectionChanged)adapter.Items).CollectionChanged += (_, args) =>
        {
            Assert.True(adapter.IsUpdating);
            changes.Add(args);
        };
        adapter.Updated += (_, _) =>
        {
            Assert.False(adapter.IsUpdating);
            Assert.Equal(source.ToArray(), adapter.Items.ToArray());
            completed++;
        };

        source.Move(oldIndex, newIndex);

        Assert.Equal(1, completed);
        if (oldIndex == newIndex)
        {
            Assert.Empty(changes);
            return;
        }
        Assert.Collection(changes,
            removed =>
            {
                Assert.Equal(NotifyCollectionChangedAction.Remove, removed.Action);
                Assert.Equal(oldIndex, removed.OldStartingIndex);
                Assert.Same(moved, Assert.Single(removed.OldItems!.Cast<BookFile>()));
            },
            added =>
            {
                Assert.Equal(NotifyCollectionChangedAction.Add, added.Action);
                Assert.Equal(newIndex, added.NewStartingIndex);
                Assert.Same(moved, Assert.Single(added.NewItems!.Cast<BookFile>()));
            });
    }

    [Fact]
    public void Other_source_changes_remain_incremental_and_work_after_reset()
    {
        var source = CreateFiles();
        using var adapter = new FileListAdapter(source);
        Assert.Equal(source.ToArray(), adapter.Items.ToArray());
        var actions = new List<NotifyCollectionChangedAction>();
        ((INotifyCollectionChanged)adapter.Items).CollectionChanged += (_, args) => actions.Add(args.Action);
        adapter.Updated += (_, _) => Assert.Equal(source.ToArray(), adapter.Items.ToArray());

        source.Insert(1, new BookFile("inserted.epub"));
        source[2] = new BookFile("replacement.epub");
        source.RemoveAt(0);
        source.Clear();
        source.Add(new BookFile("after-reset.epub"));

        Assert.Equal(
            [NotifyCollectionChangedAction.Add, NotifyCollectionChangedAction.Replace,
                NotifyCollectionChangedAction.Remove, NotifyCollectionChangedAction.Reset,
                NotifyCollectionChangedAction.Add],
            actions);
        Assert.Equal("after-reset.epub", Assert.Single(adapter.Items).Name);
    }

    [Fact]
    public void Disposing_stops_forwarding_source_changes()
    {
        var source = CreateFiles();
        var adapter = new FileListAdapter(source);
        var snapshot = adapter.Items.ToArray();
        var updates = 0;
        adapter.Updated += (_, _) => updates++;

        adapter.Dispose();
        source.Move(0, 3);
        source.Clear();

        Assert.Equal(snapshot, adapter.Items.ToArray());
        Assert.Equal(0, updates);
    }

    private static ObservableCollection<BookFile> CreateFiles() =>
        [new("a.epub"), new("b.epub"), new("c.epub"), new("d.epub")];
}
