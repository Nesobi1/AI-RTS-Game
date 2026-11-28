using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class BuildMenu : MonoBehaviour
{
    [SerializeField] private GameObject buildPanel;
    [SerializeField] private Button buttonTemplate;
    [SerializeField] private BuildingPlacer placer;
    [SerializeField] private List<BuildingScript> buildings;
    [SerializeField] private Transform content;
    public IReadOnlyList<BuildingScript> Buildings => buildings;

    void Start()
    {
        foreach (BuildingScript building in buildings)
        {
            Button button = Instantiate(buttonTemplate, content);
            button.GetComponentInChildren<TMP_Text>().text = building.name;
            button.onClick.AddListener(() => placer.StartPlacing(building));
        }
    }

    public void TogglePanel()
    {
        buildPanel.SetActive(!buildPanel.activeSelf);
    }
}
