
using UnityEngine;

public class EnemyTouchDamage : MonoBehaviour
{
    [Header("通常攻撃")]
    public float attackRange = 1.5f;       // プレイヤーを攻撃対象として探す範囲
    public float attackWindup = 0.3f;      // 攻撃前の予備時間（現在は未使用）
    public float attackDuration = 0.85f;   // 攻撃開始から終了までの時間
    public float attackCooldown = 1.5f;    // 攻撃終了後、次の攻撃までの待ち時間

    [Header("攻撃判定のタイミング")]
    public float attackHitTime = 0.5f;     // 攻撃開始から何秒後に攻撃判定を出すか

    [Header("通常攻撃のノックバック")]
    public float knockbackX = 8f;          // プレイヤーを横方向に吹っ飛ばす強さ
    public float knockbackY = 7f;          // プレイヤーを上方向に吹っ飛ばす強さ
    public float hitStunDuration = 0.5f;   // プレイヤーの攻撃後の硬直時間

    [Header("攻撃判定")]
    public float attackRadius = 1.2f;      // 攻撃判定の円の大きさ
    public float attackOffsetX = 0.8f;     // ゾンビの位置から左右にずらす距離
    public float attackOffsetY = 0.3f;     // ゾンビの位置から上下にずらす距離

    // ゾンビのノックバック状態を確認するためのコンポーネント
    private ZombieKnockback zombieKnockback;

    // ゾンビ本体の物理挙動を操作するためのコンポーネント
    private Rigidbody2D zombieRb;

    // 攻撃アニメーションを操作するためのコンポーネント
    private Animator animator;

    // 現在、ゾンビが攻撃中かどうか
    private bool isAttacking;

    // 今回の攻撃で、すでに攻撃判定を出したかどうか
    private bool attackHitDone;

    // 攻撃を開始してから経過した時間
    private float attackTimer;

    // 次の攻撃までの残り待ち時間
    private float cooldownTimer;

    // 攻撃する方向（右なら1、左なら-1）
    private int attackDirection = 1;
    [Header("ゾンビ攻撃サウンド")]
    public AudioClip attackHitSound;
    private AudioSource audioSource;


    // ZombieMovementなどから攻撃中かどうかを確認できるようにする
    public bool IsAttacking
    {
        get { return isAttacking; }
    }

    private void Awake()
    {
        zombieKnockback = GetComponentInParent<ZombieKnockback>();
        zombieRb = GetComponentInParent<Rigidbody2D>();
        animator = GetComponentInParent<Animator>();

        // miyata：攻撃音用のAudioSourceを取得
        audioSource = GetComponentInParent<AudioSource>();

        // miyata：なければ追加
        if (audioSource == null)
            audioSource = gameObject.AddComponent<AudioSource>();
    }

    private void Update()
    {
        // ノックバック中は攻撃を中断する
        // 攻撃中のままにならないようにアニメーションも解除する
        if (zombieKnockback != null &&
            zombieKnockback.IsKnockedBack())
        {
            isAttacking = false;
            attackHitDone = false;
            attackTimer = 0f;

            if (animator != null)
            {
                animator.SetBool("isAttacking", false);
            }

            return;
        }

        // 攻撃クールダウンの残り時間を減らす
        if (cooldownTimer > 0f)
        {
            cooldownTimer -= Time.deltaTime;
        }

        // すでに攻撃中の場合
        if (isAttacking)
        {
            // 攻撃中はゾンビ本体が移動しないようにする
            if (zombieRb != null)
            {
                zombieRb.linearVelocity = Vector2.zero;
                zombieRb.angularVelocity = 0f;
            }

            // 攻撃開始からの経過時間を計測する
            attackTimer += Time.deltaTime;

            // 指定した時間が経過したら、一度だけ攻撃判定を出す
            if (!attackHitDone &&
                attackTimer >= attackHitTime)
            {
                AttackPlayer();

                // 同じ攻撃中に何度も判定が出ないようにする
                attackHitDone = true;
            }

            // 攻撃時間が終わったら攻撃状態を解除する
            if (attackTimer >= attackDuration)
            {
                FinishAttack();
            }

            return;
        }

        // クールダウンが残っている間は次の攻撃を行わない
        if (cooldownTimer > 0f)
        {
            return;
        }

        // 攻撃範囲内にプレイヤーがいるか確認する
        Transform target = FindPlayerInAttackRange();

        // プレイヤーがいなければ攻撃を開始しない
        if (target == null)
        {
            return;
        }

        // プレイヤーがいる方向を記録する
        attackDirection =
            target.position.x >= transform.position.x ? 1 : -1;

        // プレイヤーが範囲内にいるので攻撃を開始する
        StartAttack();
    }

