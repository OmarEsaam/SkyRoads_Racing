namespace SkyRoadsRacing.Core
{
    /// <summary>
    /// Identifies local split-screen players.
    /// </summary>
    public enum PlayerSlot
    {
        Player1 = 0,
        Player2 = 1
    }

    /// <summary>
    /// Special surface behaviors inspired by SkyRoads tiles.
    /// </summary>
    public enum TrackSurfaceType
    {
        Normal,
        SpeedBoost,
        SlowTrap,
        Slippery,
        Hazard,
        Recharge
    }

    /// <summary>
    /// Active or stored in-race power-up types.
    /// </summary>
    public enum PowerUpType
    {
        None,
        NitroBoost,
        Shield,
        SlowOpponent
    }

    /// <summary>
    /// High-level lifecycle state of a race scene.
    /// </summary>
    public enum RaceState
    {
        Countdown,
        Racing,
        Paused,
        Finished
    }
}
