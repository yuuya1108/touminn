
using UnityEngine;
using UnityEngine.Audio;
using System.Collections.Generic;

public class ZombieSpawner : MonoBehaviour
{
    public GameObject zombiePrefab;

    [Header("出現音")]
    public AudioSource audioSource;
    public AudioClip spawnSound;

    [Header("出現設定")]
    public float spawnInterval = 5.0f;

    [Header("上限設定")]
    public int maxZombies = 4;

    [Header("地面検知の設定")]
    public LayerMask groundLayer;
    public float raySpawnY = 10f;
    public float yOffset = 0f;

    private float timer;
    private Camera mainCamera;

    // 出現する左右を管理
    private bool spawnLeftNext;
    private bool isFirstSpawn = true;

    private void Start()
    {
        mainCamera = Camera.main;
    }

    void Update()
    {
        timer += Time.deltaTime;

        if (timer >= spawnInterval)
        {
            // 現在いるゾンビの数を数える
            int currentZombieCount =
                GameObject.FindGameObjectsWithTag("Enemy").Length;

            // 上限より少なければ出現
            if (currentZombieCount < maxZombies)
            {
                SpawnZombieInsideScreen();
            }

            timer = 0;
        }
    }

    void SpawnZombieInsideScreen()
    {
        if (mainCamera == null || zombiePrefab == null)
            return;

        // ワールド座標のZ=0平面までの距離を取得
        float cameraDepth =
            mainCamera.WorldToViewportPoint(Vector3.zero).z;

        // カメラの表示範囲を取得
        Vector3 bottomLeft =
            mainCamera.ViewportToWorldPoint(
                new Vector3(0, 0, cameraDepth));

        Vector3 topRight =
            mainCamera.ViewportToWorldPoint(
                new Vector3(1, 1, cameraDepth));

        float screenLeft = bottomLeft.x;
        float screenRight = topRight.x;
        float screenBottom = bottomLeft.y;
        float screenTop = topRight.y;

        // Groundタグの地面を取得
        GameObject[] allGrounds =
            GameObject.FindGameObjectsWithTag("Ground");

        List<Collider2D> visibleGrounds =
            new List<Collider2D>();

        foreach (GameObject ground in allGrounds)
        {
            Collider2D col = ground.GetComponent<Collider2D>();

            if (col == null)
                continue;

            Bounds b = col.bounds;

            // 地面の中央がカメラ内にあるか確認
            bool insideScreen =
                b.center.x >= screenLeft &&
                b.center.x <= screenRight &&
                b.max.y >= screenBottom &&
                b.max.y <= screenTop;

            if (insideScreen)
            {
                visibleGrounds.Add(col);
            }
        }

        // 地面がなければ終了
        if (visibleGrounds.Count == 0)
        {
            return;
        }

        // 左右の地面を探す
        Collider2D leftGround = null;
        Collider2D rightGround = null;

        foreach (Collider2D col in visibleGrounds)
        {
            if (leftGround == null ||
                col.bounds.center.x < leftGround.bounds.center.x)
            {
                leftGround = col;
            }

            if (rightGround == null ||
                col.bounds.center.x > rightGround.bounds.center.x)
            {
                rightGround = col;
            }
        }

        // 1回目だけランダム
        if (isFirstSpawn)
        {
            spawnLeftNext = Random.value < 0.5f;
            isFirstSpawn = false;
        }

        // 左右交互に選ぶ
        Collider2D selectedGround =
            spawnLeftNext ? leftGround : rightGround;

        spawnLeftNext = !spawnLeftNext;

        // 地面の中央から出現
        Vector3 spawnPosition = new Vector3(
            selectedGround.bounds.center.x,
            selectedGround.bounds.max.y + yOffset,
            0f
        );

        Instantiate(zombiePrefab, spawnPosition, Quaternion.identity);

        // 出現音
        if (audioSource != null && spawnSound != null)
        {
            audioSource.PlayOneShot(spawnSound);
        }

    }
}
