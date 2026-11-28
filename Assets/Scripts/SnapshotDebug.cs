using UnityEngine;
using UnityEngine.InputSystem;

public class SnapshotDebug : MonoBehaviour
{
    void Update()
    {
        if (Keyboard.current == null || !Keyboard.current.f9Key.wasPressedThisFrame) return;

        int team = FindAnyObjectByType<GameManagerScript>().PlayerTeam;
        Debug.Log(SnapshotBuilder.ToJson(team, true));
    }
}
