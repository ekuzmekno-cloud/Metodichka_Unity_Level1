using UnityEngine;
using UnityEngine.Rendering;

// Динамическая сортировка по Y: чем ниже объект на экране, тем он «ближе»
// к нам и тем выше рисуется. Вешается на Player и на деревья.
public class YSort : MonoBehaviour
{
    public int precision = 100;   // Order in Layer — целое, поэтому Y умножаем на 100
    public float offsetY = 0f;    // сдвиг точки сортировки (если нужно)

    private SpriteRenderer sr;
    private SortingGroup group;

    private void Awake()
    {
        sr = GetComponent<SpriteRenderer>();
        group = GetComponent<SortingGroup>();
    }

    private void LateUpdate()
    {
        // минус: меньше Y (ниже) → больше порядок (рисуется сверху)
        int order = -Mathf.RoundToInt((transform.position.y + offsetY) * precision);
        if (group != null) group.sortingOrder = order;
        else if (sr != null) sr.sortingOrder = order;
    }
}
