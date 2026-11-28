using Fusion;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class NetworkLauncher : MonoBehaviour
{
    private const string SessionName = "RTS-Match";

    private GameManagerScript gameManager;
    private GameObject panel;
    private TMP_Text status;
    private Button[] buttons;
    private NetworkRunner runner;

    void Start()
    {
        gameManager = FindAnyObjectByType<GameManagerScript>();
        BuildUI();
    }

    private async void StartGame(GameMode mode)
    {
        SetButtons(false);
        status.text = mode == GameMode.Client ? "Joining match..." : "Starting match...";
        gameManager.SetPlayerTeam(mode == GameMode.Client ? 1 : 0);

        runner = new GameObject("Network Runner").AddComponent<NetworkRunner>();
        runner.ProvideInput = true;

        StartGameResult result = await runner.StartGame(new StartGameArgs
        {
            GameMode = mode,
            SessionName = SessionName,
            PlayerCount = 2,
            ObjectProvider = runner.gameObject.AddComponent<NetworkObjectProviderDefault>(),
            SceneManager = runner.gameObject.AddComponent<NetworkSceneManagerDefault>()
        });

        if (!result.Ok)
        {
            status.text = "Could not start: " + result.ShutdownReason;
            Destroy(runner.gameObject);
            SetButtons(true);
            return;
        }

        panel.SetActive(false);
        SystemsBootstrap.CreateSystems();

        if (runner.IsServer || runner.IsSinglePlayer)
        {
            NetworkGame prefab = Resources.Load<NetworkGame>("NetworkGame");
            int seed = FindAnyObjectByType<MapGenerator>().PickSeed();
            runner.Spawn(prefab, Vector3.zero, Quaternion.identity, null,
                (r, obj) => obj.GetComponent<NetworkGame>().Seed = seed);
        }
    }

    private void SetButtons(bool active)
    {
        foreach (Button button in buttons) button.interactable = active;
    }

    private void BuildUI()
    {
        Canvas canvas = FindAnyObjectByType<Canvas>();
        TMP_DefaultControls.Resources resources = UIFactory.DefaultResources();

        panel = UIFactory.CreatePanel(canvas.transform, "Launcher Panel");
        RectTransform rect = panel.GetComponent<RectTransform>();
        rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0.5f, 0.5f);
        rect.sizeDelta = new Vector2(380, 330);

        TMP_Text title = UIFactory.CreateText(panel.transform, "CYBER RTS", 32);
        title.fontStyle = FontStyles.Bold;
        title.alignment = TextAlignmentOptions.Center;
        UIFactory.Height(title.gameObject, 50);

        Button host = UIFactory.CreateButton(resources, panel.transform, "HOST MATCH");
        Button join = UIFactory.CreateButton(resources, panel.transform, "JOIN MATCH");
        Button single = UIFactory.CreateButton(resources, panel.transform, "SINGLE PLAYER");
        buttons = new[] { host, join, single };
        foreach (Button button in buttons) UIFactory.Height(button.gameObject, 50);

        host.onClick.AddListener(() => StartGame(GameMode.Host));
        join.onClick.AddListener(() => StartGame(GameMode.Client));
        single.onClick.AddListener(() => StartGame(GameMode.Single));

        status = UIFactory.CreateText(panel.transform, "Host plays the bottom-left base, the joining player the top-right.", 15);
        status.alignment = TextAlignmentOptions.Center;
        status.textWrappingMode = TextWrappingModes.Normal;
        UIFactory.Height(status.gameObject, 60);
    }
}
