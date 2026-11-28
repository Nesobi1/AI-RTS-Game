using System.Collections;
using System.Collections.Generic;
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
    public bool IsIdle => currentOrder == null;
    public bool CanAttack => damage > 0;

    private UnitScript currentTarget;
    private Coroutine currentOrder;


    void Awake()
    {
        agent = GetComponent<NavMeshAgent>();
        bodyRenderer = GetComponent<MeshRenderer>();
        originalColor = bodyRenderer.material.color;
    }

    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {

    }

    // Update is called once per frame
    void Update()
    {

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

                tracer.SetPosition(0, transform.position);
                tracer.SetPosition(1, target.transform.position);
                tracer.enabled = true;


                target.TakeDamage(damage * Counters.Multiplier(unitClass, target) * TechManager.DamageMultiplier(team), this);

                yield return new WaitForSeconds(0.05f);
                tracer.enabled = false;
                yield return new WaitForSeconds(fireRate - 0.05f);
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
        if (flashRoutine != null) StopCoroutine(flashRoutine);
        flashRoutine = StartCoroutine(Flash());

        base.TakeDamage(damage, attacker);
        if (!IsAlive) return;

        if (currentOrder == null && attacker != null)
            Attack(attacker);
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
