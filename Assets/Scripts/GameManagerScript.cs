using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;

public class GameManagerScript : MonoBehaviour
{
    private Vector2 mouseFirstPos;
    private Vector2 mouseLastPos;
    [SerializeField] LayerMask groundLayer;
    [SerializeField] LayerMask unitLayer;
    [SerializeField] LayerMask buildingLayer;
    [SerializeField] private BuildingPlacer placer;

    private bool selection;
    private bool clickStartedOnUI;
    private Rect selectionBox;
    [SerializeField] private Image selectionUI;
    [SerializeField] private Canvas canvas;
    private float scaleUI;

    [SerializeField] private int playerTeam;
    [SerializeField] private float formationGap = 1f;
    private List<UnitScript> selectedUnits = new List<UnitScript>();
    private BuildingScript selectedBuilding;
    public BuildingScript SelectedBuilding => selectedBuilding;
    public int PlayerTeam => playerTeam;

    public void SetPlayerTeam(int team)
    {
        playerTeam = team;
    }

    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {
        scaleUI = canvas.scaleFactor;
    }

    // Update is called once per frame
    void Update()
    {
        if (placer.IsPlacing) return;
        if (MatchManager.Instance == null || MatchManager.Instance.IsOver) return;
        selectedUnits.RemoveAll(u => u == null);
        if (Mouse.current.leftButton.wasPressedThisFrame)
        {
            clickStartedOnUI = EventSystem.current.IsPointerOverGameObject();
            mouseFirstPos = Mouse.current.position.ReadValue();
        }
        if (!clickStartedOnUI && Mouse.current.leftButton.isPressed && Mathf.Abs((mouseFirstPos - Mouse.current.position.ReadValue()).magnitude) > 20f)
        {
            //Debug.Log("Selection started");
            mouseLastPos = Mouse.current.position.ReadValue();
            selection = true;
            float x = Mathf.Min(mouseFirstPos.x, mouseLastPos.x);
            float y = Mathf.Min(mouseFirstPos.y, mouseLastPos.y);
            float width = Mathf.Abs(mouseLastPos.x - mouseFirstPos.x);
            float height = Mathf.Abs(mouseLastPos.y - mouseFirstPos.y);
            selectionBox = new Rect(x, y, width, height);

            selectionUI.rectTransform.anchoredPosition = new Vector2(selectionBox.xMin, selectionBox.yMin) / scaleUI;
            selectionUI.rectTransform.sizeDelta = new Vector2(selectionBox.width, selectionBox.height) / scaleUI;
            selectionUI.gameObject.SetActive(true);

        }
        else if(Mouse.current.leftButton.wasReleasedThisFrame)
        {
            if (clickStartedOnUI)
            {
                clickStartedOnUI = false;
                return;
            }
            selectionUI.gameObject.SetActive(false);
            //Debug.Log("Selection finished");
            deselectUnits();
            selectedBuilding = null;

            if (selection)
            {
                float x = Mathf.Min(mouseFirstPos.x, mouseLastPos.x);
                float y = Mathf.Min(mouseFirstPos.y, mouseLastPos.y);
                float width = Mathf.Abs(mouseLastPos.x - mouseFirstPos.x);
                float height = Mathf.Abs(mouseLastPos.y - mouseFirstPos.y);
                selectionBox = new Rect(x, y, width, height);
                selectUnits();
            }
            else
            {
                Ray ray = Camera.main.ScreenPointToRay(Mouse.current.position.ReadValue());
                if (Physics.Raycast(ray, out RaycastHit hit, 10000f, unitLayer | buildingLayer))
                {
                    BuildingScript building = hit.collider.GetComponentInParent<BuildingScript>();
                    UnitScript unit = hit.collider.GetComponentInParent<UnitScript>();

                    if (building != null && building.team == playerTeam)
                        selectedBuilding = building;
                    else if (unit != null && unit.team == playerTeam)
                    {
                        selectedUnits.Add(unit);
                        unit.SetSelected(true);
                    }
                }
            }
                

            //Debug.Log("Selected Unit Count: " + selectedUnits.Count);

            selection = false;
        }

        if (Mouse.current.rightButton.wasReleasedThisFrame)
        {
            //Debug.Log("Move Command Issued");
            //Debug.Log("Count: " + selectedUnits.Count);
            Ray ray = Camera.main.ScreenPointToRay(Mouse.current.position.ReadValue());

            if (Physics.Raycast(ray, out RaycastHit hit, 10000f, groundLayer | unitLayer | buildingLayer))
            {
                Entity target = hit.collider.GetComponentInParent<Entity>();
                Debug.Log($"Hit: {hit.collider.name}, target: {(target != null ? target.name + " team " + target.team : "none")}");

                ResourceNode node = hit.collider.GetComponentInParent<ResourceNode>();

                if (node != null && target != null && target.team == playerTeam)
                    CommandService.Gather(playerTeam, selectedUnits, node);
                else if (target != null && target.team != playerTeam)
                    CommandService.Attack(playerTeam, selectedUnits, target);
                else if (target == null)
                    CommandService.Move(playerTeam, selectedUnits, hit.point, formationGap);
            }
        }
    }

    void selectUnits()
    {
        foreach (UnitScript unit in UnitScript.all)
        {
            Vector3 screenPos = Camera.main.WorldToScreenPoint(unit.transform.position);

            if (screenPos.z > 0 && selectionBox.Contains(screenPos) && unit.team == playerTeam)
            {
                selectedUnits.Add(unit);
                unit.SetSelected(true);
            }
        }
    }

    void deselectUnits()
    {
        foreach(UnitScript unit in selectedUnits)
        {
            unit.SetSelected(false);
        }
        selectedUnits.Clear();
    }
}
