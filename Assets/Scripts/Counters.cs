public enum UnitClass { Worker, Soldier, Netrunner, Heavy }

public static class Counters
{
    public static float Multiplier(UnitClass attacker, Entity target)
    {
        if (target is not UnitScript unit) return 1f;

        return (attacker, unit.Class) switch
        {
            (UnitClass.Heavy, UnitClass.Soldier) => 1.5f,
            (UnitClass.Netrunner, UnitClass.Heavy) => 2f,
            (UnitClass.Soldier, UnitClass.Netrunner) => 1.5f,
            _ => 1f
        };
    }
}
