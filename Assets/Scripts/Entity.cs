using Fusion;
using UnityEngine;

public class Entity : NetworkBehaviour
{
    public int team = 0;
    [SerializeField] protected float health = 100f;
    [SerializeField] private Cost cost;
    public Cost Cost => cost;
    public bool IsAlive => health > 0;
    public float Health => health;

    [Networked] public int NetTeam { get; set; }
    [Networked] public float NetHealth { get; set; }
    [Networked] public Vector3 NetPosition { get; set; }
    [Networked] public Quaternion NetRotation { get; set; }

    private static int nextId;
    private int localId;
    public bool IsNetworked => Object != null && Object.IsValid;
    public int EntityId => IsNetworked ? (int)Object.Id.Raw : localId != 0 ? localId : (localId = ++nextId);
    public string TypeName => this is UnitScript unit ? unit.Class.ToString() : name.Replace("(Clone)", "").Replace("Node", "").Trim();

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetIds()
    {
        nextId = 0;
    }

    public override void Spawned()
    {
        if (HasStateAuthority)
        {
            NetTeam = team;
            NetHealth = health;
            NetPosition = transform.position;
            NetRotation = transform.rotation;
        }
        else
        {
            team = NetTeam;
            health = NetHealth;
            transform.SetPositionAndRotation(NetPosition, NetRotation);
        }
    }

    public override void Render()
    {
        if (!HasStateAuthority) health = NetHealth;
    }

    public virtual void TakeDamage(float damage, Entity attacker)
    {
        health -= damage;
        if (IsNetworked) NetHealth = health;
        if (health <= 0) Despawn();
    }

    protected void Despawn()
    {
        if (IsNetworked) Runner.Despawn(Object);
        else Destroy(gameObject);
    }
}
