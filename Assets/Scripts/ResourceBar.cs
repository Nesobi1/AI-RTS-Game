using TMPro;
using UnityEngine;

public class ResourceBar : MonoBehaviour
{
    [SerializeField] private TMP_Text cryptoText;
    [SerializeField] private TMP_Text nanofiberText;
    [SerializeField] private TMP_Text sustenanceText;
    [SerializeField] private int playerTeam = 0;

    void Update()
    {
        TeamResources r = ResourceManager.Instance.Get(playerTeam);
        cryptoText.text = "Crypto: " + r.crypto;
        nanofiberText.text = "Nanofiber: " + r.nanofiber;
        sustenanceText.text = "Sustenance: " + r.sustenance;
    }
}