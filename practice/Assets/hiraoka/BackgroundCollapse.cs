using UnityEngine;
using System.Collections;

public class BackgroundCollapse : MonoBehaviour
{
    [Header("崩壊設定")]
    public float collapseDuration = 30f;
    public float updateInterval = 0.05f;
    public int particleSize = 3;
    public float randomAmount = 0.08f;

    [Header("崩壊開始までの待ち時間")]
    public float startDelay = 60f;

    [Header("砂粒設定")]
    public float sandSize = 0.035f;
    public float sandLifetime = 2.5f;
    public float sandSpeed = 1.5f;
    public float gravity = 0.8f;
    public float horizontalSpread = 0.8f;
    public bool clearSandOnGoal = false;

    private SpriteRenderer sr;
    private Texture2D damagedTexture;
    private Color[] originalPixels;
    private ParticleSystem sandParticles;
    private int width;
    private int height;
    private float elapsedTime;

    private Coroutine collapseCoroutine;
    private bool isStopped = false;

    void Start()
    {
        sr = GetComponent<SpriteRenderer>();
        Texture2D original = sr.sprite.texture;
        width = original.width;
        height = original.height;
        originalPixels = original.GetPixels();

        damagedTexture = new Texture2D(
            width, height,
            TextureFormat.RGBA32,
            false
        );
        damagedTexture.filterMode = FilterMode.Point;
        damagedTexture.SetPixels(originalPixels);
        damagedTexture.Apply();

        Sprite newSprite = Sprite.Create(
            damagedTexture,
            new Rect(0, 0, width, height),
            sr.sprite.pivot / new Vector2(width, height),
            sr.sprite.pixelsPerUnit
        );
        sr.sprite = newSprite;

        CreateSandParticles();
        collapseCoroutine = StartCoroutine(Collapse());
    }

    void Update()
    {
        if (!isStopped && (GoalContoroller.IsGoal || goalContoroller.IsGoal))
        {
            StopCollapse();
        }
    }

    public void StopCollapse()
    {
        if (isStopped) return;
        isStopped = true;

        if (collapseCoroutine != null)
        {
            StopCoroutine(collapseCoroutine);
            collapseCoroutine = null;
        }

        if (sandParticles != null && clearSandOnGoal)
        {
            sandParticles.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        }
    }

    void CreateSandParticles()
    {
        GameObject sandObject = new GameObject("SandParticles");
        sandParticles = sandObject.AddComponent<ParticleSystem>();
        sandObject.transform.position = Vector3.zero;

        var main = sandParticles.main;
        main.loop = false;
        main.playOnAwake = false;
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        main.startLifetime = sandLifetime;
        main.startSpeed = 0f;
        main.startSize = sandSize;
        main.maxParticles = 30000;
        main.gravityModifier = gravity;

        var emission = sandParticles.emission;
        emission.enabled = false;

        var shape = sandParticles.shape;
        shape.enabled = false;

        var renderer = sandObject.GetComponent<ParticleSystemRenderer>();
        renderer.sortingLayerID = sr.sortingLayerID;
        renderer.sortingOrder = sr.sortingOrder + 1;

        Shader shader = Shader.Find("Sprites/Default");
        if (shader != null)
        {
            renderer.material = new Material(shader);
        }

        sandParticles.Play();
    }

    IEnumerator Collapse()
    {
        // 崩壊開始まで待機
        yield return new WaitForSeconds(startDelay);

        while (elapsedTime < collapseDuration && !isStopped && !GoalContoroller.IsGoal && !goalContoroller.IsGoal)
        {
            elapsedTime += updateInterval;
            float progress = Mathf.Clamp01(elapsedTime / collapseDuration);

            // 左右から中央へ進む崩壊ライン
            float collapseLine = progress * 0.5f;

            for (int y = 0; y < height; y += particleSize)
            {
                for (int x = 0; x < width; x += particleSize)
                {
                    float normalizedX = (float)x / width;
                    float distance = Mathf.Min(normalizedX, 1f - normalizedX);
                    float noise = Random.Range(-randomAmount, randomAmount);

                    if (distance < collapseLine + noise)
                    {
                        Color sandColor = damagedTexture.GetPixel(
                            Mathf.Min(x + particleSize / 2, width - 1),
                            Mathf.Min(y + particleSize / 2, height - 1)
                        );

                        if (sandColor.a > 0.1f)
                        {
                            EmitSand(x, y, sandColor);
                        }

                        for (int py = 0; py < particleSize; py++)
                        {
                            for (int px = 0; px < particleSize; px++)
                            {
                                int pixelX = x + px;
                                int pixelY = y + py;
                                if (pixelX < width && pixelY < height)
                                {
                                    damagedTexture.SetPixel(pixelX, pixelY, Color.clear);
                                }
                            }
                        }
                    }
                }
            }

            damagedTexture.Apply();
            yield return new WaitForSeconds(updateInterval);
        }
    }

    void EmitSand(int x, int y, Color color)
    {
        float ppu = sr.sprite.pixelsPerUnit;

        // ピクセル座標をワールド座標に変換
        Vector3 localPosition = new Vector3(
            (x + particleSize * 0.5f - sr.sprite.pivot.x) / ppu,
            (y + particleSize * 0.5f - sr.sprite.pivot.y) / ppu,
            0f
        );
        Vector3 worldPosition = transform.TransformPoint(localPosition);

        ParticleSystem.EmitParams emit = new ParticleSystem.EmitParams();
        emit.position = worldPosition;
        emit.startColor = color;
        emit.startSize = sandSize * Random.Range(0.6f, 1.4f);
        emit.startLifetime = sandLifetime * Random.Range(0.7f, 1.3f);

        // 下方向に落ちつつ左右に散る
        emit.velocity = new Vector3(
            Random.Range(-horizontalSpread, horizontalSpread),
            -Random.Range(sandSpeed * 0.5f, sandSpeed * 1.5f),
            0f
        );

        sandParticles.Emit(emit, 1);
    }
}

