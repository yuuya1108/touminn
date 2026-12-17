using System.Collections;
using System.Collections.Generic;
using UnityEngine;
public class bat : MonoBehaviour

{

    public bool player2 = false;

    [Header("攻撃範囲")]

    public float attackRangeX = 2f;

    public float attackRangeY = 1.5f;

    [Header("溜め段階")]

    public float mediumChargeThreshold = 2f;

    public float maxChargeTime = 4f;

    public float autoReleaseTime = 6f;

    [Header("通常攻撃")]

    public float normalPowerX = 10f;

    public float normalPowerY = 4f;

    public float normalHitStun = 0.4f;

    public float normalAttackCooldown = 0.3f;

    [Header("中溜め攻撃")]

    public float mediumPowerX = 15f;

    public float mediumPowerY = 6f;

    public float mediumHitStun = 0.8f;

    public float mediumAttackCooldown = 0.6f;

    [Header("強溜め攻撃")]

    public float chargedPowerX = 25f;

    public float chargedPowerY = 9f;

    public float chargedHitStun = 1.5f;

    public float chargedAttackCooldown = 1.2f;

    [Header("見た目")]

    public SpriteRenderer spriteRenderer;

    public Sprite defaultSprite;

    public Sprite startChargeSprite;

    public Sprite normalAttackSprite;

    public Sprite normalChargeSprite;

    public Sprite normalRecoverySprite;

    public Sprite mediumChargeSprite;

    public Sprite mediumAttackSprite;

    public Sprite mediumRecoverySprite;

    public Sprite maxChargeSprite;

    public Sprite chargedAttackSprite;

    public Sprite chargedRecoverySprite;

    [Header("攻撃対象")]

    public Transform enemy;

    public Transform zombieEnemy;

    [Header("攻撃状態")]

    public bool isAttackCooldown = false;

    public bool isAttacking = false;

    private float currentChargeTime = 0f;

    private bool isCharging = false;

    private AudioSource audioSource;

    [Header("攻撃サウンド")]

    public AudioClip weakAttacksound;

    public AudioClip mediumAttacksound;

    public AudioClip maxAttacksound;

    public AudioClip airAttacksound;

    public AudioClip metalBatSound;

    public AudioClip metalBatBreakSound;

    [Header("金属バット")]

    public bool hasMetalBat = false;

    public int metalBatDurability = 3;

    public float metalPowerMultiplier = 1.5f;

    [Header("金属バットの見た目")]

    public GameObject metalBatObject;

    [Header("木のバットの見た目")]
    public GameObject woodBatObject;

    // --- ★追加：壊れかけのバット設定 ---

    [Header("壊れかけのバット")] public bool hasBrokenBat = false;

    public int brokenBatDurability = 3;

    // 3回当てたら壊れる

    public float brokenPowerMultiplier = 0.5f;

    // 威力は通常の0.5倍（弱体化）

    [Header("壊れかけのバットの見た目")] public GameObject brokenBatObject;

    private Sprite woodenBatSprite;

    private SpriteRenderer batSpriteRenderer;

    public Controller controller;

    public AutoGuardItem shield;
    // miyata：溜めエフェクト
    [Header("溜めエフェクト")]
    public ParticleSystem normalChargeEffect;
    public ParticleSystem mediumChargeEffect;
    public ParticleSystem maxChargeEffect;

    private ParticleSystem activeChargeEffect;

    // miyata：バット攻撃エフェクト
    [Header("バット攻撃エフェクト")]
    public ParticleSystem normalAttackEffect;
    public ParticleSystem mediumAttackEffect;
    public ParticleSystem maxAttackEffect;

    [Header("金属バット攻撃エフェクト")]
    public ParticleSystem metalNormalAttackEffect;
    public ParticleSystem metalMediumAttackEffect;
    public ParticleSystem metalMaxAttackEffect;
    // miyata：攻撃開始時に金属バットだったかを保存
    private bool releasedWithMetalBat = false;
    // miyata：エフェクトの初期スケールを保存
    private Vector3 effectOriginalScale;

    private int currentChargeStage = 0;

    // miyata：攻撃時の溜め段階を保存
    private int releasedChargeStage = 0;

    private void Start()

