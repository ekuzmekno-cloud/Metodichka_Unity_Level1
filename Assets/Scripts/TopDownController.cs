using UnityEngine;

// Упражнение 2, вариант 5A. Вид сверху: движение по 8 направлениям
// и передача направления в Animator (Blend Tree).
public class TopDownController : MonoBehaviour
{
    public float speed = 4f;                    // скорость ходьбы

    private Vector2 moveInput;                  // направление от клавиш
    private Vector2 lastDirection = Vector2.down; // куда смотрели в последний раз
    private bool facingRight = true;
    private Rigidbody2D rb;
    private Animator anim;

    private void Start()
    {
        rb = GetComponent<Rigidbody2D>();
        anim = GetComponent<Animator>();
    }

    private void Update()
    {
        // Читаем обе оси: WASD или стрелки
        moveInput.x = Input.GetAxisRaw("Horizontal");
        moveInput.y = Input.GetAxisRaw("Vertical");
        // Нормализация: по диагонали длина вектора 1,41 — делаем 1,
        // иначе по диагонали персонаж ходит быстрее
        moveInput = moveInput.normalized;

        if (moveInput != Vector2.zero)
        {
            lastDirection = moveInput;          // запоминаем, куда идём
            if (moveInput.x > 0 && facingRight == false) Flip();
            else if (moveInput.x < 0 && facingRight == true) Flip();
        }

        // В Animator: X по модулю (влево = вправо с отражением), Y как есть
        anim.SetFloat("MoveX", Mathf.Abs(lastDirection.x));
        anim.SetFloat("MoveY", lastDirection.y);
        anim.SetFloat("Speed", moveInput.sqrMagnitude); // 0 — стоим, 1 — идём
    }

    private void FixedUpdate()
    {
        rb.linearVelocity = moveInput * speed;  // гравитации нет, двигаем сразу по X и Y
    }

    void Flip()
    {
        facingRight = !facingRight;
        Vector3 Scaler = transform.localScale;
        Scaler.x *= -1;
        transform.localScale = Scaler;
    }
}
