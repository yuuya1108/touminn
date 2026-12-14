using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

public class Controller : MonoBehaviour
{
    public bool player2 = false;

    //public float knockbackPower = 8f;
    //public float knockbackUp = 4f;

    public bool isGrounded = false;

    public float speed = 10f;

    // 相手プレイヤー
    public Transform enemy;

    // 相手との最低距離
    public float stopDistance = 0.8f;

    // 前ジャンプの強さ
    public float jumpForwardSpeed = 10f;

    // 近づいたときに減速を始める距離
    public float slowDistance = 3f;

    private Rigidbody2D rb;
    public Animator animator;

    private bool isKnockback = false;

    // ジャンプを始めたとき、自分が相手のどちら側にいたか
    private int jumpSide = 0;

    // ジャンプ中か
    private bool isJumping = false;

    //ジャンプ中維持する速度
    private float jumpHorizontalspeed = 0f;

    //ジャンプ中入れ替え防止
    private bool jumpBlocked = false;

    //★追加ゴール判定
    public bool isGoal = false;

    //★追加
    private bool isFallen = false;//ゴール後にたおれたかどうか

    //死亡判定
    public bool isDead = false;
    public bool isRespawning = false;

    //リスポーン
    private Transform lastAttacker;

    public ParticleSystem respawnDust;

    // スピードアップエフェクト
    public ParticleSystem speedUpEffect;

    //歩く音
    public AudioClip walksound;
    public AudioSource stepSource;
    public float stepInterval = 0.3f;   // 足音の間隔(秒)
    private float stepTimer = 0f;
    public float stepLength = 0.15f;

    //ジャンプ音
    public AudioClip jumpsound;

    //リスポーン音
    public AudioClip respawnsound;

    //死亡音
    public AudioClip deadsound;

    //サウンド
    private AudioSource audioSource;

    //攻撃
    public bat Bat;
    public bool isAttackLocked = false;

    // ノックバック後、一度地面から離れたか
    private bool hasLeftGround = false;

    // ノックバック中にダメージを与えたゾンビ
    private HashSet<int> hitZombies = new HashSet<int>();

    public float spinSpeed = 720f;
    private Coroutine rotateCoroutine;

    //アイテム
    //シールド
    public bool isItemStunned = false;
    private Coroutine itemStunCoroutine;

    //プレイヤー振り向き処理
    public SpriteRenderer spriteRenderer;
    public Transform visual;
    public GameObject batHolder;
    //スピードアップアイテム
    public bool hasSpeedUpItem = false;
    private Coroutine speedUpCoroutine;
    // スピードアップ前の速度を保存
    private float originalSpeed;
    private float originalJumpForwardSpeed;
    // スピードアップの古いコルーチンを無効にするための番号
    private int speedUpVersion = 0;

    // スピードダウンアイテム
    public bool hasSpeedDownItem = false;
    private Coroutine speedDownCoroutine;

    // スピードダウン前の速度を保存
    private float speedDownOriginalSpeed;
    private float speedDownOriginalJumpForwardSpeed;

    // 古いコルーチンを無効にする番号
    private int speedDownVersion = 0;

    // スピードダウンエフェクト
    public ParticleSystem speedDownEffect;

    private Coroutine knockbackCoroutine;

    private bool hasSeparatedFromEnemyDuringKnockback = false;//追加
    void Start()
    {
        Bat = GetComponent<bat>();

        if (animator == null)
        animator = GetComponentInChildren<Animator>();

        audioSource = GetComponent<AudioSource>();

        rb = GetComponent<Rigidbody2D>();

        // プレイヤー同士が物理的に押し合わないようにする
        if (enemy != null)
        {
            Collider2D myCollider = GetComponent<Collider2D>();
            Collider2D enemyCollider = enemy.GetComponent<Collider2D>();

            if (myCollider != null && enemyCollider != null)
            {
                Physics2D.IgnoreCollision(myCollider, enemyCollider);
            }
        }
        if (speedUpEffect != null)
        {
            speedUpEffect.Stop();
        }
        if (speedDownEffect != null)
        {
            speedDownEffect.Stop();
        }
    }