    {

        controller = GetComponent<Controller>();

        shield = GetComponent<AutoGuardItem>();

        audioSource = GetComponent<AudioSource>();
        // miyata：通常・中・強エフェクトの初期スケールを保存
        if (normalAttackEffect != null)
            effectOriginalScale = normalAttackEffect.transform.localScale;

        if (spriteRenderer == null)

            spriteRenderer = GetComponentInChildren<SpriteRenderer>();

        batSpriteRenderer = spriteRenderer;

        if (batSpriteRenderer != null)

            woodenBatSprite = batSpriteRenderer.sprite;

        // 最初は金属バットを非表示にする

        if (metalBatObject != null)

            metalBatObject.SetActive(false);

    }

    private void Update()

    {

        Controller myController = GetComponent<Controller>();
        // miyata：溜め段階に応じてエフェクトを切り替える
        UpdateChargeEffect();

        if (isAttackCooldown || isAttacking)

            return;

        //死ぬとアイテム削除

        if (controller.isDead == true)

        {

            BreakMetalBat();

            BreakBrokenBat(); // ★追加：死亡時に壊れかけバットも消す

            shield.hasItem = false;

            if (shield.shieldObject != null)

            {

                shield.shieldObject.SetActive(false);

            }

        }

        if (isAttackCooldown || isAttacking)

            return;

        if (myController != null &&

            (myController.isItemStunned || myController.isDead || myController.isRespawning))

            return;

        KeyCode attackKey = player2

            ? KeyCode.DownArrow

            : KeyCode.S;

        KeyCode gamepadAttackKey = player2

            ? KeyCode.Joystick2Button5

            : KeyCode.Joystick1Button5;

        bool keyDown =

            Input.GetKeyDown(attackKey) ||

            Input.GetKeyDown(gamepadAttackKey);

        bool keyHeld =

            Input.GetKey(attackKey) ||

            Input.GetKey(gamepadAttackKey);

        bool keyUp =

            Input.GetKeyUp(attackKey) ||

            Input.GetKeyUp(gamepadAttackKey);

        if (keyDown && !isCharging)

        {

            isCharging = true;

            currentChargeTime = 0f;

            if (Anim != null)

                Anim.SetBool("isCharging", true);

        }

        if (isCharging && keyHeld)
        {
            currentChargeTime += Time.deltaTime;

            if (currentChargeTime >= mediumChargeThreshold)
                currentChargeStage = 1;

            if (currentChargeTime >= maxChargeTime)
                currentChargeStage = 2;

            if (currentChargeTime >= autoReleaseTime)
            {
                currentChargeTime = autoReleaseTime;
                ReleaseAttack();
                return;
            }
        }

        if (isCharging && keyUp)
            ReleaseAttack();
    }

    // miyata：P1・P2それぞれの向きに合わせて攻撃方向を取得
    private float GetFacingDirection()
    {
        if (controller != null && controller.visual != null)
        {
            bool facingRight = controller.visual.localScale.x > 0f;

            return player2
                ? (facingRight ? -1f : 1f)
                : (facingRight ? 1f : -1f);
        }

        return player2 ? -1f : 1f;
    }

    private bool IsWoodBoxInRange()

    {

        float direction = GetFacingDirection();

        Vector2 center = new Vector2(

            transform.position.x + direction * attackRangeX / 2f,

            transform.position.y

        );

        Collider2D[] hits = Physics2D.OverlapBoxAll(

            center,

            new Vector2(attackRangeX, attackRangeY * 2f),

            0f,

            LayerMask.GetMask("WoodBox")

        );

        foreach (Collider2D hit in hits)

        {

            if (hit.GetComponent<WoodBox>() != null)

                return true;

        }

        return false;

    }

    private bool IsTargetInRange()

    {

        if (IsWoodBoxInRange())

            return true;

        // 攻撃範囲内のゾンビを探す

        float direction = GetFacingDirection();

        Vector2 attackCenter = new Vector2(

            transform.position.x + direction * attackRangeX / 2f,

            transform.position.y

        );

        Collider2D[] zombieHits = Physics2D.OverlapBoxAll(

            attackCenter,

            new Vector2(attackRangeX, attackRangeY * 2f),

            0f

        );

        foreach (Collider2D hit in zombieHits)

        {

            ZombieKnockback zombie =

                hit.GetComponent<ZombieKnockback>();

            if (zombie == null)

                zombie = hit.GetComponentInParent<ZombieKnockback>();

            if (zombie != null)

                return true;

        }

        // 相手プレイヤーの判定

        if (enemy != null)

        {

            float dx =

                (enemy.position.x - transform.position.x) * direction;

            float dy = Mathf.Abs(

                enemy.position.y - transform.position.y

            );

            if (dx >= 0f && dx <= attackRangeX && dy <= attackRangeY)

                return true;

        }

        // 対象がいなければfalseを返す

        return false;

    }

