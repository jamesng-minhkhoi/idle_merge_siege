namespace IMS.View
{
    /// <summary>
    /// Single global switch between the painted 2D miniature battle view (default)
    /// and the original 3D models/ground look.
    /// </summary>
    public static class PaintedLook
    {
        public static bool Enabled { get; set; } = true;
    }
}