    void Update()
    {
        // =========================
        // ★追加：ゴール後の停止処理
        // =========================
        if (isGoal)
        {
            // タイトルに戻るボタンは常に有効
            if (Input.GetKeyDown(KeyCode.Joystick1Button7))
            {
                SceneManager.LoadScene("Title Scene");
            }

            // ノックバック中、または上方向に飛んでいる最中は止めない
            bool isFlying = isKnockback
                            || GetComponent<PlayerKnockback>().IsKnockbacked
                            || rb.linearVelocity.y > 0.1f;

            // 地上にいて、かつ吹っ飛び中でなければ横移動を完全に止める
            if (isGrounded && !isFlying)
            {
                rb.linearVelocity = new Vector2(0f, rb.linearVelocity.y);

                // ★追加：まだ倒れていなければ横向きに倒す
                if (!isFallen)
                {
                    isFallen = true;
                    rb.freezeRotation = true; // 物理演算で転がるのを防ぐ

                    // 1P（player2 == false）と 2P（player2 == true）で倒れる方向を分ける
                    float angle = !player2 ? 90f : -90f;
                    transform.rotation = Quaternion.Euler(0f, 0f, angle);
                }
            }

            return;
        }

        if (isItemStunned)
        {
            // 横方向だけ停止して、落下速度は維持する
            if (!GetComponent<PlayerKnockback>().IsKnockbacked
                && !isKnockback)
            {
                rb.linearVelocity = new Vector2(
                    0f,
                    rb.linearVelocity.y
                );
            }

            return;
        }
        //タイトルに戻る
        if (Input.GetKeyDown(KeyCode.Joystick1Button7))
        {
            SceneManager.LoadScene("Title Scene");
        }

        // =========================
        // 死亡判定
        // =========================
        if (isDead == false)
        {
            Dead();
        }

        // 復活アニメ中は動けない(落下だけ続ける)
        if (isRespawning)
        {
            rb.linearVelocity = new Vector2(0f, rb.linearVelocity.y);
            return;
        }

        //シールド硬直
        if (isItemStunned && !isDead && !isKnockback)
        {
            rb.linearVelocity = new Vector2(0f, rb.linearVelocity.y);
            return;
        }

        if (GetComponent<PlayerKnockback>().IsKnockbacked)
        {
            return;
        }
        // =========================
        // 通常操作
        // =========================
        if (isAttackLocked && !isDead && !isKnockback)
        {
            SetWalking(false);
            if (!isGrounded)
            {
                float moveX = jumpBlocked
                    ? 0f
                    : LimitJumpMovement(jumpHorizontalspeed);
                rb.linearVelocity = new Vector2(moveX, rb.linearVelocity.y);
            }
            else
            {
                rb.linearVelocity = new Vector2(
                    0f,
                    rb.linearVelocity.y
                    );
            }
            return;
        }
        if (!isKnockback && !isDead && !isAttackLocked)
        {
            float inputX = 0;

            // =========================
            // P1
            // =========================
            if (!player2)
            {
                inputX = Input.GetAxis("Joy1Horizontal");

                // キーボード移動
                if (Input.GetKey(KeyCode.A)) inputX = -1;
                if (Input.GetKey(KeyCode.D)) inputX = 1;

                // コントローラーまたはキーボードでジャンプ
                if ((Input.GetKeyDown(KeyCode.Joystick1Button0) ||
                     Input.GetKeyDown(KeyCode.W)) && isGrounded)
                {
                    Jump(inputX);
                }
            }

            // =========================
            // P2
            // =========================
            else
            {
                inputX = Input.GetAxis("Joy2Horizontal");

                // キーボード移動
                if (Input.GetKey(KeyCode.LeftArrow)) inputX = -1;
                if (Input.GetKey(KeyCode.RightArrow)) inputX = 1;

                // コントローラーまたはキーボードでジャンプ
                if ((Input.GetKeyDown(KeyCode.Joystick2Button0) ||
                     Input.GetKeyDown(KeyCode.UpArrow)) && isGrounded)
                {
                    Jump(inputX);
                }
            }

            // =========================
            // 横移動
            // =========================
            if (isGrounded)//地上
            {
                float moveSpeed = inputX * speed;

                // プレイヤーの振り向き
                if (!player2)
                {
                    if (inputX > 0) SetFacing(true);
                    else if (inputX < 0) SetFacing(false);
                }
                else
                {
                    if (inputX < 0) SetFacing(true);
                    else if (inputX > 0) SetFacing(false);
                }


                // 相手に近づくときだけ自然に減速
                moveSpeed = LimitMovement(moveSpeed);

                bool walking = Mathf.Abs(moveSpeed) > 0.1f;
                SetWalking(walking);
                PlayStepSound(walking);

                rb.linearVelocity = new Vector2(
               moveSpeed,
               rb.linearVelocity.y
               );
            }
            else //空中
            {
                SetWalking(false);
                PlayStepSound(false);

                if (jumpBlocked)
                {
                    rb.linearVelocity = new Vector2(
                        0f,
                        rb.linearVelocity.y
                        );
                }
                else
                {
                    rb.linearVelocity = new Vector2(
                       LimitJumpMovement(jumpHorizontalspeed),
                       rb.linearVelocity.y
                   );
                }
            }
        }
    }

