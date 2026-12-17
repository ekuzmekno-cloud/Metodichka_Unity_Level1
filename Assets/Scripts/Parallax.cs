using UnityEngine;

// Эффект глубины (параллакс) для вида сбоку: дальние слои едут вслед за камерой
// и поэтому кажутся медленными, передний план едет навстречу — кажется быстрым.
// Вешается на каждый слой фона.
public class Parallax : MonoBehaviour
{
    public Transform cam;            // камера (если пусто — Main Camera)
    [Range(-1f, 1f)]
    public float factor = 0.5f;      // 1 — слой приклеен к камере (небо),
                                     // 0 — стоит на месте (земля),
                                     // меньше 0 — передний план

    private float startX;            // где слой стоял в начале
    private float camStartX;         // где стояла камера в начале

    private void Start()
    {
        if (cam == null) cam = Camera.main.transform;
        startX = transform.position.x;
        camStartX = cam.position.x;
    }

    private void LateUpdate()
    {
        float delta = cam.position.x - camStartX;      // насколько уехала камера
        Vector3 pos = transform.position;
        pos.x = startX + delta * factor;               // слой сдвигается на долю этого пути
        transform.position = pos;
    }
}
