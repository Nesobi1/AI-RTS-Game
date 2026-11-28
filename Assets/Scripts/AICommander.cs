using System;
using System.Collections;
using System.IO;
using System.Text;
using TMPro;
using UnityEngine;
using UnityEngine.Networking;
using UnityEngine.UI;

public class AICommander : MonoBehaviour
{
    private const string Url = "http://127.0.0.1:8765/plan";
    private const string Token = "local-dev-token";

    private static readonly Color32 PanelColor = new Color32(0x2B, 0x2B, 0x2B, 0xFF);
    private static readonly Color32 FieldColor = new Color32(0x1E, 0x1E, 0x1E, 0xFF);
    private static readonly Color32 ButtonColor = new Color32(0x46, 0x55, 0x66, 0xFF);
    private static readonly Color32 TextColor = new Color32(0xE8, 0xE6, 0xE1, 0xFF);

    private static AICommander instance;
    public static bool IsTyping => instance != null && instance.input != null && instance.input.isFocused;

    private int team;
    private GameObject panel;
    private TMP_InputField input;
    private TMP_Text output;
    private Button askButton;
    private Button approveButton;
    private Button rejectButton;
    private PlanResponse pending;

    void Awake()
    {
        instance = this;
    }

    void Start()
    {
        team = FindAnyObjectByType<GameManagerScript>().PlayerTeam;
        BuildUI();
    }

    private void Ask()
    {
        string question = input.text.Trim();
        if (question.Length == 0 || !askButton.interactable) return;
        StartCoroutine(Request(question));
    }

    private IEnumerator Request(string question)
    {
        pending = null;
        SetPlanButtons(false);
        askButton.interactable = false;
        output.text = "Thinking... (a local model can take 20-40 seconds)";

        string body = JsonUtility.ToJson(new PlanRequest { question = question, snapshot = SnapshotBuilder.ToJson(team) });
        using (UnityWebRequest request = new UnityWebRequest(Url, "POST"))
        {
            request.uploadHandler = new UploadHandlerRaw(Encoding.UTF8.GetBytes(body));
            request.downloadHandler = new DownloadHandlerBuffer();
            request.SetRequestHeader("Content-Type", "application/json");
            request.SetRequestHeader("X-Auth-Token", Token);
            request.timeout = 180;

            yield return request.SendWebRequest();
            askButton.interactable = true;

            if (request.result != UnityWebRequest.Result.Success)
            {
                output.text = "Commander is offline. Start it with: python gateway.py\n<size=13>" + request.error + "</size>";
                yield break;
            }

            PlanResponse response = JsonUtility.FromJson<PlanResponse>(request.downloadHandler.text);
            if (!response.ok || response.plan == null || response.plan.actions == null)
            {
                output.text = "The commander could not make a valid plan.\n<size=13>" + response.error + "</size>";
                yield break;
            }

            pending = response;
            output.text = DescribePlan(response);
            SetPlanButtons(ValidCount(response) > 0);
        }
    }

    private string DescribePlan(PlanResponse response)
    {
        StringBuilder text = new StringBuilder();
        text.AppendLine("<b>" + response.plan.summary + "</b>");
        text.AppendLine();

        for (int i = 0; i < response.plan.actions.Length; i++)
        {
            PlanAction action = response.plan.actions[i];
            bool valid = IsValid(response, i);
            text.Append(valid ? "<color=#6BFF8E>[OK]</color> " : "<color=#FF6B6B>[X]</color> ");
            text.Append(AIActionExecutor.Describe(action));
            if (!valid) text.Append(" <size=13>(" + response.validation[i].problem + ")</size>");
            text.AppendLine();
            text.AppendLine("<size=13><color=#A0A0A0>" + action.reason + "</color></size>");
        }

        if (response.plan.actions.Length == 0) text.AppendLine("No actions needed.");
        int tools = response.tool_calls != null ? response.tool_calls.Length : 0;
        text.Append($"<size=12><color=#808080>{tools} tool calls, {response.latency_ms / 1000f:0.0}s, {response.model}</color></size>");
        return text.ToString();
    }