    private void ReleaseAttack()

    {

        isCharging = false;
;
        // miyata：攻撃開始時のバットの種類を保存
        releasedWithMetalBat = hasMetalBat;
        // miyata：攻撃を離したら溜めエフェクトを消す
        StopChargeEffect();

        if (Anim != null)
            Anim.SetBool("isCharging", false);

        currentChargeStage = 0;

        // miyata：攻撃を離した瞬間の溜め段階を保存
        float releasedChargeTime = currentChargeTime;

        if (releasedChargeTime >= maxChargeTime)
            releasedChargeStage = 2;
        else if (releasedChargeTime >= mediumChargeThreshold)
            releasedChargeStage = 1;
        else
            releasedChargeStage = 0;

        currentChargeTime = 0f;



        float cooldownDuration;

        float powerX;

        float powerY;

        float hitStun;

        Sprite attackSprite;

        Sprite recoverySprite;

        AudioClip attackSound;

        float soundVolume = 1f;

        if (releasedChargeTime >= maxChargeTime)

        {

            cooldownDuration = chargedAttackCooldown;

            powerX = chargedPowerX;

            powerY = chargedPowerY;

            hitStun = chargedHitStun;

            attackSprite = chargedAttackSprite;

            recoverySprite = chargedRecoverySprite;

            attackSound = maxAttacksound;

            soundVolume = 10f;

        }

        else if (releasedChargeTime >= mediumChargeThreshold)

        {

            cooldownDuration = mediumAttackCooldown;

            powerX = mediumPowerX;

            powerY = mediumPowerY;

            hitStun = mediumHitStun;

            attackSprite = mediumAttackSprite;

            recoverySprite = mediumRecoverySprite;

            attackSound = mediumAttacksound;

            soundVolume = 10f;
        }

        else

        {

            cooldownDuration = normalAttackCooldown;

            powerX = normalPowerX;

            powerY = normalPowerY;

            hitStun = normalHitStun;

            attackSprite = normalAttackSprite;

            recoverySprite = normalRecoverySprite;

            attackSound = weakAttacksound;

            soundVolume = 5f;

        }
        bool hadMetalBatBeforeAttack = hasMetalBat;
        bool attackingWoodBox = IsWoodBoxInRange();
        if (!IsTargetInRange())
        {
            if (airAttacksound != null && audioSource != null)
                audioSource.PlayOneShot(airAttacksound);

            if (Anim != null)
                Anim.SetTrigger("attack");

            // miyata：空振り時は0.2秒だけ移動をロック
            StartCoroutine(AttackCooldown(0.2f));

            // miyata：空振り時のアニメーション硬直も0.2秒にする
            StartCoroutine(MissAttackRoutine());

            return;
        }
        // miyata：エフェクトはAnimation Eventの2枚目で再生するため、ここでは再生しない
        bool hit = ExecuteAttack(powerX, powerY, hitStun);

        if (!hit)
        {
            if (Anim != null)
                Anim.SetTrigger("attack");

            return;
        }
        if (hit && audioSource != null)
        {
            if (hadMetalBatBeforeAttack && !hasMetalBat)
            {
                if (metalBatBreakSound != null)
                    audioSource.PlayOneShot(metalBatBreakSound);
            }
            else if (attackingWoodBox)
            {
                if (attackSound != null)
                    audioSource.PlayOneShot(attackSound, soundVolume);
            }
            else if (hadMetalBatBeforeAttack)
            {
                if (metalBatSound != null)
                    audioSource.PlayOneShot(metalBatSound, soundVolume);
            }
            else
            {
                if (attackSound != null)
                    audioSource.PlayOneShot(attackSound, soundVolume);
            }
        }
        if (Anim != null)
            Anim.SetTrigger("attack");

        StartCoroutine(AttackCooldown(cooldownDuration));

        StartCoroutine(
            AttackAnimationRoutine(attackSprite, recoverySprite)
        );
    }

    // miyata：空振り時だけ0.2秒間攻撃・移動をロック
    private IEnumerator MissAttackRoutine()
    {
        isAttacking = true;

        yield return new WaitForSeconds(0.2f);

        isAttacking = false;
    }
    private IEnumerator AttackAnimationRoutine(

     Sprite attackSprite,

     Sprite recoverySprite)

    {

        isAttacking = true;

        yield return new WaitForSeconds(0.25f);

        isAttacking = false;

    }

