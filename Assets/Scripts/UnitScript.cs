using System.Collections;
using System.Collections.Generic;
using Fusion;
using UnityEngine;
using UnityEngine.AI;


public class UnitScript : Entity
{
    public static List<UnitScript> all = new List<UnitScript>();
    private NavMeshAgent agent;

    [SerializeField] private GameObject selectionRing;
    public float Radius => agent.radius * transform.lossyScale.x;
    private MeshRenderer bodyRenderer;
    private Color originalColor;
    private Coroutine flashRoutine;
    [SerializeField] private LineRenderer tracer;
    [SerializeField] private float damage = 20f;
    [SerializeField] private float fireRate = 0.5f;
    [SerializeField] private float range = 50f;
    [SerializeField] private float sightRange = 75f;
    [SerializeField] private float trainTime = 5f;
    [SerializeField] private UnitClass unitClass = UnitClass.Soldier;
    public UnitClass Class => unitClass;
    public float SightRange => sightRange;
    public float TrainTime => trainTime;
    public NavMeshAgent Agent => agent;
    public bool IsIdle => !IsNetworked || HasStateAuthority ? currentOrder == null : (bool)NetIdle;
    [Networked] public NetworkBool NetIdle { get; set; }
    public bool CanAttack => damage > 0;

    private UnitScript currentTarget;
    private Coroutine currentOrder;


    void Awake()
    {
        agent = GetComponent<NavMeshAgent>();
        bodyRenderer = GetComponent<MeshRenderer>();
        originalColor = bodyRenderer.material.color;
    }

    public override void Spawned()
    {
        base.Spawned();
        tracer.material.color = team == 0 ? new Color(1f, 0.25f, 0.25f) : new Color(0.3f, 0.6f, 1f);
        if (HasStateAuthority)
        {
            agent.updatePosition = false;
            agent.updateRotation = false;
            agent.Warp(transform.position);
        }
        else
        {
            agent.enabled = false;
        }
    }

    public override void FixedUpdateNetwork()
    {
        if (!HasStateAuthority) return;

        transform.position = agent.nextPosition;
        Vector3 velocity = agent.velocity;
        velocity.y = 0f;
        if (velocity.sqrMagnitude > 0.01f)
            transform.rotation = Quaternion.LookRotation(velocity);

        NetIdle = currentOrder == null;
    }


    public void MoveTo(Vector3 position)
    {

        if (currentOrder != null)
        {
            StopCoroutine(currentOrder);
            tracer.enabled = false;
        }
        currentOrder = StartCoroutine(MoveRoutine(position));
    }

    private IEnumerator MoveRoutine(Vector3 position)
    {
        agent.velocity = Vector3.zero;
        agent.SetDestination(position);
        yield return null;

        while (agent.pathPending || agent.remainingDistance > agent.stoppingDistance)
            yield return null;
        currentOrder = null;
    }



    public void Attack(Entity target)
    {
        if (!CanAttack) return;
        Debug.Log($"{name} attacking {target.name} (team {target.team})");
        if (currentOrder != null) StopCoroutine(currentOrder);
        currentOrder = StartCoroutine(AttackRoutine(target));
    }

    public IEnumerator AttackRoutine(Entity target)
    {
        yield return null;
        while (target != null)
        {
            Vector3 targetPos = target.transform.position;
            if ((targetPos - transform.position).sqrMagnitude > range * range)
            {
                agent.SetDestination(targetPos);
                yield return null;
            }
            else
            {
                if (health <= 0) yield break;
                if (!target.IsAlive) break;

                agent.ResetPath();
                agent.velocity = Vector3.zero;
                transform.LookAt(target.transform);

                RPC_Shot(transform.position, target.transform.position);


                target.TakeDamage(damage * Counters.Multiplier(unitClass, target) * TechManager.DamageMultiplier(team), this);

                yield return new WaitForSeconds(fireRate);
            }

        }

        Entity next = FindNearestEnemy(sightRange);
        if (next != null)
            Attack(next);
        else
            currentOrder = null;
    }

    public void StartOrder(IEnumerator routine)
    {
        if (currentOrder != null) StopCoroutine(currentOrder);
        tracer.enabled = false;
        currentOrder = StartCoroutine(RunOrder(routine));
    }

    private IEnumerator RunOrder(IEnumerator routine)
    {
        yield return null;
        yield return routine;
        currentOrder = null;
    }

    private Entity FindNearestEnemy(float searchRange)
    {
        Entity nearest = null;
        float nearestDist = searchRange * searchRange;

        foreach (UnitScript unit in all)
        {
            float dist = (unit.transform.position - transform.position).sqrMagnitude;
            if (unit.team != team && unit.IsAlive && dist < nearestDist)
            {
                nearest = unit;
                nearestDist = dist;
            }
        }

        return nearest;
    }



    public override void TakeDamage(float damage, Entity attacker)
    {
        RPC_Flash();
        base.TakeDamage(damage, attacker);
        if (!IsAlive) return;

        if (currentOrder == null && attacker != null)
            Attack(attacker);
    }

    [Rpc(RpcSources.StateAuthority, RpcTargets.All)]
    public void RPC_Shot(Vector3 from, Vector3 to)
    {
        StartCoroutine(ShowTracer(from, to));
    }

    private IEnumerator ShowTracer(Vector3 from, Vector3 to)
    {
        tracer.SetPosition(0, from);
        tracer.SetPosition(1, to);
        tracer.enabled = true;
        yield return new WaitForSeconds(0.05f);
        tracer.enabled = false;
    }

    [Rpc(RpcSources.StateAuthority, RpcTargets.All)]
    public void RPC_Flash()
    {
        if (flashRoutine != null) StopCoroutine(flashRoutine);
        flashRoutine = StartCoroutine(Flash());
    }

    IEnumerator Flash()
    {
        bodyRenderer.material.color = Color.red;
        yield return new WaitForSeconds(0.1f);
        bodyRenderer.material.color = originalColor;
    }

    public void SetSelected(bool selected)
    {
        selectionRing.SetActive(selected);
    }


















    private void OnEnable()
    {
        all.Add(this);
    }

    private void OnDisable()
    {
        all.Remove(this);
    }
}
