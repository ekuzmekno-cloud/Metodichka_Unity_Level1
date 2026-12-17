using UnityEngine;

// Упражнение 1. «Точный платформер»: бег, поворот, прыжок с переменной высотой,
// coyote time, буфер прыжка и ускоренное падение.
// Вешается на корневой объект Player (рядом с Rigidbody2D и Animator).
public class PlayerController : MonoBehaviour
{
    public float speed = 6f;                  // скорость бега, юнитов в секунду
    public float jumpForce = 13f;             // начальная скорость прыжка вверх
    public Transform feetPos;                 // точка у ног (дочерний объект FeetPos)
    public float checkRadius = 0.2f;          // радиус круга проверки земли
    public LayerMask whatIsGround;            // какой слой считается землёй (Ground)
    public float coyoteTime = 0.12f;          // сколько секунд можно прыгнуть после схода с края
    public float jumpBufferTime = 0.1f;       // сколько секунд «помним» нажатие пробела до приземления
    public float jumpCutMultiplier = 0.5f;    // во сколько раз гасим скорость, если пробел отпустили рано
    public float fallGravityMultiplier = 1.5f;// во сколько раз гравитация сильнее при падении

    private float moveInput;                  // -1 влево, 0 стоим, 1 вправо
    private bool facingRight = true;          // куда смотрит персонаж
    private Rigidbody2D rb;
    private Animator anim;
    private bool isGrounded;                  // стоим ли на земле
    private float coyoteCounter;              // таймер coyote time
    private float jumpBufferCounter;          // таймер буфера прыжка
    private float baseGravity;                // исходная гравитация из Rigidbody2D

    private void Start()
    {
        rb = GetComponent<Rigidbody2D>();
        anim = GetComponent<Animator>();
        baseGravity = rb.gravityScale;
    }

    private void Update()
    {
        // 1. Ввод: GetAxisRaw даёт сразу -1, 0 или 1 (без разгона)
        moveInput = Input.GetAxisRaw("Horizontal");

        // 2. Проверка земли: есть ли под ногами коллайдер слоя Ground
        isGrounded = Physics2D.OverlapCircle(feetPos.position, checkRadius, whatIsGround);

        // 3. Coyote time: пока на земле — таймер полный, в воздухе — убывает
        if (isGrounded && rb.linearVelocity.y <= 0.1f)
            coyoteCounter = coyoteTime;
        else
            coyoteCounter -= Time.deltaTime;

        // 4. Буфер прыжка: запоминаем нажатие пробела на короткое время
        if (Input.GetKeyDown(KeyCode.Space))
            jumpBufferCounter = jumpBufferTime;
        else
            jumpBufferCounter -= Time.deltaTime;

        // 5. Прыжок: было нажатие (буфер) и можно прыгать (coyote)
        if (jumpBufferCounter > 0f && coyoteCounter > 0f)
        {
            rb.linearVelocity = new Vector2(rb.linearVelocity.x, jumpForce);
            jumpBufferCounter = 0f;
            coyoteCounter = 0f;
            anim.SetTrigger("takeoff");
        }

        // 6. Переменная высота: отпустили пробел на взлёте — гасим скорость
        if (Input.GetKeyUp(KeyCode.Space) && rb.linearVelocity.y > 0f)
            rb.linearVelocity = new Vector2(rb.linearVelocity.x, rb.linearVelocity.y * jumpCutMultiplier);

        // 7. Падаем быстрее, чем взлетаем
        if (rb.linearVelocity.y < 0f)
            rb.gravityScale = baseGravity * fallGravityMultiplier;
        else
            rb.gravityScale = baseGravity;

        // 8. Поворот персонажа в сторону движения
        if (facingRight == false && moveInput > 0)
            Flip();
        else if (facingRight == true && moveInput < 0)
            Flip();

        // 9. Параметры для Animator
        if (moveInput == 0)
            anim.SetBool("isRunning", false);
        else
            anim.SetBool("isRunning", true);

        if (isGrounded == true)
            anim.SetBool("isJumping", false);
        else
            anim.SetBool("isJumping", true);
    }

    private void FixedUpdate()
    {
        // Физику двигаем в FixedUpdate: меняем только X, Y оставляем гравитации
        rb.linearVelocity = new Vector2(moveInput * speed, rb.linearVelocity.y);
    }

    void Flip()
    {
        // Отражаем весь персонаж по X: Scale.x = 1 → -1 и обратно
        facingRight = !facingRight;
        Vector3 Scaler = transform.localScale;
        Scaler.x *= -1;
        transform.localScale = Scaler;
    }
}