    private bool ExecuteAttack(

        float power,

        float upPower,

        float hitStunDuration)

    {

        float finalPowerX = power;

        float finalPowerY = upPower;

        if (hasMetalBat)

        {

            finalPowerX *= metalPowerMultiplier;

            finalPowerY *= metalPowerMultiplier;

        }

        else if (hasBrokenBat)

        {

            // 壊れかけのバットの吹っ飛び率を適用

            finalPowerX *= brokenPowerMultiplier;

            finalPowerY *= brokenPowerMultiplier;

        }
        float playerDirection = GetFacingDirection();

        if (enemy != null)
        {
            float dx =
                (enemy.position.x - transform.position.x) * playerDirection;

            float dy = Mathf.Abs(
                enemy.position.y - transform.position.y
            );

            if (dx >= 0f && dx <= attackRangeX &&
                dy <= attackRangeY)
            {
                Controller enemyController =
                    enemy.GetComponent<Controller>();

                if (enemyController != null)
                {
                    AutoGuardItem guard =
                        enemy.GetComponent<AutoGuardItem>();

                    if (guard != null &&
                        guard.TryBlock(GetComponent<Controller>()))
                    {
                        Controller attackerController =
                            GetComponent<Controller>();

                        if (attackerController != null)
                            attackerController.ApplyItemStun(1.5f);

                        return false;
                    }

                    float directionX =
                        enemy.position.x > transform.position.x ? 1f : -1f;

                    enemyController.ReceiveKnockback(
                        directionX * finalPowerX,
                        finalPowerY,
                        hitStunDuration
                    );

                    OnSuccessfulHit();
                    return true;
                }
            }
        }

        float direction = GetFacingDirection();

        Vector2 attackCenter = new Vector2(
            transform.position.x + direction * attackRangeX / 2f,
            transform.position.y
        );

        Collider2D[] zombieHits = Physics2D.OverlapBoxAll(
            attackCenter,
            new Vector2(attackRangeX, attackRangeY * 2f),
            0f
        );

        ZombieKnockback nearestZombie = null;
        float nearestDistance = float.MaxValue;

        HashSet<ZombieKnockback> checkedZombies =
            new HashSet<ZombieKnockback>();

        foreach (Collider2D hit in zombieHits)
        {
            ZombieKnockback zombie =
                hit.GetComponent<ZombieKnockback>();

            if (zombie == null)
                zombie = hit.GetComponentInParent<ZombieKnockback>();

            if (zombie == null)
                continue;

            if (!checkedZombies.Add(zombie))
                continue;

            float dx =
                (zombie.transform.position.x - transform.position.x) * direction;

            float dy = Mathf.Abs(
                zombie.transform.position.y - transform.position.y
            );

            if (dx < 0f || dx > attackRangeX || dy > attackRangeY)
                continue;

            if (dx < nearestDistance)
            {
                nearestDistance = dx;
                nearestZombie = zombie;
            }
        }

        if (nearestZombie != null)
        {
            float directionX =
                nearestZombie.transform.position.x >= transform.position.x
                ? 1f : -1f;

            nearestZombie.GetKnockedBack(
                directionX * finalPowerX,
                finalPowerY,
                GetComponent<Controller>()
            );

            OnSuccessfulHit();
            return true;
        }

        if (enemy != null)
        {
            float dx =
                (enemy.position.x - transform.position.x) * direction;

            float dy = Mathf.Abs(
                enemy.position.y - transform.position.y
            );

            if (dx >= 0f && dx <= attackRangeX && dy <= attackRangeY)
            {
                Controller enemyController =
                    enemy.GetComponent<Controller>();

                if (enemyController == null)
                    return false;

                AutoGuardItem guard =
                    enemy.GetComponent<AutoGuardItem>();

                if (guard != null &&
                    guard.TryBlock(GetComponent<Controller>()))
                {
                    Controller attackerController =
                        GetComponent<Controller>();

                    if (attackerController != null)
                        attackerController.ApplyItemStun(1.5f);

                    return false;
                }

                float directionX =
                    enemy.position.x > transform.position.x ? 1f : -1f;

                enemyController.ReceiveKnockback(
                    directionX * finalPowerX,
                    finalPowerY,
                    hitStunDuration
                );

                OnSuccessfulHit();
                return true;
            }
        }

        float facingDirection = GetFacingDirection();

        Vector2 boxCenter = new Vector2(
            transform.position.x + facingDirection * attackRangeX / 2f,
            transform.position.y
        );

        Collider2D[] hits = Physics2D.OverlapBoxAll(
            boxCenter,
            new Vector2(attackRangeX, attackRangeY * 2f),
            0f,
            LayerMask.GetMask("WoodBox")
        );

        foreach (Collider2D hit in hits)
        {
            WoodBox box = hit.GetComponent<WoodBox>();

            if (box != null)
            {
                box.TakeDamage(1, this);
                return true;
            }
        }

        return false;
    }

