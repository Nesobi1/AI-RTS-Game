using NUnit.Framework;
using System.Collections;
using System.Collections.Generic;
using Unity.VisualScripting;
using UnityEngine;
using UnityEngine.AI;


public class UnitScript : MonoBehaviour
{
    public static List<UnitScript> all = new List<UnitScript>();
    private NavMeshAgent agent;

    [SerializeField] private GameObject selectionRing;
    public float Radius => agent.radius * transform.lossyScale.x;
    private MeshRenderer bodyRenderer;
    private Color originalColor;
    private Coroutine flashRoutine;
    [SerializeField] private LineRenderer tracer;
    [SerializeField] public int team = 0;
    [SerializeField] private float health = 100f;
    [SerializeField] private float damage = 20f;
    [SerializeField] private float fireRate = 0.5f;
    [SerializeField] private float range = 50f;
    [SerializeField] private float sightRange = 75f;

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



    public void Attack(UnitScript target)
    {
        if (currentOrder != null) StopCoroutine(currentOrder);
        currentOrder = StartCoroutine(AttackRoutine(target));
    }

    public IEnumerator AttackRoutine(UnitScript target)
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
                if (target.health <= 0) break;

                agent.ResetPath();
                agent.velocity = Vector3.zero;
                transform.LookAt(target.transform);

                tracer.SetPosition(0, transform.position);
                tracer.SetPosition(1, target.transform.position);
                tracer.enabled = true;


                target.TakeDamage(damage, this);

                yield return new WaitForSeconds(0.05f);
                tracer.enabled = false;
                yield return new WaitForSeconds(fireRate - 0.05f);
            }

        }

        UnitScript next = FindNearestEnemy(sightRange);
        if (next != null)
            Attack(next);
        else
            currentOrder = null;
    }

    private UnitScript FindNearestEnemy(float searchRange)
    {
        UnitScript nearest = null;
        float nearestDist = searchRange * searchRange;

        foreach (UnitScript unit in all)
        {
            float dist = (unit.transform.position - transform.position).sqrMagnitude;
            if (unit.team != team && unit.health > 0 && dist < nearestDist)
            {
                nearest = unit;
                nearestDist = dist;
            }
        }

        return nearest;
    }

    

    public void TakeDamage(float damage, UnitScript attacker)
    {
        Debug.Log("ENEMY OF TEAM " + team + " TOOK " + damage + " DAMAGE");
        if (flashRoutine != null) StopCoroutine(flashRoutine);
        flashRoutine = StartCoroutine(Flash());

        health -= damage;
        if (health <= 0)
        {
            Destroy(gameObject);
            return;
        }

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
