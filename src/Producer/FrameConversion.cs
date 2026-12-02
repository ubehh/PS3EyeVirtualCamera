namespace PS3EyeVirtualCamera;

internal static class FrameConversion
{
    public static void CopyRgb32ToBgra32(
        ReadOnlySpan<byte> source,
        Span<byte> destination,
        int width,
        int signedHeight)
    {
        if (width <= 0 || signedHeight == 0)
            throw new ArgumentOutOfRangeException(nameof(width));

        var height = Math.Abs(signedHeight);
        var rowLength = checked(width * 4);
        var frameLength = checked(rowLength * height);
        if (source.Length < frameLength)
            throw new ArgumentException("The DirectShow frame is shorter than its advertised format.", nameof(source));
        if (destination.Length < frameLength)
            throw new ArgumentException("The virtual camera frame buffer is too small.", nameof(destination));

        for (var y = 0; y < height; y++)
        {
            var sourceY = signedHeight > 0 ? height - 1 - y : y;
            var sourceRow = source.Slice(sourceY * rowLength, rowLength);
            var destinationRow = destination.Slice(y * rowLength, rowLength);

            for (var x = 0; x < rowLength; x += 4)
            {
                destinationRow[x] = sourceRow[x];
                destinationRow[x + 1] = sourceRow[x + 1];
                destinationRow[x + 2] = sourceRow[x + 2];
                destinationRow[x + 3] = byte.MaxValue;
            }
        }
    }

    public static void RunSelfTest()
    {
        byte[] source =
        [
            1, 2, 3, 0, 4, 5, 6, 0,
            7, 8, 9, 0, 10, 11, 12, 0
        ];
        byte[] destination = new byte[source.Length];

        CopyRgb32ToBgra32(source, destination, 2, 2);

        byte[] expected =
        [
            7, 8, 9, 255, 10, 11, 12, 255,
            1, 2, 3, 255, 4, 5, 6, 255
        ];
        if (!destination.AsSpan().SequenceEqual(expected))
            throw new InvalidOperationException("The frame conversion self-test failed.");
    }
}