    private void ResetVisual()

    {

        if (spriteRenderer != null && defaultSprite != null)

            spriteRenderer.sprite = defaultSprite;

    }

    private IEnumerator AttackCooldown(float duration)

    {

        isAttackCooldown = true;

        Controller myController = GetComponent<Controller>();

        if (myController != null)

            myController.isAttackLocked = true;

        yield return new WaitForSeconds(duration);

        if (myController != null)

            myController.isAttackLocked = false;

        isAttackCooldown = false;

    }

    // 木箱を壊したプレイヤーにランダムでアイテムを付与

    public void GetRandomItem()

    {

        // すでに何かアイテムを持っている場合は、新しいアイテムを取得しない

        AutoGuardItem currentGuard = GetComponent<AutoGuardItem>();

        Controller currentController = GetComponent<Controller>();

        // ★変更：hasBrokenBat のチェックを追加

        if (hasMetalBat ||

        hasBrokenBat ||

        (currentGuard != null && currentGuard.hasItem) ||

        (currentController != null && currentController.hasSpeedUpItem))

        {

            Debug.Log("すでにアイテムを持っているため、新しいアイテムは取得できません。");

            return;

        }

        // ★変更：0～4の5種類からランダム選択

        int itemNumber = Random.Range(0, 5);

        switch (itemNumber)

        {

            case 0:

                // 金属バット

                EquipMetalBat();

                Debug.Log("金属バットを入手！");

                break;

            case 1:

                // オートガード

                AutoGuardItem guard = GetComponent<AutoGuardItem>();

                if (guard != null)

                {

                    guard.hasItem = true;

                    if (guard.shieldObject != null)

                        guard.shieldObject.SetActive(true);

                    Debug.Log("オートガードを入手！");

                }

                else

                {

                    Debug.LogWarning("AutoGuardItemがプレイヤーに付いていません。");

                }

                break;

            case 2:

                // スピードアップ

                if (controller != null)

                {

                    controller.StartCoroutine(controller.SpeedUp());

                    Debug.Log("10秒間スピードが1.3倍になりました！");

                }

                break;

            case 3:

                // ★追加：壊れかけのバット

                EquipBrokenBat();

                Debug.Log("壊れかけのバットを入手してしまった！");

                break;


            case 4:

                // スピードダウン

                if (controller != null)

                {

                    controller.StartCoroutine(controller.SpeedDown());

                    Debug.Log("10秒間スピードが0.85倍になりました！");

                }

                break;
        }

    }


    // 木箱を壊したプレイヤーが金属バットを入手

    public void EquipMetalBat()

    {

        hasMetalBat = true;

        metalBatDurability = 3;

        if (metalBatObject != null)
        metalBatObject.SetActive(true);

        UpdateWoodBatVisual();
        Debug.Log("金属バットを入手！見た目を表示しました。");

    }


    private void BreakMetalBat()

    {

        hasMetalBat = false;

        metalBatDurability = 3;

        if (metalBatObject != null)

            metalBatObject.SetActive(false);

        if (batSpriteRenderer != null && woodenBatSprite != null)
        batSpriteRenderer.sprite = woodenBatSprite;

        UpdateWoodBatVisual();
    }

    // --- ★追加：壊れかけのバットの処理 ---

    public void EquipBrokenBat()

    {

        hasBrokenBat = true;

        brokenBatDurability = 3; // 3回で壊れる

        if (brokenBatObject != null)
        brokenBatObject.SetActive(true);

        UpdateWoodBatVisual();

        Debug.Log("壊れかけのバットを装備！見た目を表示しました。");

    }

    // 壊れかけのバットを消す処理
    private void BreakBrokenBat()
    {
        hasBrokenBat = false;

        brokenBatDurability = 1;

        if (brokenBatObject != null)
            brokenBatObject.SetActive(false);

        if (batSpriteRenderer != null && woodenBatSprite != null)
        batSpriteRenderer.sprite = woodenBatSprite;

        UpdateWoodBatVisual();
    }

