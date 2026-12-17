using UnityEngine;

// Упражнение 2, вариант 5B. Вид сбоку: ходьба влево-вправо без прыжка,
// поворот (Flip) и анимации Idle_Side / Walk_Side.
// Устроен как TopDownController, но двигаемся только по X, а по Y работает гравитация.
public class SideViewController : MonoBehaviour
{
    public float speed = 3f;          // скорость ходьбы

    private float moveInput;          // -1 влево, 0 стоим, 1 вправо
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
        // A/D или стрелки влево-вправо
        moveInput = Input.GetAxisRaw("Horizontal");

        // Поворот в сторону движения
        if (moveInput > 0 && facingRight == false) Flip();
        else if (moveInput < 0 && facingRight == true) Flip();

        // В Animator передаём: идём или стоим
        if (moveInput == 0)
            anim.SetBool("isWalking", false);
        else
            anim.SetBool("isWalking", true);
    }

    private void FixedUpdate()
    {
        // Меняем только X. Y оставляем гравитации, чтобы игрок стоял на земле
        rb.linearVelocity = new Vector2(moveInput * speed, rb.linearVelocity.y);
    }

    void Flip()
    {
        facingRight = !facingRight;
        Vector3 Scaler = transform.localScale;
        Scaler.x *= -1;
        transform.localScale = Scaler;
    }
}
