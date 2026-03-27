using UnityEngine;

public class CameraFollow : MonoBehaviour
{
    [Header("Target to Follow")]
    public Transform target;

    [Header("Camera Settings")]
    // This pushes the camera slightly to the right and up, so you can see what's coming
    public Vector3 offset = new Vector3(5f, 2f, -10f); 
    public float smoothSpeed = 5f;

    void LateUpdate()
    {
        if (target != null)
        {
            // Figure out where the camera SHOULD be
            Vector3 desiredPosition = target.position + offset;
            
            // Smoothly glide the camera from its current position to the desired position
            transform.position = Vector3.Lerp(transform.position, desiredPosition, smoothSpeed * Time.deltaTime);
        }
    }
}