    // =========================
    // 外部（bat.csなど）から呼ばれるノックバック受付口
    // 攻撃の種類ごとに硬直時間（duration）を指定できるように変更
    // =========================
    // 攻撃を受けたときに呼ばれる
    public void ReceiveKnockback(float powerX, float powerY, float duration)
    {
        //★追加
        if (isGoal) return;
        Debug.Log($"ノックバック受付 X={powerX}, Y={powerY}");

        if (knockbackCoroutine != null)
            StopCoroutine(knockbackCoroutine);

        isKnockback = true;
        hasLeftGround = !isGrounded;

        // 攻撃を受けた瞬間の重なりは無視する
        hasSeparatedFromEnemyDuringKnockback = false;

        rb.linearVelocity = new Vector2(powerX, powerY);

        knockbackCoroutine =
            StartCoroutine(KnockbackRoutine(powerX, powerY, duration));
    }

    IEnumerator KnockbackRoutine(float powerX, float powerY, float duration)
    {
        Debug.Log($"速度設定後 X={rb.linearVelocity.x}, Y={rb.linearVelocity.y}");
        // 操作をロック
        isKnockback = true;
        isJumping = false;
        jumpBlocked = false;
        animator.SetBool("isKnockback", true);

        isJumping = false;
        jumpBlocked = false;

        // 攻撃を受けた瞬間に地面にいるか確認
        hasLeftGround = !isGrounded;

        // ノックバックで吹き飛ばす
        rb.linearVelocity = Vector2.zero;
        rb.linearVelocity = new Vector2(powerX, powerY);

        // ★回転を始める(ここは「呼ぶ2行」)
        if (rotateCoroutine != null) StopCoroutine(rotateCoroutine);
        rotateCoroutine = StartCoroutine(SpinUntilLandRoutine(-Mathf.Sign(powerX)));

        // 一度地面から離れ、再び着地するまで待つ
        while (!hasLeftGround || !isGrounded)
        {
            yield return null;
        }



        // 着地したので操作を解禁
        isKnockback = false;
        knockbackCoroutine = null;
        animator.SetBool("isKnockback", false);
    }

    IEnumerator SpinUntilLandRoutine(float dir)
    {
        float angle = 0f;
        while (isKnockback)
        {
            angle += spinSpeed * dir * Time.deltaTime;
            visual.localRotation = Quaternion.Euler(0f, 0f, angle);
            yield return null;
        }
        visual.localRotation = Quaternion.identity;
    }

    // =========================
    // ジャンプ
    // =========================
    void Jump(float inputX)
    {
        if (enemy != null)
        {
            // ジャンプ開始時の自分の位置を記録
            if (transform.position.x < enemy.position.x)
                jumpSide = -1;
            else
                jumpSide = 1;

            isJumping = true;
            jumpBlocked = false;
        }

        //ジャンプ時の入力で方向を決定
        if (inputX > 0.2f)
            jumpHorizontalspeed = jumpForwardSpeed;
        else if (inputX < -0.2f)
            jumpHorizontalspeed = -jumpForwardSpeed;
        else
            jumpHorizontalspeed = 0f;

        // ★追加 miyata：ジャンプした瞬間に接地判定を解除する
        isGrounded = false;

        rb.linearVelocity = new Vector2(
            jumpHorizontalspeed,
            20f
        );

        //ジャンプサウンド
        if (jumpsound != null && audioSource != null)
        {
            audioSource.PlayOneShot(jumpsound);
        }
    }

