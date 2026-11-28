using System.Collections;
using UnityEngine;
using UnityEngine.AI;

public class Gatherer : MonoBehaviour
{
    [SerializeField] private int carryCapacity = 10;
    [SerializeField] private float gatherTime = 3f;
    [SerializeField] private float reach = 1.5f;

    private UnitScript unit;
    private NavMeshAgent agent;
    private int carried;
    private ResourceType carriedType;

    void Awake()
    {
        unit = GetComponent<UnitScript>();
        agent = unit.Agent;
    }

    public void Gather(ResourceNode node)
    {
        unit.StartOrder(GatherRoutine(node));
    }

    private IEnumerator GatherRoutine(ResourceNode node)
    {
        if (carried > 0 && carriedType != node.Type) carried = 0;

        while (node != null)
        {
            if (carried < carryCapacity)
            {
                Collider nodeCollider = node.GetComponentInChildren<Collider>();
                yield return WalkTo(nodeCollider);
                if (node == null) break;

                yield return new WaitForSeconds(gatherTime);
                if (node == null) break;

                carriedType = node.Type;
                carried = carryCapacity;
            }

            Collider dropOff = FindDropOff();
            if (dropOff == null) break;

            yield return WalkTo(dropOff);
            if (dropOff == null) continue;

            ResourceManager.Instance.Add(unit.team, carriedType, carried);
            carried = 0;
        }
    }

    private IEnumerator WalkTo(Collider target)
    {
        agent.SetDestination(target.ClosestPoint(transform.position));
        yield return null;

        while (target != null)
        {
            float distance = Vector3.Distance(transform.position, target.ClosestPoint(transform.position));
            bool arrived = !agent.pathPending && agent.remainingDistance <= agent.stoppingDistance;
            if (distance <= unit.Radius + reach || arrived) break;
            yield return null;
        }

        agent.ResetPath();
    }

    private Collider FindDropOff()
    {
        foreach (DropOff dropOff in FindObjectsByType<DropOff>(FindObjectsSortMode.None))
        {
            BuildingScript building = dropOff.GetComponent<BuildingScript>();
            if (building != null && building.team == unit.team)
                return dropOff.GetComponentInChildren<Collider>();
        }
        return null;
    }
}
