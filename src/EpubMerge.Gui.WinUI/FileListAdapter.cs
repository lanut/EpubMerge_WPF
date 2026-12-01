using System.Collections.ObjectModel;
using System.Collections.Specialized;

namespace EpubMerge.Gui.WinUI;

internal sealed class FileListAdapter : IDisposable
{
    private readonly ObservableCollection<BookFile> _source;
    private readonly ObservableCollection<BookFile> _items;

    public ReadOnlyObservableCollection<BookFile> Items { get; }
    public bool IsUpdating { get; private set; }
    public event EventHandler? Updated;

    public FileListAdapter(ObservableCollection<BookFile> source)
    {
        _source = source;
        _items = new ObservableCollection<BookFile>(source);
        Items = new ReadOnlyObservableCollection<BookFile>(_items);
        _source.CollectionChanged += Source_CollectionChanged;
    }

    private void Source_CollectionChanged(object? sender, NotifyCollectionChangedEventArgs args)
    {
        IsUpdating = true;
        try
        {
            switch (args.Action)
            {
                case NotifyCollectionChangedAction.Add:
                    _items.Insert(args.NewStartingIndex, _source[args.NewStartingIndex]);
                    break;
                case NotifyCollectionChangedAction.Remove:
                    _items.RemoveAt(args.OldStartingIndex);
                    break;
                case NotifyCollectionChangedAction.Replace:
                    _items[args.NewStartingIndex] = _source[args.NewStartingIndex];
                    break;
                case NotifyCollectionChangedAction.Move:
                    if (args.OldStartingIndex == args.NewStartingIndex) break;
                    // Avoid a full-list reset when WinUI adapts a Move notification.
                    var file = _items[args.OldStartingIndex];
                    _items.RemoveAt(args.OldStartingIndex);
                    _items.Insert(args.NewStartingIndex, file);
                    break;
                case NotifyCollectionChangedAction.Reset:
                    _items.Clear();
                    foreach (var item in _source) _items.Add(item);
                    break;
                default:
                    throw new ArgumentOutOfRangeException(nameof(args), args.Action, "Unsupported collection change.");
            }
        }
        finally
        {
            IsUpdating = false;
        }
        Updated?.Invoke(this, EventArgs.Empty);
    }

    public void Dispose() => _source.CollectionChanged -= Source_CollectionChanged;
}
