using UnityEngine;

public class Entity : MonoBehaviour
{
    public int team = 0;
    [SerializeField] protected float health = 100f;
    [SerializeField] private Cost cost;
    public Cost Cost => cost;
    public bool IsAlive => health > 0;
    public float Health => health;

    private static int nextId;
    private int id;
    public int Id => id != 0 ? id : (id = ++nextId);
    public string TypeName => this is UnitScript unit ? unit.Class.ToString() : name.Replace("(Clone)", "").Replace("Node", "").Trim();

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetIds()
    {
        nextId = 0;
    }

    public virtual void TakeDamage(float damage, Entity attacker)
    {
        health -= damage;
        if (health <= 0)
            Destroy(gameObject);
    }
}
