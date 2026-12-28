namespace AdventurersGuild.Core;

/// <summary>Margins, in viewport units, to keep UI clear of notches and system bars.</summary>
public readonly record struct SafeAreaInsets(float Left, float Top, float Right, float Bottom)
{
    public static readonly SafeAreaInsets None = new(0, 0, 0, 0);

    /// <summary>
    /// Converts an OS safe-area rectangle (screen pixels) into insets in viewport units.
    /// The viewport is the stretched UI canvas; it covers the whole screen, so the scale is
    /// viewport size / screen size per axis. Degenerate input gives <see cref="None"/>.
    /// </summary>
    public static SafeAreaInsets Compute(
        int screenW, int screenH,
        int safeX, int safeY, int safeW, int safeH,
        float viewportW, float viewportH)
    {
        if (screenW <= 0 || screenH <= 0 || safeW <= 0 || safeH <= 0 || viewportW <= 0 || viewportH <= 0)
            return None;

        float sx = viewportW / screenW;
        float sy = viewportH / screenH;
        float left = Math.Max(0, safeX) * sx;
        float top = Math.Max(0, safeY) * sy;
        float right = Math.Max(0, screenW - (safeX + safeW)) * sx;
        float bottom = Math.Max(0, screenH - (safeY + safeH)) * sy;
        return new SafeAreaInsets(left, top, right, bottom);
    }
}
