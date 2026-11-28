using NUnit.Framework;
using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;

public class UnitTrainer : MonoBehaviour
{

    [SerializeField] private List<UnitScript> trainableUnits;
    public List<UnitScript> TrainableUnits => trainableUnits;
    [SerializeField] Transform spawnPoint;

    private Queue<UnitScript> queue = new Queue<UnitScript>();
    private Coroutine trainingRoutine;
    private BuildingScript building;

    private void Awake()
    {
        building = GetComponent<BuildingScript>();
    }


    public void Train(UnitScript prefab)
    {
        if (!ResourceManager.Instance.TrySpend(building.team, prefab.Cost)) return;
        queue.Enqueue(prefab);
        if (trainingRoutine == null)
            trainingRoutine = StartCoroutine(TrainRoutine());
    }

    private IEnumerator TrainRoutine()
    {
        while (queue.Count > 0)
        {
            UnitScript prefab = queue.Peek();
            yield return new WaitForSeconds(prefab.TrainTime);
            queue.Dequeue();

            UnitScript unit = Instantiate(prefab, spawnPoint.position, Quaternion.identity);
            unit.team = building.team;
        }
        trainingRoutine = null;
    }
}
