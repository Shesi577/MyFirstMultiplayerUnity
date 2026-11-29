
using UnityEngine;

public class LookAtCamera : MonoBehaviour
{
    [SerializeField] private bool invert;

    private Camera mainCamera;

    private void Start()
    {
        mainCamera = Camera.main;
    }

    private void LateUpdate()
    {
        if (mainCamera == null)
        {
            mainCamera = Camera.main;
            if (mainCamera == null) return;
        }

        Vector3 direction = transform.position - mainCamera.transform.position;

        if (invert)
        {
            direction = -direction;
        }

        transform.rotation = Quaternion.LookRotation(direction, Vector3.up);
    }
}
