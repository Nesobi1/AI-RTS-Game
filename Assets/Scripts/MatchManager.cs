using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class MatchManager : MonoBehaviour
{
    public static MatchManager Instance { get; private set; }

    public bool IsOver { get; private set; }
    public int Winner { get; private set; } = -1;

    void Awake()
    {
        Instance = this;
    }

    IEnumerator Start()
    {
        while (FindObjectsByType<DropOff>().Length < 2)
            yield return new WaitForSeconds(0.5f);

        while (!IsOver)
        {
            bool[] alive = new bool[2];
            foreach (DropOff dropOff in FindObjectsByType<DropOff>())
            {
                BuildingScript building = dropOff.GetComponent<BuildingScript>();
                if (building != null && building.team >= 0 && building.team < alive.Length)
                    alive[building.team] = true;
            }

            if (!alive[0] || !alive[1])
                End(alive[0] ? 0 : alive[1] ? 1 : -1);

            yield return new WaitForSeconds(0.5f);
        }
    }

    private void End(int winner)
    {
        IsOver = true;
        Winner = winner;

        int playerTeam = FindAnyObjectByType<GameManagerScript>().PlayerTeam;
        ShowResult(winner == playerTeam ? "VICTORY" : "DEFEAT");
    }

    private void ShowResult(string message)
    {
        Canvas canvas = FindAnyObjectByType<Canvas>();

        GameObject panel = new GameObject("Match Result", typeof(RectTransform), typeof(Image));
        panel.transform.SetParent(canvas.transform, false);
        RectTransform rect = panel.GetComponent<RectTransform>();
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = Vector2.zero;
        rect.offsetMax = Vector2.zero;
        panel.GetComponent<Image>().color = new Color(0f, 0f, 0f, 0.7f);

        GameObject textObject = new GameObject("Text", typeof(RectTransform), typeof(TextMeshProUGUI));
        textObject.transform.SetParent(panel.transform, false);
        RectTransform textRect = textObject.GetComponent<RectTransform>();
        textRect.anchorMin = Vector2.zero;
        textRect.anchorMax = Vector2.one;
        textRect.offsetMin = Vector2.zero;
        textRect.offsetMax = Vector2.zero;

        TextMeshProUGUI text = textObject.GetComponent<TextMeshProUGUI>();
        text.text = message;
        text.fontSize = 96;
        text.alignment = TextAlignmentOptions.Center;
        text.color = new Color32(0xE8, 0xE6, 0xE1, 0xFF);
    }
}