    // =========================
    // 通常移動の制限
    // =========================
    float LimitMovement(float moveSpeed)
    {
        if (isDead)
            return moveSpeed;

        if (enemy == null)
            return moveSpeed;

        Controller enemyController = enemy.GetComponent<Controller>();

        if (enemyController != null && enemyController.isDead)
            return moveSpeed;

        float distance = Mathf.Abs(
            enemy.position.x - transform.position.x
        );

        // 相手から遠いなら普通に動く
        if (distance >= slowDistance)
            return moveSpeed;

        // 自分が相手の左側
        if (transform.position.x < enemy.position.x)
        {
            // 右に進むときだけ減速
            if (moveSpeed > 0)
            {
                return SlowDown(moveSpeed, distance);
            }
        }

        // 自分が相手の右側
        else if (transform.position.x > enemy.position.x)
        {
            // 左に進むときだけ減速
            if (moveSpeed < 0)
            {
                return SlowDown(moveSpeed, distance);
            }
        }

        return moveSpeed;
    }

    // =========================
    // ジャンプの制限
    // =========================
    float LimitJumpMovement(float jumpSpeed)
    {
        if (isDead)
            return jumpSpeed;

        if (enemy == null)
            return jumpSpeed;

        Controller enemyController = enemy.GetComponent<Controller>();

        if (enemyController != null && enemyController.isDead)
            return jumpSpeed;

        float distance = Mathf.Abs(
            enemy.position.x - transform.position.x
        );

        // 遠ければ普通にジャンプ
        if (distance >= slowDistance)
            return jumpSpeed;

        // 自分がジャンプ開始時に左側だった
        if (jumpSide == -1)
        {
            // 右方向へのジャンプだけ減速
            if (jumpSpeed > 0)
            {
                return SlowDown(jumpSpeed, distance);
            }
        }

        // 自分がジャンプ開始時に右側だった
        else if (jumpSide == 1)
        {
            // 左方向へのジャンプだけ減速
            if (jumpSpeed < 0)
            {
                return SlowDown(jumpSpeed, distance);
            }
        }

        return jumpSpeed;
    }

    // =========================
    // 距離に応じて自然に減速
    // =========================
    float SlowDown(float moveSpeed, float distance)
    {
        if (isDead == true)

            return moveSpeed;

        if (distance <= stopDistance)

        {

            return 0;

        }

        // 0～1

        float ratio =

            (distance - stopDistance) /

            (slowDistance - stopDistance);

        // なめらかに減速

        ratio = Mathf.Clamp01(ratio);

        // SmoothStepで自然にする

        ratio = ratio * ratio * (3f - 2f * ratio);

        return moveSpeed * ratio;

    }

    void LateUpdate()
    {
        // 空中か地上かを Animator に伝える
        if (animator != null)
            animator.SetBool("isGrounded", isGrounded);
    }

    // =========================
    // 物理処理
    // =========================
    void FixedUpdate()
    {
        //★追加
        if (isGoal) return;
        CheckKnockbackPlayerCollision();

        PreventJumpPassing();
        PreventPlayerCrossing();
    }
    private void CheckKnockbackPlayerCollision()
    {
        if (!isKnockback || enemy == null)
            return;

        Collider2D myCollider = GetComponent<Collider2D>();
        Collider2D enemyCollider = enemy.GetComponent<Collider2D>();

        if (myCollider == null || enemyCollider == null)
            return;

        // 一度相手から離れたことを確認
        if (!myCollider.bounds.Intersects(enemyCollider.bounds))
        {
            hasSeparatedFromEnemyDuringKnockback = true;
            return;
        }

        // 最初から重なっている場合は吹っ飛びを止めない
        if (!hasSeparatedFromEnemyDuringKnockback)
            return;

        // 一度離れた後、再び接触したら停止
        if (knockbackCoroutine != null)
        {
            StopCoroutine(knockbackCoroutine);
            knockbackCoroutine = null;
        }

        isKnockback = false;
        hasLeftGround = false;

        if (animator != null)
            animator.SetBool("isKnockback", false);

        rb.linearVelocity = Vector2.zero;
    }

    // =========================
    // 万が一の入れ替わり防止
    // =========================
    void PreventJumpPassing()
    {
        if (isDead == true || enemy == null || !isJumping)
            return;

        Controller enemyController = enemy.GetComponent<Controller>();

        if (enemyController != null && enemyController.isDead)
            return;

        float stopX;

        if (!player2)
        {
            //P1
            if (jumpHorizontalspeed <= 0f)
                return;
            stopX = enemy.position.x - stopDistance;

            if (rb.position.x >= stopX)
            {
                jumpBlocked = true;
                jumpHorizontalspeed = 0f;

                rb.position = new Vector2(stopX, rb.position.y);
                rb.linearVelocity = new Vector2(0f, rb.linearVelocity.y);
            }
        }
        else
        {
            //P2
            if (jumpHorizontalspeed >= 0f)
                return;
            stopX = enemy.position.x + stopDistance;

            if (rb.position.x <= stopX)
            {
                jumpBlocked = true;
                jumpHorizontalspeed = 0f;

                rb.position = new Vector2(stopX, rb.position.y);
                rb.linearVelocity = new Vector2(0f, rb.linearVelocity.y);
            }
        }
    }

