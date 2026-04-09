/// <summary>
/// True while the in-game pause overlay is open (ESC). Used to freeze player input and beat-driven systems.
/// </summary>
public static class GamePauseState
{
    public static bool IsPaused { get; private set; }

    internal static void SetPaused(bool paused) => IsPaused = paused;
}
