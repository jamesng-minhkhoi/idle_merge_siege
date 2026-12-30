namespace IMS.View
{
    /// <summary>
    /// Switches between the painted 2D miniature battle view (Enabled = true),
    /// the 3D world with the painted/3D HUD (World3D = true, Enabled = false),
    /// and the original grey/table look (both false).
    /// </summary>
    public static class PaintedLook
    {
        public static bool Enabled { get; set; } = true;
        public static bool World3D { get; set; } = false;
        public static bool PaintedInterface { get { return Enabled || World3D; } }

        public static void Use3D(bool on)
        {
            Enabled = !on;
            World3D = on;
        }
    }
}
