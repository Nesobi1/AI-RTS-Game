using UnityEngine;

public class ResourceNode : MonoBehaviour
{
    [SerializeField] private ResourceType type;
    public ResourceType Type => type;
}