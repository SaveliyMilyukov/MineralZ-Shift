using UnityEngine;

public class CameraFollow : MonoBehaviour
{
    [Header("Target")]
    [SerializeField] private Transform target;

    [Header("Follow")]
    [SerializeField] private float followSmooth = 6f;

    [Header("Cursor Offset")]
    [SerializeField] private float cursorInfluence = 0.25f;
    [SerializeField] private float maxCursorOffset = 2.5f;

    [Header("Zoom")]
    [SerializeField] private float zoomSpeed = 2f;
    [SerializeField] private float minZoom = 3f;
    [SerializeField] private float maxZoom = 12f;
    [SerializeField] private float zoomSmooth = 10f;

    private Camera _camera;
    private float _targetZoom;

    void Awake()
    {
        _camera = GetComponent<Camera>();
        if (_camera != null) _targetZoom = _camera.orthographicSize;
    }

    void Start()
    {
        if (target == null)
        {
            PlayerCharacter p = FindFirstObjectByType<PlayerCharacter>();
            if (p != null) target = p.transform;
        }

        // Мгновенный центринг при старте
        if (target != null)
        {
            Vector3 startPos = target.position;
            startPos.z = transform.position.z;
            transform.position = startPos;
        }
    }

    void LateUpdate()
    {
        if (target == null || _camera == null) return;

        float scroll = Input.mouseScrollDelta.y;
        if (Mathf.Abs(scroll) > 0.01f)
        {
            _targetZoom -= scroll * zoomSpeed;
            _targetZoom = Mathf.Clamp(_targetZoom, minZoom, maxZoom);
        }

        _camera.orthographicSize = Mathf.Lerp(_camera.orthographicSize, _targetZoom, zoomSmooth * Time.deltaTime);

        Vector3 cursorWorld = _camera.ScreenToWorldPoint(Input.mousePosition);
        cursorWorld.z = 0f;

        Vector2 dir = cursorWorld - target.position;
        float dist = dir.magnitude;
        if (dist > 0.01f) dir /= dist;
        else dir = Vector2.zero;

        float offsetDist = Mathf.Min(dist * cursorInfluence, maxCursorOffset);
        Vector3 offset = (Vector3)(dir * offsetDist);

        Vector3 desiredPos = target.position + offset;
        desiredPos.z = transform.position.z;

        transform.position = Vector3.Lerp(transform.position, desiredPos, followSmooth * Time.deltaTime);
    }
}