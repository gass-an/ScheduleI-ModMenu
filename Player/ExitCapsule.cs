namespace ScheduleI.ModMenu.Player;

// Décalages des centres des deux sphères par rapport au centre du contrôleur.
internal readonly record struct ExitCapsule(float Radius, float Bottom, float Top)
{
    public static ExitCapsule Create(float radius, float height, float skinWidth, float x, float y, float z)
    {
        float widthScale = Math.Max(Math.Abs(x), Math.Abs(z));
        float worldRadius = radius * widthScale;
        float extent = Math.Max(0f, height * Math.Abs(y) / 2 - worldRadius);
        // Tolérer le contact au sol sans amincir la capsule contre les murs.
        float margin = Math.Min(extent, skinWidth * widthScale);
        return new ExitCapsule(worldRadius, -extent + margin, extent);
    }
}
