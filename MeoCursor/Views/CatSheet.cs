namespace MeoCursor;

// Shared by the offline renderer and the overlay. One column per viewing angle.
internal static class CatSheet
{
    public const int Cell = 96;
    public const int Directions = 24;
    public const int Run = 16;
    public const int Play = 10;
    public const int Lie = 12;
    public const int Transition = 4;
    public const int Rows = Run + Play + Lie + Transition;
}
