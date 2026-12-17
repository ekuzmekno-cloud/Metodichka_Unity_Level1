using UnityEngine;

// Камера плавно следует за целью (игроком).
// Вешается на Main Camera.
public class CameraFollow : MonoBehaviour
{
    public Transform target;      // за кем следить (перетащить Player)
    public float smooth = 5f;     // плавность: чем больше, тем быстрее догоняет
    public bool followY = true;   // следить ли по вертикали

    public bool useLimits = false;// ограничивать ли камеру по X (для вида сбоку)
    public float minX = -100f;    // левая граница центра камеры
    public float maxX = 100f;     // правая граница центра камеры

    private void LateUpdate()
    {
        if (target == null) return;              // цель не назначена — ничего не делаем

        Vector3 pos = transform.position;        // Z камеры не трогаем (-10)
        pos.x = Mathf.Lerp(pos.x, target.position.x, smooth * Time.deltaTime);
        if (followY)
            pos.y = Mathf.Lerp(pos.y, target.position.y, smooth * Time.deltaTime);
        if (useLimits)
            pos.x = Mathf.Clamp(pos.x, minX, maxX);
        transform.position = pos;
    }
}
