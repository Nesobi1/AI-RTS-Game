using TMPro;
using UnityEngine;

public class ResourceBar : MonoBehaviour
{
    [SerializeField] private TMP_Text cryptoText;
    [SerializeField] private TMP_Text nanofiberText;
    [SerializeField] private TMP_Text sustenanceText;
    [SerializeField] private GameManagerScript gameManager;

    void Update()
    {
        if (gameManager == null) gameManager = FindAnyObjectByType<GameManagerScript>();
        TeamResources r = ResourceManager.Instance.Get(gameManager.PlayerTeam);
        cryptoText.text = "Crypto: " + r.crypto;
        nanofiberText.text = "Nanofiber: " + r.nanofiber;
        sustenanceText.text = "Sustenance: " + r.sustenance;
    }
}