    // ゾンビの攻撃を開始する処理
    private void StartAttack()
    {
        isAttacking = true;

        // 今回の攻撃の判定をまだ出していない状態にする
        attackHitDone = false;

        // 攻撃時間を最初から計測し直す
        attackTimer = 0f;

        if (animator != null)
        {
            // Animatorに攻撃中であることを伝える
            animator.SetBool("isAttacking", true);

            // 攻撃アニメーションを最初から再生する
            animator.Play("ZombiAttack", 0, 0f);
        }

        // 攻撃開始時にゾンビの移動を止める
        if (zombieRb != null)
        {
            zombieRb.linearVelocity = Vector2.zero;
            zombieRb.angularVelocity = 0f;
        }
    }

    // ゾンビの攻撃を終了する処理
    private void FinishAttack()
    {
        // 攻撃状態を解除する
        isAttacking = false;

        // 次の攻撃までのクールダウンを設定する
        cooldownTimer = attackCooldown;

        if (animator != null)
        {
            // Animatorに攻撃終了を伝える
            animator.SetBool("isAttacking", false);
        }
    }

    // 攻撃範囲内にいる最も近いプレイヤーを探す処理
    private Transform FindPlayerInAttackRange()
    {
        // Playerタグが付いているオブジェクトをすべて取得する
        GameObject[] players =
            GameObject.FindGameObjectsWithTag("Player");

        Transform nearest = null;

        // 最初は攻撃範囲の距離を基準にする
        float nearestDistance = attackRange;

        foreach (GameObject player in players)
        {
            // ゾンビより高い位置にいるプレイヤーは対象から外す
            if (player.transform.position.y >
                transform.position.y + 1.0f)
            {
                continue;
            }

            // ゾンビとプレイヤーの距離を計算する
            float distance = Vector2.Distance(
                transform.position,
                player.transform.position
            );

            // 攻撃範囲内で、今までより近いプレイヤーを記録する
            if (distance <= nearestDistance)
            {
                nearestDistance = distance;
                nearest = player.transform;
            }
        }

        // 見つかった最も近いプレイヤーを返す
        return nearest;
    }

    private void AttackPlayer()
    {
        Vector2 attackPosition =
            (Vector2)transform.position +
            new Vector2(
                attackDirection * attackOffsetX,
                attackOffsetY
            );

        Collider2D[] hits = Physics2D.OverlapCircleAll(
            attackPosition,
            attackRadius
        );

        // miyata：今回の攻撃で命中したか
        bool hitPlayer = false;

        foreach (Collider2D hit in hits)
        {
            Controller player = hit.GetComponent<Controller>();

            if (player == null)
                player = hit.GetComponentInParent<Controller>();

            if (player == null)
                continue;

            float direction =
                hit.transform.position.x >= transform.position.x
                ? 1f : -1f;

            player.ReceiveKnockback(
                direction * knockbackX,
                knockbackY,
                hitStunDuration
            );

            // miyata：命中を記録
            hitPlayer = true;
        }

        // miyata：命中した場合だけ攻撃音を再生
        if (hitPlayer &&
            attackHitSound != null &&
            audioSource != null)
        {
            audioSource.PlayOneShot(attackHitSound,2f);
        }
    }

    private void OnCollisionEnter2D(Collision2D collision)
    {
        // ゾンビのノックバックによる命中処理は
        // ZombieKnockback側で管理する
    }
}