    private void Approve()
    {
        if (pending == null) return;

        string[] results = new string[pending.plan.actions.Length];
        StringBuilder text = new StringBuilder("<b>Executed:</b>\n");
        for (int i = 0; i < pending.plan.actions.Length; i++)
        {
            PlanAction action = pending.plan.actions[i];
            results[i] = IsValid(pending, i) ? AIActionExecutor.Execute(team, action) : "skipped (invalid)";
            text.AppendLine(AIActionExecutor.Describe(action) + ": " + results[i]);
        }

        output.text = text.ToString();
        LogDecision("approved", results);
        Clear();
    }

    private void Reject()
    {
        if (pending == null) return;
        output.text = "Plan rejected.";
        LogDecision("rejected", new string[0]);
        Clear();
    }

    private void Clear()
    {
        pending = null;
        SetPlanButtons(false);
    }

    private bool IsValid(PlanResponse response, int index)
    {
        return response.validation != null && index < response.validation.Length && response.validation[index].valid;
    }

    private int ValidCount(PlanResponse response)
    {
        int count = 0;
        for (int i = 0; i < response.plan.actions.Length; i++)
            if (IsValid(response, i)) count++;
        return count;
    }

    private void SetPlanButtons(bool active)
    {
        approveButton.interactable = active;
        rejectButton.interactable = active;
    }

    private void LogDecision(string decision, string[] results)
    {
        try
        {
            string folder = Path.Combine(Application.dataPath, "..", "ai", "logs");
            Directory.CreateDirectory(folder);
            DecisionLog entry = new DecisionLog
            {
                time = DateTime.Now.ToString("s"),
                question = pending.question,
                decision = decision,
                results = results
            };
            File.AppendAllText(Path.Combine(folder, "decisions.jsonl"), JsonUtility.ToJson(entry) + "\n");
        }
        catch (Exception e)
        {
            Debug.LogWarning("Could not log AI decision: " + e.Message);
        }
    }

