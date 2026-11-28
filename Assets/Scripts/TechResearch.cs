using System.Collections;
using UnityEngine;

public class TechResearch : MonoBehaviour
{
    [SerializeField] private string techName = "Smart Ammo";
    [SerializeField] private Cost cost = new Cost { crypto = 100, nanofiber = 100 };
    [SerializeField] private float researchTime = 20f;
    [SerializeField] private float damageBonus = 0.25f;

    private BuildingScript building;
    private bool inProgress;

    public string TechName => techName;
    public bool InProgress => inProgress;
    public bool CanResearch => !inProgress && !TechManager.Has(building.team, techName);

    void Awake()
    {
        building = GetComponent<BuildingScript>();
    }

    public void Research()
    {
        if (!CanResearch) return;
        if (!ResourceManager.Instance.TrySpend(building.team, cost)) return;
        StartCoroutine(ResearchRoutine());
    }

    private IEnumerator ResearchRoutine()
    {
        inProgress = true;
        yield return new WaitForSeconds(researchTime);
        NetworkGame.CompleteTech(building.team, techName, damageBonus);
        inProgress = false;
    }
}
