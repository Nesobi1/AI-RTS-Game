using System.Collections;
using UnityEngine;

public class ResourceProducer : MonoBehaviour
{
    [SerializeField] private ResourceType type = ResourceType.Sustenance;
    [SerializeField] private int amount = 5;
    [SerializeField] private float interval = 4f;

    private BuildingScript building;

    void Awake()
    {
        building = GetComponent<BuildingScript>();
    }

    IEnumerator Start()
    {
        while (true)
        {
            yield return new WaitForSeconds(interval);
            if (NetworkGame.IsAuthority) ResourceManager.Instance.Add(building.team, type, amount);
        }
    }
}