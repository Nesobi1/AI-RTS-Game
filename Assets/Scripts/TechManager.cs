using System.Collections.Generic;
using UnityEngine;

public static class TechManager
{
    private static readonly Dictionary<int, HashSet<string>> researched = new Dictionary<int, HashSet<string>>();
    private static readonly Dictionary<int, float> damageBonus = new Dictionary<int, float>();

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void Reset()
    {
        researched.Clear();
        damageBonus.Clear();
    }

    public static void Complete(int team, string tech, float bonus)
    {
        if (!researched.TryGetValue(team, out HashSet<string> techs))
            researched[team] = techs = new HashSet<string>();

        if (!techs.Add(tech)) return;
        damageBonus[team] = (damageBonus.TryGetValue(team, out float current) ? current : 0f) + bonus;
    }

    public static bool Has(int team, string tech)
    {
        return researched.TryGetValue(team, out HashSet<string> techs) && techs.Contains(tech);
    }

    public static IEnumerable<string> Researched(int team)
    {
        return researched.TryGetValue(team, out HashSet<string> techs) ? techs : new HashSet<string>();
    }

    public static float DamageMultiplier(int team)
    {
        return 1f + (damageBonus.TryGetValue(team, out float bonus) ? bonus : 0f);
    }
}
