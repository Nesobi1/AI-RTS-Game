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
        if (trainer == null)
        {
            trainPanel.SetActive(false);
            return;
        }

        trainPanel.SetActive(true);
        foreach (UnitScript unit in trainer.TrainableUnits)
        {
            Button button = Instantiate(buttonTemplate, content);
            button.GetComponentInChildren<TMP_Text>().text = unit.name;
            button.onClick.AddListener(() => trainer.Train(unit));
        }
    }
}