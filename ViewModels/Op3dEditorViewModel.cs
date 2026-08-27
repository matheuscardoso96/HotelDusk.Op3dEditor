using CommunityToolkit.Mvvm.ComponentModel;
using HotelDusk.Op3dEditor.Models;
using HotelDusk.Op3dEditor.Services;
using System.Collections.ObjectModel;
using System.ComponentModel;

namespace HotelDusk.Op3dEditor.ViewModels;

public sealed class Op3dEditorViewModel : ObservableObject
{
    private readonly Op3dAnimationRepository _repository = new();
    private readonly Op3dExtendedRevealPatch _extendedPatch = new();

    private string? _arm9Path;
    private string? _texturesFolder;
    private uint _arm9Base = DefaultProfile.Arm9Base;
    private Arm9Image? _arm9;
    private Op3dAnimationTable? _selectedTable;
    private Op3dAnimEntry? _selectedEntry;
    private bool _isDirty;
    private string _status = "Open a decompressed ARM9 and the extracted OP3D texture folder.";
    private string _patchStatus = "Patch: ARM9 not loaded";

    public Op3dEditorViewModel()
    {
        foreach (var table in DefaultProfile.CreateTables())
            Tables.Add(table);
    }

    public ObservableCollection<Op3dAnimationTable> Tables { get; } = [];
    public ObservableCollection<Op3dAnimEntry> Entries { get; } = [];
    public ObservableCollection<SegmentInfo> Segments { get; } = [];
    public ObservableCollection<AnimationBasketItem> BasketItems { get; } = [];

    public string? Arm9Path
    {
        get => _arm9Path;
        private set => SetProperty(ref _arm9Path, value);
    }

    public string? TexturesFolder
    {
        get => _texturesFolder;
        private set => SetProperty(ref _texturesFolder, value);
    }

    public uint Arm9Base
    {
        get => _arm9Base;
        set => SetProperty(ref _arm9Base, value);
    }

    public string Arm9BaseHex
    {
        get => $"0x{Arm9Base:X8}";
        set
        {
            if (TryParseHex(value, out uint parsed))
            {
                Arm9Base = parsed;
                OnPropertyChanged();
            }
        }
    }

    public Op3dAnimationTable? SelectedTable
    {
        get => _selectedTable;
        set => SetProperty(ref _selectedTable, value);
    }

    public Op3dAnimEntry? SelectedEntry
    {
        get => _selectedEntry;
        set
        {
            if (_selectedEntry != null)
                _selectedEntry.PropertyChanged -= SelectedEntry_PropertyChanged;

            if (SetProperty(ref _selectedEntry, value))
            {
                if (_selectedEntry != null)
                    _selectedEntry.PropertyChanged += SelectedEntry_PropertyChanged;

                RebuildSegments();
            }
        }
    }

    public bool IsDirty
    {
        get => _isDirty;
        private set => SetProperty(ref _isDirty, value);
    }

    public string PatchStatus
    {
        get => _patchStatus;
        private set => SetProperty(ref _patchStatus, value);
    }

    public string Status
    {
        get => _status;
        set => SetProperty(ref _status, value);
    }

    public bool HasArm9 => _arm9 is not null;

    public void OpenArm9(string path)
    {
        FlushCurrentTable();

        _arm9 = Arm9Image.Load(path, Arm9Base);
        Arm9Path = path;
        Entries.Clear();
        Segments.Clear();
        BasketItems.Clear();
        SelectedEntry = null;
        IsDirty = false;

        OnPropertyChanged(nameof(HasArm9));
        Status = $"ARM9 loaded: {Path.GetFileName(path)} ({_arm9.Bytes.Length:N0} bytes)";
        RefreshPatchStatus();
    }

    public void SetTexturesFolder(string folder)
    {
        TexturesFolder = folder;

        foreach (var entry in Entries)
        {
            entry.TexturePath =
                TextureResolver.Resolve(folder, entry.TextureName);
        }

        Status = $"Texture folder: {folder}";
    }

    public void LoadTable(Op3dAnimationTable table)
    {
        if (_arm9 is null)
            throw new InvalidOperationException("Open the ARM9 first.");

        FlushCurrentTable();

        SelectedTable = table;
        Entries.Clear();

        foreach (var entry in
                 _repository.ReadTable(_arm9, table, TexturesFolder))
        {
            HookCuts(entry);
            Entries.Add(entry);
        }

        SelectedEntry = Entries.FirstOrDefault();

        Status =
            $"Loaded {Entries.Count} entries from {table.Name} at 0x{table.RuntimeAddress:X8}.";
    }

    public void SaveAs(string path)
    {
        if (_arm9 is null)
            throw new InvalidOperationException("No ARM9 is loaded.");

        FlushCurrentTable();

        // The patch is backward-compatible with original <=8-cut entries.
        // Install it on saved output so any entry may use 9..16 reveals.
        _extendedPatch.EnsureInstalled(_arm9);
        RefreshPatchStatus();

        _arm9.SaveAs(path);
        IsDirty = false;
        Status = $"Patched ARM9 saved as: {path}";
    }

    private static BasketScreenSide InferBasketSide(
        Op3dAnimationTable table)
    {
        if (table.Name.Contains(
                "Right",
                StringComparison.OrdinalIgnoreCase))
        {
            return BasketScreenSide.Right;
        }

        return BasketScreenSide.Left;
    }

