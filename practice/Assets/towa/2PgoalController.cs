using UnityEngine;
using TMPro;

[RequireComponent(typeof(BoxCollider2D))]
public class goalContoroller : MonoBehaviour
{
    public static bool IsGoal { get; private set; }

    [SerializeField] private GameObject goalText;

    [Header("このゴール判定に反応させない2Pオブジェクト")]
    [SerializeField] private GameObject ignorePlayer2;

    [Header("ゴール後に止めたい操作スクリプト（1P・2P）")]
    [SerializeField] private MonoBehaviour[] controlScripts;

    [Header("伸び始めるまでの秒数")]
    [SerializeField] private float startDelaySeconds = 60f;

    [Header("伸びる設定（1秒あたり）")]
    [SerializeField] private float expandSpeedPerSecond = 2.5f;
    [SerializeField] private float maxWidth = 10f;

    private BoxCollider2D[] goalColliders;
    private float elapsedSeconds = 0f;

    private void Awake()
    {
        IsGoal = false; // シーン再読み込み時に必ずリセットする
        goalColliders = GetComponents<BoxCollider2D>();
        IgnorePlayer2Colliders();
    }

    private void IgnorePlayer2Colliders()
    {
        if (ignorePlayer2 == null)
        {
            return;
        }

        // 非アクティブな子オブジェクトのコライダーも含めて除外する
        Collider2D[] player2Colliders = ignorePlayer2.GetComponentsInChildren<Collider2D>(true);
        foreach (BoxCollider2D goalCol in goalColliders)
        {
            if (goalCol == null) continue;

            foreach (Collider2D p2Col in player2Colliders)
            {
                if (p2Col == null) continue;
                Physics2D.IgnoreCollision(goalCol, p2Col, true);
            }
        }
    }

    private void FixedUpdate()
    {
        if (IsGoal)
        {
            return; // 決着後はゴール判定の拡大も止める
        }

        elapsedSeconds += Time.fixedDeltaTime;
        if (elapsedSeconds < startDelaySeconds)
        {
            return;
        }

        foreach (BoxCollider2D col in goalColliders)
        {
            if (col == null) continue;

            Vector2 size = col.size;
            if (size.x >= maxWidth)
            {
                continue;
            }

            float nextWidth = Mathf.Min(size.x + expandSpeedPerSecond * Time.fixedDeltaTime, maxWidth);
            float deltaWidth = nextWidth - size.x;

            // 左端の位置を固定したまま右(+X)へ伸ばす
            size.x = nextWidth;
            Vector2 offset = col.offset;
            offset.x += deltaWidth * 0.5f;

            col.size = size;
            col.offset = offset;
        }
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (IsGoal)
        {
            return; // もう片方のゴールと同時に反応しないようにする
        }

        if (other.CompareTag("Player"))
        {
            IsGoal = true;
            StopAllPlayers();
            Debug.Log("1Pをゴールに吹っ飛ばした");
            if (goalText != null)
            {
                goalText.SetActive(true);
            }
        }
    }

    private void StopAllPlayers()
    {
        foreach (MonoBehaviour script in controlScripts)
        {
            if (script == null) continue;
            script.enabled = false;

            if (script.TryGetComponent(out Rigidbody2D rb))
            {
                rb.linearVelocity = Vector2.zero;
                rb.angularVelocity = 0f;
            }

            Animator animator = script.GetComponentInChildren<Animator>();
            if (animator != null)
            {
                animator.speed = 0f;
            }
        }
    }
}