    //ジャンプ　地面にいるか検知     
    void OnCollisionEnter2D(Collision2D collision)
    {
        // ノックバック中にゾンビにぶつかった場合
        if (isKnockback)
        {
            ZombieKnockback zombie =
                collision.gameObject.GetComponent<ZombieKnockback>();

            if (zombie == null)
            {
                zombie =
                    collision.gameObject.GetComponentInParent<ZombieKnockback>();
            }

            if (zombie != null)
            {
                int zombieID = zombie.gameObject.GetInstanceID();

                // 同じゾンビへの重複ダメージを防ぐ
                if (!hitZombies.Contains(zombieID))
                {
                    hitZombies.Add(zombieID);

                    zombie.TakeDamage(2);

                    Debug.Log("吹っ飛ばされたプレイヤーがゾンビに命中！");
                }
            }
        }
        // プレイヤー同士が衝突したとき
        if (collision.gameObject.CompareTag("Player"))
        {
            // 自分が吹っ飛んでいるなら停止
            PlayerKnockback myKnockback =
                GetComponent<PlayerKnockback>();

            if (myKnockback != null && myKnockback.IsKnockbacked)
            {
                myKnockback.StopKnockback();
            }

            // 相手が吹っ飛んでいるなら停止
            PlayerKnockback enemyKnockback =
                collision.gameObject.GetComponent<PlayerKnockback>();

            if (enemyKnockback != null && enemyKnockback.IsKnockbacked)
            {
                enemyKnockback.StopKnockback();
            }
        }
        // ★変更 miyata：通常の地面だけでなく、ゾンビの頭も接地面として判定する
        if (IsGroundOrZombie(collision))
        {
            foreach (ContactPoint2D contact in collision.contacts)
            {
                // ★変更 miyata：上向きにジャンプ中は接地扱いにしない
                if (contact.normal.y > 0.5f &&
                    rb.linearVelocity.y <= 0.1f)
                {
                    isGrounded = true;

                    isJumping = false;
                    jumpBlocked = false;
                    jumpHorizontalspeed = 0f;
                }
            }
        }

        foreach (ContactPoint2D contact in collision.contacts)
        {
            //側面にぶつかった場合
            if (!isKnockback && Mathf.Abs(contact.normal.x) > 0.5f)
            {

                jumpHorizontalspeed = 0f;
                rb.linearVelocity = new Vector2(
                    0f,
                    rb.linearVelocity.y
                );

                break;
            }
        }
    }

    // ★追加 miyata：ゾンビの頭の上に乗っている間も接地判定を維持する
    private void OnCollisionStay2D(Collision2D collision)
    {
        if (IsGroundOrZombie(collision))
        {
            foreach (ContactPoint2D contact in collision.contacts)
            {
                // 上向きに飛んでいる間は接地扱いにしない
                if (contact.normal.y > 0.5f &&
                    rb.linearVelocity.y <= 0.1f)
                {
                    isGrounded = true;
                }
            }
        }
    }

    // ★追加 miyata：Groundタグの地面とゾンビの両方を接地面として扱う
    private bool IsGroundOrZombie(Collision2D collision)
    {
        // 通常の地面
        if (collision.gameObject.CompareTag("Ground"))
            return true;

        // ゾンビ本体、またはZombieMovementが付いている親オブジェクト
        if (collision.gameObject.GetComponentInParent<ZombieMovement>() != null)
            return true;

        return false;
    }

