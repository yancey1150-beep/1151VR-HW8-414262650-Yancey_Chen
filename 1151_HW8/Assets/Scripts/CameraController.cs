using UnityEngine;

public class CameraController : MonoBehaviour
{
    [SerializeField] private Transform player;
    [SerializeField] private float minY = 0f;

    private void Start()
    {
        if (player == null)
        {
            GameObject cat = GameObject.Find("cat");
            if (cat != null)
            {
                player = cat.transform;
            }
        }
    }

    private void LateUpdate()
    {
        if (player == null) return;

        float targetY = Mathf.Max(minY, player.position.y);
        transform.position = new Vector3(transform.position.x, targetY, transform.position.z);
    }
}
