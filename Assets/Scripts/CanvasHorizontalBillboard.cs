using UnityEngine;

/// <summary>Orienta la cara del Canvas hacia la cámara, girando solo en Y.</summary>
[DisallowMultipleComponent]
[RequireComponent(typeof(Canvas))]
public sealed class CanvasHorizontalBillboard : MonoBehaviour
{
    [Tooltip("Arrastra aquí la Main Camera que está dentro del XR Origin / XR Rig.")]
    [SerializeField] private Transform xrCamera;

    [Tooltip("Corrección adicional si el Canvas tiene su cara orientada al revés.")]
    [SerializeField] private float yawOffset;

    private void Start()
    {
        if (xrCamera == null && Camera.main != null)
            xrCamera = Camera.main.transform;

        if (xrCamera == null)
            Debug.LogWarning("Asigna la cámara del XR rig a CanvasHorizontalBillboard.", this);
    }

    private void LateUpdate()
    {
        if (xrCamera == null)
            return;

        Vector3 direction = xrCamera.position - transform.position;
        direction.y = 0f;

        // Si la cámara está justo encima o debajo, conserva la orientación.
        if (direction.sqrMagnitude < 0.000001f)
            return;

        // La cara visible de un Canvas estándar apunta hacia su eje local -Z.
        float yaw = Mathf.Atan2(-direction.x, -direction.z) * Mathf.Rad2Deg;
        transform.rotation = Quaternion.Euler(0f, yaw + yawOffset, 0f);
    }
}
