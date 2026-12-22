using UnityEngine;

// Day 27 : a second camera that looks straight down and follows the player
public class MinimapCamera : MonoBehaviour
{
    public float height = 120f;

    void LateUpdate()
    {
        Vector3 p = PlayerController.instance.transform.position;
        transform.SetPositionAndRotation(new Vector3(p.x, height, p.z), Quaternion.Euler(90f, 0f, 0f));
    }
}
