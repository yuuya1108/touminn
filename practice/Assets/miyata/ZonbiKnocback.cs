
using System.Collections.Generic;
using UnityEngine;

public class ZombieKnockback : MonoBehaviour
{
    private Rigidbody2D rb;
    private bool isKnockedBack = false;

    // プレイヤーに当たった回数
    private int playerHitCount = 0;
    // 一度ぶつかったプレイヤーを記録
    private HashSet<int> hitPlayers = new HashSet<int>();
    [Header("着地判定")]
    public LayerMask groundLayer;

    [Header("プレイヤー接触時のノックバック")]
    public float collisionKnockbackX = 20f;
    public float collisionKnockbackY = 10f;
    public float collisionHitStunDuration = 0f;

    private float receivedPowerX;
    private float receivedPowerY;

    [Header("吹っ飛び中のプレイヤー判定")]
    public Vector2 playerHitboxSize = new Vector2(1.5f, 2f);
    public Vector2 playerHitboxOffset = Vector2.zero;

    // miyata：吹っ飛び中にダメージを与えたゾンビを記録
    private HashSet<int> hitZombies = new HashSet<int>();
    [Header("ゾンビHP")]
    public int maxHP = 2;
    private int currentHP = 2;

    private bool isDead = false;

    private int attackerPlayerID = -1;

    // ゾンビを飛ばしたプレイヤーの向き
    private int attackerFacingDirection = 1;
    private void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
        currentHP = maxHP;
    }

    // ゾンビが吹っ飛ばされたとき
    public void GetKnockedBack(
       float powerX,
       float powerY,
       Controller attacker)
    {
        isKnockedBack = true;
        playerHitCount = 0;
        hitPlayers.Clear();

        // miyata：ゾンビへの命中記録もリセット
        hitZombies.Clear();

        if (rb == null) return;

        ZombieMovement movement = GetComponent<ZombieMovement>();

        if (movement != null && movement.IsRising())
            return;

        isKnockedBack = true;
        playerHitCount = 0;

        attackerPlayerID = attacker != null
            ? attacker.gameObject.GetInstanceID()
            : -1;

        if (attacker != null)
        {
            if (!attacker.player2)
            {
                attackerFacingDirection =
                    attacker.spriteRenderer.flipX ? -1 : 1;
            }
            else
            {
                attackerFacingDirection =
                    attacker.spriteRenderer.flipX ? 1 : -1;
            }
        }

        receivedPowerX = Mathf.Abs(powerX);
        receivedPowerY = powerY;

        rb.linearVelocity = Vector2.zero;
        rb.linearVelocity = new Vector2(powerX, powerY);
    }

    // ダメージを受ける処理
    public void TakeDamage(int damage)
    {
        if (isDead) return;

        currentHP -= damage;

        Debug.Log("ゾンビHP：" + currentHP + " / " + maxHP);

        if (currentHP <= 0)
        {
            isDead = true;
            isKnockedBack = false;
            Destroy(gameObject);
        }
    }

    public void TryHitPlayer(GameObject otherObject)
    {
        if (!isKnockedBack) return;
        if (rb == null) return;

        Controller player = otherObject.GetComponent<Controller>();

        if (player == null)
            player = otherObject.GetComponentInParent<Controller>();

        if (player == null)
            return;

        int playerID = player.gameObject.GetInstanceID();

        // 攻撃した本人には当たらない
        if (playerID == attackerPlayerID)
            return;

        // 同じプレイヤーには一度だけ当たる
        if (hitPlayers.Contains(playerID))
            return;

        // ゾンビの飛んでいる方向を取得
        float velocityX = rb.linearVelocity.x;

        if (Mathf.Abs(velocityX) < 0.1f)
            return;

        float directionX = attackerFacingDirection;

        playerHitCount++;

        Debug.Log("飛んでいるゾンビが命中！ " + playerHitCount + "回目");

        hitPlayers.Add(playerID);

        player.ReceiveKnockback(
            directionX * receivedPowerX,
            receivedPowerY,
            collisionHitStunDuration
        );
        // プレイヤーに当たったダメージ
        TakeDamage(1);
        // 2回目の命中でゾンビを消す
        if (playerHitCount >= 2)
        {
            isKnockedBack = false;
            Destroy(gameObject);
        }
    }


    // miyata：ゾンビ同士の衝突判定
    private void OnCollisionEnter2D(Collision2D collision)
    {
        if (!isKnockedBack)
        {
            CheckGround(collision);
            return;
        }

        // miyata：相手ゾンビへの攻撃判定
        if (TryHitZombie(collision.gameObject))
            return;

        // プレイヤーとの衝突判定
        TryHitPlayer(collision.gameObject);

        // 地面との衝突判定
        CheckGround(collision);
    }
    // miyata：吹っ飛んだゾンビが別のゾンビに当たったとき
    private bool TryHitZombie(GameObject otherObject)
    {
        if (!isKnockedBack)
            return false;

        ZombieKnockback otherZombie =
            otherObject.GetComponent<ZombieKnockback>();

        if (otherZombie == null)
        {
            otherZombie =
                otherObject.GetComponentInParent<ZombieKnockback>();
        }

        // 自分自身やゾンビ以外なら無視
        if (otherZombie == null || otherZombie == this)
            return false;

        int zombieID = otherZombie.gameObject.GetInstanceID();

        // 同じゾンビには一度だけダメージ
        if (hitZombies.Contains(zombieID))
            return true;

        // miyata：命中したゾンビを記録
        hitZombies.Add(zombieID);

        Debug.Log("吹っ飛んだゾンビが別のゾンビに命中！");

        // 相手のゾンビだけHPを2減らす
        otherZombie.TakeDamage(2);

        return true;
    }
    // miyata：すでに接触しているゾンビにもダメージを与える
    private void OnCollisionStay2D(Collision2D collision)
    {
        if (!isKnockedBack)
            return;

        TryHitZombie(collision.gameObject);
    }

    private void CheckGround(Collision2D collision)
    {
        if (!isKnockedBack) return;

        if (((1 << collision.gameObject.layer) & groundLayer) == 0)
            return;

        foreach (ContactPoint2D contact in collision.contacts)
        {
            // 地面から上向きの接触なら着地
            if (contact.normal.y > 0.5f)
            {
                isKnockedBack = false;

                Debug.Log("ゾンビのノックバック解除！");
                return;
            }
        }
    }

    public bool IsKnockedBack()
    {
        return isKnockedBack;
    }

}