    // ★変更 miyata：地面またはゾンビから離れたときに接地判定を解除する
    void OnCollisionExit2D(Collision2D collision)
    {
        if (IsGroundOrZombie(collision))
        {
            isGrounded = false;

            // ノックバック中に接地面から離れたことを記録
            if (isKnockback)
            {
                hasLeftGround = true;
            }
        }
    }
    // =========================
    // ★追加：ゴール接触判定
    // =========================
    void OnTriggerEnter2D(Collider2D other)
    {
        if (other.CompareTag("Goal") && !isGoal)
        {
            isGoal = true;

            bool isFlying = isKnockback
                            || GetComponent<PlayerKnockback>().IsKnockbacked
                            || rb.linearVelocity.y > 0.1f;

            // 地上で歩いてゴールしたときだけ即座に止める
            if (isGrounded && !isFlying)
            {
                rb.linearVelocity = new Vector2(0f, rb.linearVelocity.y);
            }
        }
    }

    //死亡判定
    void Dead()
    {
        if (transform.position.y < -10f)
        {
            isDead = true;
            isJumping = false;
            // スピードアップ中なら効果を解除
            if (hasSpeedUpItem)
            {
                speedUpVersion++;

                speed = originalSpeed;
                jumpForwardSpeed = originalJumpForwardSpeed;

                hasSpeedUpItem = false;
            }

            // スピードダウン中なら効果を解除
            if (hasSpeedDownItem)
            {
                speedDownVersion++;

                speed = speedDownOriginalSpeed;
                jumpForwardSpeed = speedDownOriginalJumpForwardSpeed;

                hasSpeedDownItem = false;

                if (speedDownEffect != null)
                {
                    speedDownEffect.Stop();
                }
            }

            //バットの見た目消す
            if (batHolder != null)
                batHolder.SetActive(false);

            if (deadsound != null && audioSource != null)
            {
                audioSource.PlayOneShot(deadsound);
            }

            // 横方向の移動制限を解除
            rb.linearVelocity = new Vector2(0, rb.linearVelocity.y);

            StartCoroutine(Respawn());
        }
    }

    //リスポーン
    IEnumerator Respawn()
    {
        if (isDead == true)
        {
            yield return new WaitForSeconds(3f);

            if (isGoal) yield break;

            float spawnX;

            // P1は相手の左
            if (!player2)
            {
                spawnX = enemy.position.x - 20f;
            }
            // P2は相手の右
            else
            {
                spawnX = enemy.position.x + 20f;
            }

            // 地面を探す
            float searchDistance = 0f;
            float searchStep = 1f;

            RaycastHit2D hit = Physics2D.Raycast(
                new Vector2(spawnX, 10f),
                Vector2.down,
                30f
            );

            // 最初の場所に地面がなかったら左右を探す
            while (hit.collider == null || !hit.collider.CompareTag("Ground"))
            {
                searchDistance += searchStep;

                // 右側を探す
                hit = Physics2D.Raycast(
                    new Vector2(spawnX + searchDistance, 10f),
                    Vector2.down,
                    30f
                );

                // 右になければ左側を探す
                if (hit.collider == null || !hit.collider.CompareTag("Ground"))
                {
                    hit = Physics2D.Raycast(
                        new Vector2(spawnX - searchDistance, 10f),
                        Vector2.down,
                        30f
                    );
                }

                // これ以上探さない
                if (searchDistance > 20f)
                {
                    yield break;
                }
            }

            // 見つけた地面の上にリスポーン
            transform.position = new Vector3(
                hit.point.x,
                hit.point.y + 1f,
                transform.position.z
            );

            //土埃
            if (respawnDust != null)
            {
                respawnDust.Play();
            }

            // 速度などをリセット
            rb.linearVelocity = Vector2.zero;
            isKnockback = false;
            isJumping = false;
            isDead = false;
            isRespawning = true;

            // 復活アニメーション再生
            if (animator != null)
            {
                animator.SetBool("isKnockback", false);
                animator.Play("Respawn", 0, 0f);
            }

            //リスポーンサウンド
            if (respawnsound != null && audioSource != null)
            {
                audioSource.PlayOneShot(respawnsound, 1f);
            }

            // アニメが終わるまでバットは隠したまま待つ
            yield return new WaitForSeconds(0.5f);

            if (batHolder != null)
                batHolder.SetActive(true);

            isRespawning = false;
        }
    }

    //シールド硬直
    public void ApplyItemStun(float duration)
    {
        if (itemStunCoroutine != null)
        {
            StopCoroutine(itemStunCoroutine);
        }

        itemStunCoroutine = StartCoroutine(ItemStunRoutine(duration));
    }

