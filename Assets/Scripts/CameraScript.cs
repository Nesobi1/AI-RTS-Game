using UnityEngine;
using UnityEngine.InputSystem;

// Put this on the CameraRig (the empty parent object), not on the camera itself.
public class CameraScript : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private Transform cam;          // the Main Camera, child of this rig

    [Header("Movement")]
    [SerializeField] private float speed = 20f;

    [Header("Rotation")]
    [SerializeField] private float rotateSpeed = 100f;

    [Header("Zoom")]
    [SerializeField] private float zoomStep = 3f;
    [SerializeField] private float minZoom = 10f;
    [SerializeField] private float maxZoom = 40f;
    [SerializeField] private float zoomSmoothness = 10f;

    [Header("MapBounds")]
    [SerializeField] private Vector2 mapMin;
    [SerializeField] private Vector2 mapMax;

    private InputAction moveAction;
    private InputAction rotateAction;

    private float currentZoom;
    private float targetZoom;

    void Awake()
    {
        moveAction = InputSystem.actions.FindAction("Move");
        rotateAction = InputSystem.actions.FindAction("Pan");   // your Q/E action

        // Start from wherever the camera was placed in the editor.
        currentZoom = cam.localPosition.magnitude;
        targetZoom = currentZoom;
    }

    void Update()
    {
        if (AICommander.IsTyping) return;
        HandleMovement();
        HandleRotation();
        HandleZoom();
    }

    void HandleMovement()
    {
        Vector2 input = moveAction.ReadValue<Vector2>();
        Vector3 direction = transform.forward * input.y + transform.right * input.x;
        transform.position += direction * speed * Time.deltaTime;
        Vector3 tempPos = transform.position;
        tempPos.x = Mathf.Clamp(tempPos.x, mapMin.x, mapMax.x);
        tempPos.z = Mathf.Clamp(tempPos.z, mapMin.y, mapMax.y);
        transform.position = tempPos;
    }

    void HandleRotation()
    {
        float rotateInput = rotateAction.ReadValue<float>();
        transform.Rotate(0f, rotateInput * rotateSpeed * Time.deltaTime, 0f, Space.World);
    }

    void HandleZoom()
    {
        float scroll = Mouse.current.scroll.ReadValue().y;

        // Only react when the wheel actually moved (Mathf.Sign(0) would return 1).
        if (scroll != 0f)
        {
            targetZoom -= Mathf.Sign(scroll) * zoomStep;   // scroll up = closer
            targetZoom = Mathf.Clamp(targetZoom, minZoom, maxZoom);
        }

        // Glide toward the target instead of jumping.
        currentZoom = Mathf.Lerp(currentZoom, targetZoom, zoomSmoothness * Time.deltaTime);

        // Sit currentZoom units behind the rig, along the camera's own viewing direction.
        cam.localPosition = cam.localRotation * Vector3.back * currentZoom;
    }
}
