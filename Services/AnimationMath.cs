using HotelDusk.Op3dEditor.Models;

namespace HotelDusk.Op3dEditor.Services;

public static class AnimationMath
{
    public static IReadOnlyList<SegmentInfo> BuildSegments(
        Op3dAnimEntry entry)
    {
        var list = new List<SegmentInfo>();

        int count = Math.Clamp(entry.SegmentCount, (short)1, (short)16);
        int previous = 0;

        for (int i = 0; i < count; i++)
        {
            int end = Math.Max(previous, entry.Cuts[i].Value);
            int width = end - previous;

            list.Add(new SegmentInfo(
                i,
                previous,
                end,
                width,
                entry.X + previous,
                entry.Y,
                entry.Height));

            previous = end;
        }

        return list;
    }

    public static int GetVisibleSegmentCount(
        Op3dAnimEntry entry,
        int frame)
    {
        if (entry.FramesPerSegment <= 0)
            return 0;

        int localFrame = frame - entry.StartDelay;

        if (localFrame <= 0)
            return 0;

        return Math.Clamp(
            localFrame / entry.FramesPerSegment,
            0,
            entry.SegmentCount);
    }

    public static int SuggestFramesPerSegment(
        int segmentCount,
        int targetDuration = 180)
    {
        if (segmentCount <= 0)
            return targetDuration;

        return Math.Max(1,
            (int)Math.Round(
                targetDuration / (double)segmentCount,
                MidpointRounding.AwayFromZero));
    }
}
