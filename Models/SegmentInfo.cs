namespace HotelDusk.Op3dEditor.Models;

public sealed record SegmentInfo(
    int Index,
    int SourceStart,
    int SourceEnd,
    int Width,
    int DestinationX,
    int DestinationY,
    int Height)
{
    public string Label => $"Segment {Index + 1}";
    public string SourceLabel => $"src {SourceStart}..{SourceEnd}  ({Width}px)";
    public string DestinationLabel =>
        $"dst ({DestinationX}, {DestinationY})  {Width}×{Height}";
}
