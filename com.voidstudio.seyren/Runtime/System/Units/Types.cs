namespace Seyren.System.Units
{
    public enum ObjectStatus
    {
        None = 0,
        Hidden = 1 << 1,
        Invulnerable = 1 << 2,
        Airborne = 1 << 3,
        Displaced = 1 << 4,
        SpellImmune = 1 << 5,
    }
}