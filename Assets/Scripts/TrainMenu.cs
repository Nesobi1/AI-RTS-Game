using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class TrainMenu : MonoBehaviour
{
    [SerializeField] private GameObject trainPanel;
    [SerializeField] private Button buttonTemplate;
    [SerializeField] private GameManagerScript gameManager;
    [SerializeField] private Transform content;

    private BuildingScript shownBuilding;

    void Update()
    {
        BuildingScript selected = gameManager.SelectedBuilding;
        if (selected == shownBuilding) return;

        shownBuilding = selected;
        Rebuild();
    }

    private void Rebuild()
    {
        foreach (Transform child in content)
            Destroy(child.gameObject);

        UnitTrainer trainer = shownBuilding != null ? shownBuilding.GetComponent<UnitTrainer>() : null;
        TechResearch research = shownBuilding != null ? shownBuilding.GetComponent<TechResearch>() : null;
        if (trainer == null && research == null)
        {
            trainPanel.SetActive(false);
            return;
        }

        trainPanel.SetActive(true);
        BuildingScript building = shownBuilding;
        if (trainer != null)
        {
            foreach (UnitScript unit in trainer.TrainableUnits)
            {
                Button button = Instantiate(buttonTemplate, content);
                button.GetComponentInChildren<TMP_Text>().text = unit.name;
                button.onClick.AddListener(() => CommandService.Train(building.team, building, unit));
            }
        }

        if (research != null && research.CanResearch)
        {
            Button button = Instantiate(buttonTemplate, content);
            button.GetComponentInChildren<TMP_Text>().text = "Research " + research.TechName;
            button.onClick.AddListener(() =>
            {
                CommandService.Research(building.team, building);
                Rebuild();
            });
        }
    }
}