    // --------------------------------------

    // 敵に攻撃が命中したときだけ耐久値を減らす

    public void OnSuccessfulHit()

    {

        // 金属バットの耐久減少

        if (hasMetalBat)

        {

            metalBatDurability--;

            Debug.Log("金属バット残り耐久：" + metalBatDurability);

            if (metalBatDurability <= 0)

                BreakMetalBat();

        }

        // ★追加：壊れかけのバットの耐久減少

        if (hasBrokenBat)

        {

            brokenBatDurability--;

            Debug.Log("壊れかけのバット残り耐久：" + brokenBatDurability);

            if (brokenBatDurability <= 0)

                BreakBrokenBat();

        }

    }
    // miyata：装備中のバットと溜め段階に応じて攻撃エフェクトを再生
    public void PlayBatAttackEffectFromAnimationEvent()
    {
        float direction = GetFacingDirection();

        ParticleSystem selectedEffect;

        // miyata：攻撃開始時に金属バットだった場合は金属用エフェクトを再生
        if (releasedWithMetalBat)
        {
            if (releasedChargeStage >= 2)
                selectedEffect = metalMaxAttackEffect;
            else if (releasedChargeStage >= 1)
                selectedEffect = metalMediumAttackEffect;
            else
                selectedEffect = metalNormalAttackEffect;
        }
        else
        {
            // miyata：通常バット用エフェクトを選択
            if (releasedChargeStage >= 2)
                selectedEffect = maxAttackEffect;
            else if (releasedChargeStage >= 1)
                selectedEffect = mediumAttackEffect;
            else
                selectedEffect = normalAttackEffect;
        }

        if (selectedEffect == null)
        {
            Debug.LogWarning("miyata：選択された攻撃エフェクトが設定されていません！");
            return;
        }

        // miyata：画像だけを左右反転
        Vector3 effectScale = selectedEffect.transform.localScale;
        effectScale.x = Mathf.Abs(effectScale.x) * direction;
        selectedEffect.transform.localScale = effectScale;

        // miyata：選択したエフェクトを再生
        selectedEffect.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        selectedEffect.Play(false);

        Debug.Log("miyata：攻撃エフェクト再生！");
    }

    // miyata：3枚目のAnimation Eventから全攻撃エフェクトを停止
    public void StopBatAttackEffectFromAnimationEvent()
    {
        // miyata：通常バット用エフェクトを停止
        if (normalAttackEffect != null)
            normalAttackEffect.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

        if (mediumAttackEffect != null)
            mediumAttackEffect.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

        if (maxAttackEffect != null)
            maxAttackEffect.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

        // miyata：金属バット用エフェクトも停止
        if (metalNormalAttackEffect != null)
            metalNormalAttackEffect.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

        if (metalMediumAttackEffect != null)
            metalMediumAttackEffect.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

        if (metalMaxAttackEffect != null)
            metalMaxAttackEffect.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

        Debug.Log("miyata：全攻撃エフェクト停止！");
    }

    // miyata：溜め段階に応じたエフェクトを再生
    private void UpdateChargeEffect()
    {
        if (!isCharging)
        {
            StopChargeEffect();
            return;
        }

        ParticleSystem targetEffect;

        if (currentChargeStage >= 2)
            targetEffect = maxChargeEffect;
        else if (currentChargeStage >= 1)
            targetEffect = mediumChargeEffect;
        else
            targetEffect = normalChargeEffect;

        if (targetEffect == null)
            return;

        if (activeChargeEffect == targetEffect &&
            targetEffect.isPlaying)
            return;

        StopChargeEffect();

        activeChargeEffect = targetEffect;
        activeChargeEffect.Play(true);
    }

    // miyata：すべての溜めエフェクトを停止
    private void StopChargeEffect()
    {
        if (normalChargeEffect != null)
            normalChargeEffect.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

        if (mediumChargeEffect != null)
            mediumChargeEffect.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

        if (maxChargeEffect != null)
            maxChargeEffect.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

        activeChargeEffect = null;
    }


    // 金属・壊れかけのバットを持っている間は、木のバットを隠す
    private void UpdateWoodBatVisual()
    {
        if (woodBatObject == null) return;

        bool hasOtherBat = hasMetalBat || hasBrokenBat;
        woodBatObject.SetActive(!hasOtherBat);
    }

    private Animator Anim

    {

        get

        {

            return controller != null

            ? controller.animator

            : null;

        }

    }

}