    private void BuildUI()
    {
        Canvas canvas = FindAnyObjectByType<Canvas>();
        ResourceBar bar = FindAnyObjectByType<ResourceBar>();
        Sprite sprite = bar != null && bar.GetComponent<Image>() != null ? bar.GetComponent<Image>().sprite : null;
        TMP_DefaultControls.Resources resources = new TMP_DefaultControls.Resources { standard = sprite, inputField = sprite, background = sprite };

        Button toggle = CreateButton(resources, canvas.transform, "COMMANDER");
        Place(toggle.GetComponent<RectTransform>(), new Vector2(-20, 20), new Vector2(180, 48));
        toggle.onClick.AddListener(() => panel.SetActive(!panel.activeSelf));

        panel = new GameObject("Commander Panel", typeof(RectTransform), typeof(Image), typeof(VerticalLayoutGroup));
        panel.transform.SetParent(canvas.transform, false);
        Place(panel.GetComponent<RectTransform>(), new Vector2(-20, 80), new Vector2(400, 480));
        Image background = panel.GetComponent<Image>();
        background.sprite = sprite;
        background.type = sprite != null ? Image.Type.Sliced : Image.Type.Simple;
        background.color = PanelColor;

        VerticalLayoutGroup layout = panel.GetComponent<VerticalLayoutGroup>();
        layout.padding = new RectOffset(14, 14, 14, 14);
        layout.spacing = 8;
        layout.childControlWidth = true;
        layout.childControlHeight = true;
        layout.childForceExpandWidth = true;
        layout.childForceExpandHeight = false;

        TMP_Text title = CreateText(panel.transform, "STRATEGIC COMMANDER", 20);
        title.fontStyle = FontStyles.Bold;
        Height(title.gameObject, 28);

        GameObject field = TMP_DefaultControls.CreateInputField(resources);
        field.transform.SetParent(panel.transform, false);
        Height(field, 44);
        field.GetComponent<Image>().color = FieldColor;
        input = field.GetComponent<TMP_InputField>();
        input.textComponent.color = TextColor;
        input.textComponent.fontSize = 16;
        TMP_Text placeholder = (TMP_Text)input.placeholder;
        placeholder.text = "Ask for advice...";
        placeholder.color = new Color32(0x80, 0x80, 0x80, 0xFF);
        placeholder.fontSize = 16;
        input.onSubmit.AddListener(_ => Ask());

        askButton = CreateButton(resources, panel.transform, "ASK");
        Height(askButton.gameObject, 40);
        askButton.onClick.AddListener(Ask);

        output = CreateText(panel.transform, "Ask a question about your situation. Plans need your approval before anything happens.", 16);
        LayoutElement outputLayout = Height(output.gameObject, 240);
        outputLayout.flexibleHeight = 1;
        output.textWrappingMode = TextWrappingModes.Normal;
        output.overflowMode = TextOverflowModes.Ellipsis;
        output.alignment = TextAlignmentOptions.TopLeft;

        GameObject row = new GameObject("Buttons", typeof(RectTransform), typeof(HorizontalLayoutGroup));
        row.transform.SetParent(panel.transform, false);
        Height(row, 40);
        HorizontalLayoutGroup rowLayout = row.GetComponent<HorizontalLayoutGroup>();
        rowLayout.spacing = 8;
        rowLayout.childControlWidth = true;
        rowLayout.childControlHeight = true;
        rowLayout.childForceExpandWidth = true;

        approveButton = CreateButton(resources, row.transform, "APPROVE");
        approveButton.onClick.AddListener(Approve);
        rejectButton = CreateButton(resources, row.transform, "REJECT");
        rejectButton.onClick.AddListener(Reject);

        SetPlanButtons(false);
        panel.SetActive(false);
    }

    private Button CreateButton(TMP_DefaultControls.Resources resources, Transform parent, string label)
    {
        GameObject go = TMP_DefaultControls.CreateButton(resources);
        go.transform.SetParent(parent, false);

        Button button = go.GetComponent<Button>();
        ColorBlock colors = button.colors;
        colors.normalColor = ButtonColor;
        colors.highlightedColor = new Color32(0x56, 0x67, 0x7A, 0xFF);
        colors.pressedColor = new Color32(0x36, 0x42, 0x4F, 0xFF);
        colors.selectedColor = ButtonColor;
        colors.disabledColor = new Color32(0x3A, 0x3A, 0x3A, 0xFF);
        button.colors = colors;
        go.GetComponent<Image>().color = Color.white;

        TMP_Text text = go.GetComponentInChildren<TMP_Text>();
        text.text = label;
        text.color = TextColor;
        text.fontSize = 18;
        return button;
    }

    private TMP_Text CreateText(Transform parent, string content, float size)
    {
        GameObject go = new GameObject("Text", typeof(RectTransform), typeof(TextMeshProUGUI));
        go.transform.SetParent(parent, false);
        TextMeshProUGUI text = go.GetComponent<TextMeshProUGUI>();
        text.text = content;
        text.fontSize = size;
        text.color = TextColor;
        return text;
    }

    private static LayoutElement Height(GameObject go, float height)
    {
        LayoutElement element = go.AddComponent<LayoutElement>();
        element.preferredHeight = height;
        element.minHeight = height;
        return element;
    }

    private static void Place(RectTransform rect, Vector2 position, Vector2 size)
    {
        rect.anchorMin = new Vector2(1, 0);
        rect.anchorMax = new Vector2(1, 0);
        rect.pivot = new Vector2(1, 0);
        rect.anchoredPosition = position;
        rect.sizeDelta = size;
    }
}
