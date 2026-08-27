using CommunityToolkit.Mvvm.ComponentModel;
using System.Collections.ObjectModel;

namespace HotelDusk.Op3dEditor.Models;

public sealed class Op3dAnimEntry : ObservableObject
{
    private uint _runtimeAddress;
    private int _fileOffset;
    private short _textureIndex;
    private short _x;
    private short _y;
    private short _height;
    private short _segmentCount;
    private short _framesPerSegment;
    private short _startDelay;
    private uint _namePointer;
    private string _textureName = string.Empty;
    private string? _texturePath;

    public uint RuntimeAddress
    {
        get => _runtimeAddress;
        set => SetProperty(ref _runtimeAddress, value);
    }

    public int FileOffset
    {
        get => _fileOffset;
        set => SetProperty(ref _fileOffset, value);
    }

    public short TextureIndex
    {
        get => _textureIndex;
        set => SetProperty(ref _textureIndex, value);
    }

    public short X
    {
        get => _x;
        set => SetProperty(ref _x, value);
    }

    public short Y
    {
        get => _y;
        set => SetProperty(ref _y, value);
    }

    public short Height
    {
        get => _height;
        set => SetProperty(ref _height, value);
    }

    public short SegmentCount
    {
        get => _segmentCount;
        set
        {
            var clamped = (short)Math.Clamp((int)value, 1, 16);
            if (SetProperty(ref _segmentCount, clamped))
            {
                RaiseTimingProperties();
                OnPropertyChanged(nameof(IsExtendedCutMode));
                OnPropertyChanged(nameof(CutStorageMode));
            }
        }
    }

    public short FramesPerSegment
    {
        get => _framesPerSegment;
        set
        {
            var normalized = (short)Math.Clamp((int)value, 1, 255);
            if (SetProperty(ref _framesPerSegment, normalized))
            {
                RaiseTimingProperties();
            }
        }
    }

    public uint NamePointer
    {
        get => _namePointer;
        set => SetProperty(ref _namePointer, value);
    }

    public string TextureName
    {
        get => _textureName;
        set => SetProperty(ref _textureName, value);
    }

    public string? TexturePath
    {
        get => _texturePath;
        set => SetProperty(ref _texturePath, value);
    }

    public ObservableCollection<CutPoint> Cuts { get; } =
        Enumerable.Range(0, 16)
            .Select(i => new CutPoint(i))
            .ToObservableCollection();

    public short StartDelay
    {
        get => _startDelay;
        set
        {
            var normalized = (short)Math.Clamp((int)value, 0, 255);
            if (SetProperty(ref _startDelay, normalized))
            {
                RaiseTimingProperties();
            }
        }
    }

    public int RevealDurationFrames =>
        SegmentCount * FramesPerSegment;

    public int EstimatedDurationFrames =>
        StartDelay + RevealDurationFrames;

    // With the original reveal math, the first segment appears when the
    // local animation clock reaches one RevealInterval.
    public int FirstRevealFrame =>
        StartDelay + FramesPerSegment;

    public string FirstRevealLabel =>
        $"First reveal: frame {FirstRevealFrame}";

    public string CompleteRevealLabel =>
        $"Complete reveal: ~frame {EstimatedDurationFrames}";

    public string StartDelayLabel =>
        $"Start delay: {StartDelay} frames";

    public bool IsExtendedCutMode => SegmentCount > 8;

    public string CutStorageMode =>
        IsExtendedCutMode
            ? "Extended mode: 16 x u8 cuts (+10..+1F)"
            : "Original mode: 8 x s16 cuts (+10..+1F)";

    public string DurationLabel =>
        $"Timeline end: ~frame {EstimatedDurationFrames} " +
        $"(delay {StartDelay} + reveal {RevealDurationFrames})";

    private void RaiseTimingProperties()
    {
        OnPropertyChanged(nameof(RevealDurationFrames));
        OnPropertyChanged(nameof(EstimatedDurationFrames));
        OnPropertyChanged(nameof(DurationLabel));
        OnPropertyChanged(nameof(FirstRevealFrame));
        OnPropertyChanged(nameof(FirstRevealLabel));
        OnPropertyChanged(nameof(CompleteRevealLabel));
        OnPropertyChanged(nameof(StartDelayLabel));
    }

    public string AddressLabel =>
        $"0x{RuntimeAddress:X8} / file +0x{FileOffset:X}";

    public int GetCut(int index) => Cuts[index].Value;

    public void SetCut(int index, int value)
    {
        if ((uint)index >= 16)
            throw new ArgumentOutOfRangeException(nameof(index));

        Cuts[index].Value = (short)Math.Clamp(value, 0, short.MaxValue);
    }

    public void RaiseDerivedProperties()
    {
        RaiseTimingProperties();
        OnPropertyChanged(nameof(IsExtendedCutMode));
        OnPropertyChanged(nameof(CutStorageMode));
        OnPropertyChanged(nameof(AddressLabel));
    }
}

public sealed class CutPoint : ObservableObject
{
    private short _value;

    public CutPoint(int index)
    {
        Index = index;
    }

    public int Index { get; }

    public string Label => $"Cut {Index + 1}";

    public short Value
    {
        get => _value;
        set => SetProperty(ref _value, value);
    }
}

internal static class EnumerableExtensions
{
    public static ObservableCollection<T> ToObservableCollection<T>(
        this IEnumerable<T> source) => new(source);
}