    private IEnumerator ItemStunRoutine(float duration)
    {
        isItemStunned = true;

        yield return new WaitForSeconds(duration);

        isItemStunned = false;
        itemStunCoroutine = null;
    }
    private void PreventPlayerCrossing()
    {
        if (enemy == null || rb == null || isDead || isKnockback)
            return;

        if (GetComponent<PlayerKnockback>().IsKnockbacked)
            return;
        Controller enemyController = enemy.GetComponent<Controller>();

        if (enemyController != null && enemyController.isDead)
            return;

        float boundary;

        if (!player2)
        {
            // P1はP2の左側を維持する
            boundary = enemy.position.x - stopDistance;

            if (rb.position.x > boundary)
            {
                rb.position = new Vector2(boundary, rb.position.y);

                if (rb.linearVelocity.x > 0f)
                {
                    rb.linearVelocity = new Vector2(
                        0f,
                        rb.linearVelocity.y
                    );
                }
            }
        }
        else
        {
            // P2はP1の右側を維持する
            boundary = enemy.position.x + stopDistance;

            if (rb.position.x < boundary)
            {
                rb.position = new Vector2(boundary, rb.position.y);

                if (rb.linearVelocity.x < 0f)
                {
                    rb.linearVelocity = new Vector2(
                        0f,
                        rb.linearVelocity.y
                    );
                }
            }
        }

    }
    public IEnumerator SpeedUp()
    {
        // すでにスピードアップ中なら重ねて発動しない
        if (hasSpeedUpItem)
            yield break;

        hasSpeedUpItem = true;

        // 現在の速度を保存
        originalSpeed = speed;
        originalJumpForwardSpeed = jumpForwardSpeed;

        // スピードアップ
        speed *= 1.5f;
        jumpForwardSpeed *= 1.5f;

        // エフェクト再生
        if (speedUpEffect != null)
        {
            speedUpEffect.Play();
        }

        // 今回のスピードアップ番号を保存
        int myVersion = ++speedUpVersion;

        yield return new WaitForSeconds(10f);

        // 死亡などで解除済みなら何もしない
        if (myVersion != speedUpVersion)
            yield break;

        // 元の速度に戻す
        speed = originalSpeed;
        jumpForwardSpeed = originalJumpForwardSpeed;

        hasSpeedUpItem = false;

        // エフェクト停止
        if (speedUpEffect != null)
        {
            speedUpEffect.Stop();
        }
    }

    public IEnumerator SpeedDown()
    {
        // すでにスピードダウン中なら重ねて発動しない
        if (hasSpeedDownItem)
            yield break;

        hasSpeedDownItem = true;

        // 現在の速度を保存
        speedDownOriginalSpeed = speed;
        speedDownOriginalJumpForwardSpeed = jumpForwardSpeed;

        // スピードダウン（50%にする）
        speed *= 0.5f;
        jumpForwardSpeed *= 0.5f;

        // エフェクト再生
        if (speedDownEffect != null)
        {
            speedDownEffect.Play();
        }

        // 今回のスピードダウン番号を保存
        int myVersion = ++speedDownVersion;

        yield return new WaitForSeconds(10f);

        // 死亡などで解除済みなら何もしない
        if (myVersion != speedDownVersion)
            yield break;

        // 元の速度に戻す
        speed = speedDownOriginalSpeed;
        jumpForwardSpeed = speedDownOriginalJumpForwardSpeed;

        hasSpeedDownItem = false;

        // エフェクト停止
        if (speedDownEffect != null)
        {
            speedDownEffect.Stop();
        }
    }

    void SetWalking(bool walking)
    {
        if (animator != null)
            animator.SetBool("isWalking", walking);
    }

    void PlayStepSound(bool walking)
    {
        if (stepSource == null) return;

        // ★ここから追加(指定の長さを超えたら止める)
        if (stepSource.isPlaying && stepSource.time >= stepLength)
            stepSource.Stop();

        // 止まったら足音を止める
        if (!walking)
        {
            stepTimer = 0f;
            if (stepSource.isPlaying) stepSource.Stop();
            return;
        }

        stepTimer -= Time.deltaTime;

        if (stepTimer <= 0f)
        {
            stepSource.clip = walksound;
            stepSource.volume = 0.6f;
            stepSource.Play();
            stepTimer = stepInterval;
        }
    }

    //振り向き
    void SetFacing(bool faceRight)
    {
        Vector3 s = visual.localScale;
        s.x = Mathf.Abs(s.x) * (faceRight ? 1f : -1f);
        visual.localScale = s;
    }

}