    public bool AddSelectedToBasket()
    {
        if (SelectedEntry is null || SelectedTable is null)
            return false;

        if (BasketItems.Any(x =>
                x.RuntimeAddress == SelectedEntry.RuntimeAddress))
        {
            return false;
        }

        BasketItems.Add(new AnimationBasketItem
        {
            RuntimeAddress = SelectedEntry.RuntimeAddress,
            TextureName = SelectedEntry.TextureName,
            TableName = SelectedTable.Name,
            ScreenSide = InferBasketSide(SelectedTable)
        });

        return true;
    }

    public int AddCurrentTableToBasket()
    {
        if (SelectedTable is null)
            return 0;

        int added = 0;

        foreach (var entry in Entries)
        {
            if (BasketItems.Any(x =>
                    x.RuntimeAddress == entry.RuntimeAddress))
            {
                continue;
            }

            BasketItems.Add(new AnimationBasketItem
            {
                RuntimeAddress = entry.RuntimeAddress,
                TextureName = entry.TextureName,
                TableName = SelectedTable.Name,
                ScreenSide = InferBasketSide(SelectedTable)
            });

            added++;
        }

        return added;
    }

    public void SetBasketItemSide(
        AnimationBasketItem? item,
        BasketScreenSide side)
    {
        if (item is not null)
            item.ScreenSide = side;
    }

    public void RemoveFromBasket(AnimationBasketItem? item)
    {
        if (item is not null)
            BasketItems.Remove(item);
    }

    public void ClearBasket() =>
        BasketItems.Clear();

    public IReadOnlyList<Op3dAnimEntry> ResolveBasketEntries()
    {
        if (_arm9 is null)
            return [];

        var result = new List<Op3dAnimEntry>(BasketItems.Count);

        foreach (var item in BasketItems)
        {
            // Prefer the live object from the currently open table so basket
            // preview immediately reflects unsaved edits.
            var live = Entries.FirstOrDefault(
                e => e.RuntimeAddress == item.RuntimeAddress);

            if (live is not null)
            {
                result.Add(live);
                continue;
            }

            result.Add(
                _repository.ReadEntry(
                    _arm9,
                    item.RuntimeAddress,
                    TexturesFolder));
        }

        return result;
    }

    public void RebuildSegments()
    {
        Segments.Clear();

        if (SelectedEntry is null)
            return;

        foreach (var segment in
                 AnimationMath.BuildSegments(SelectedEntry))
        {
            Segments.Add(segment);
        }
    }

    public void SetCut(int index, int value)
    {
        if (SelectedEntry is null)
            return;

        SelectedEntry.SetCut(index, value);
        RebuildSegments();
        IsDirty = true;
    }

    public void AdjustSelectedStartDelay(int deltaFrames)
    {
        if (SelectedEntry is null)
            return;

        int value = Math.Clamp(
            SelectedEntry.StartDelay + deltaFrames,
            0,
            255);

        SelectedEntry.StartDelay = (short)value;
        IsDirty = true;
    }

    public void SuggestTiming(int targetFrames = 180)
    {
        if (SelectedEntry is null)
            return;

        int availableFrames =
            Math.Max(1, targetFrames - SelectedEntry.StartDelay);

        SelectedEntry.FramesPerSegment =
            (short)AnimationMath.SuggestFramesPerSegment(
                SelectedEntry.SegmentCount,
                availableFrames);

        IsDirty = true;
    }

    private void FlushCurrentTable()
    {
        if (_arm9 is null)
            return;

        foreach (var entry in Entries)
            _repository.WriteEntry(_arm9, entry);
    }

    private void HookCuts(Op3dAnimEntry entry)
    {
        foreach (var cut in entry.Cuts)
        {
            cut.PropertyChanged += (_, __) =>
            {
                IsDirty = true;
                if (ReferenceEquals(entry, SelectedEntry))
                    RebuildSegments();
            };
        }
    }

    private void SelectedEntry_PropertyChanged(
        object? sender,
        PropertyChangedEventArgs e)
    {
        if (e.PropertyName is nameof(Op3dAnimEntry.RuntimeAddress) or
            nameof(Op3dAnimEntry.FileOffset) or
            nameof(Op3dAnimEntry.NamePointer) or
            nameof(Op3dAnimEntry.TextureName) or
            nameof(Op3dAnimEntry.TexturePath))
        {
            return;
        }

        IsDirty = true;
        RebuildSegments();
    }

    private void RefreshPatchStatus()
    {
        if (_arm9 is null)
        {
            PatchStatus = "Patch: ARM9 not loaded";
            return;
        }

        PatchStatus = _extendedPatch.GetState(_arm9) switch
        {
            PatchState.Installed => "OP3D patch (16 reveals + StartDelay): installed",
            PatchState.NotInstalled => "OP3D patch (16 reveals + StartDelay): will be installed on Save",
            _ => "OP3D patch: conflicting/unsupported ARM9"
        };
    }

    private static bool TryParseHex(string text, out uint value)
    {
        text = text.Trim();

        if (text.StartsWith("0x", StringComparison.OrdinalIgnoreCase))
            text = text[2..];

        return uint.TryParse(
            text,
            System.Globalization.NumberStyles.HexNumber,
            System.Globalization.CultureInfo.InvariantCulture,
            out value);
    }
}
