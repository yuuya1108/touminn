
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class PlayerKnockback : MonoBehaviour
{
    private Rigidbody2D rb;
    private bool isKnockbacked = false;

    // ノックバック中にダメージを与えたゾンビ
    private HashSet<int> hitZombies = new HashSet<int>();

    [SerializeField] private float knockbackDuration = 0.1f;

    private void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
    }

    // 外部から呼ばれるノックバック開始メソッド
    public void ApplyKnockback(Vector2 direction, float force)
    {
        if (isKnockbacked) return;

        // 新しいノックバック開始時に記録をリセット
        hitZombies.Clear();

        StartCoroutine(KnockbackRoutine(direction, force));
    }

    private IEnumerator KnockbackRoutine(Vector2 direction, float force)
    {
        isKnockbacked = true;

        rb.linearVelocity = Vector2.zero;
        rb.AddForce(direction * force, ForceMode2D.Impulse);

        yield return new WaitForSeconds(knockbackDuration);

        rb.linearVelocity = Vector2.zero;

        isKnockbacked = false;
    }

    // ノックバック中にゾンビにぶつかったとき
    private void OnCollisionEnter2D(Collision2D collision)
    {
        if (!isKnockbacked) return;

        ZombieKnockback zombie =
            collision.gameObject.GetComponent<ZombieKnockback>();

        if (zombie == null)
        {
            zombie =
                collision.gameObject.GetComponentInParent<ZombieKnockback>();
        }

        if (zombie == null) return;

        int zombieID = zombie.gameObject.GetInstanceID();

        // 同じゾンビへの重複ダメージを防ぐ
        if (hitZombies.Contains(zombieID)) return;

        hitZombies.Add(zombieID);

        // ゾンビに1ダメージ
        zombie.TakeDamage(2);

        Debug.Log("吹っ飛ばされたプレイヤーがゾンビに命中！");
    }

    public bool IsKnockbacked => isKnockbacked;

    // 吹っ飛びを強制終了
    public void StopKnockback()
    {
        StopAllCoroutines();

        rb.linearVelocity = Vector2.zero;

        isKnockbacked = false;
        hitZombies.Clear();
    }
}
