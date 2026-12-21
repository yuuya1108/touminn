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
    // miyata：溜め完了サウンド
    [Header("溜め完了サウンド")]
    // miyata：溜め完了音専用AudioSource
    private AudioSource chargeAudioSource;
    public AudioClip mediumChargeCompleteSound;
    public AudioClip maxChargeCompleteSound;
    [Header("金属バット")]

    public bool hasMetalBat = false;

    public int metalBatDurability = 3;

    public float metalPowerMultiplier = 1.5f;

    [Header("金属バットの見た目")]

    public GameObject metalBatObject;

    [Header("木のバットの見た目")]

    public GameObject woodBatObject;

    [Header("壊れかけのバット")]

    public bool hasBrokenBat = false;

    public int brokenBatDurability = 3;          // 3回当てたら壊れる

    public float brokenPowerMultiplier = 0.5f;   // 威力は通常の0.5倍

    [Header("壊れかけのバットの見た目")]

    public GameObject brokenBatObject;

    public Controller controller;

    public AutoGuardItem shield;

    // 溜めエフェクト用の Animator(Nomal / Weak / Mid / Max のステートを持つもの)

    // Parameters: isCharging(Bool) と chargeStage(Int)

    [Header("溜めエフェクト")]

    public Animator chargeEffectAnimator;

    // miyata：バット攻撃エフェクト

    [Header("バット攻撃エフェクト")]

    public ParticleSystem normalAttackEffect;

    public ParticleSystem mediumAttackEffect;

    public ParticleSystem maxAttackEffect;

    [Header("金属バット攻撃エフェクト")]

    public ParticleSystem metalNormalAttackEffect;

    public ParticleSystem metalMediumAttackEffect;

    public ParticleSystem metalMaxAttackEffect;

    // 攻撃開始時に金属バットだったか

    private bool releasedWithMetalBat = false;

    // 溜め段階(0=弱 1=中 2=強)

    private int currentChargeStage = 0;

    // 攻撃を離した瞬間の溜め段階

    private int releasedChargeStage = 0;

    private void Start()

    {

        controller = GetComponent<Controller>();

        shield = GetComponent<AutoGuardItem>();

        audioSource = GetComponent<AudioSource>();
        // miyata：溜め完了音専用AudioSourceを作成
        chargeAudioSource = gameObject.AddComponent<AudioSource>();
        chargeAudioSource.playOnAwake = false;
        chargeAudioSource.loop = false;
        chargeAudioSource.volume = 1f;
        chargeAudioSource.spatialBlend = 0f;
        // 最初は金属バットを非表示にする

        if (metalBatObject != null)

            metalBatObject.SetActive(false);

        // 溜めエフェクトの Animator が設定されていないと動かないので警告する

        if (chargeEffectAnimator == null)

            Debug.LogWarning(gameObject.name + "：Charge Effect Animator が空です。溜めエフェクトは動きません。");

        else if (chargeEffectAnimator.runtimeAnimatorController == null)

            Debug.LogWarning(gameObject.name + "：Charge Effect Animator に Controller が入っていません。");

    }

    private void Update()

    {

        if (controller == null)

            return;

        // 死亡中・復活中は溜め状態を解除する

        if (controller.isDead || controller.isRespawning)

        {

            isCharging = false;

            currentChargeTime = 0f;

            currentChargeStage = 0;

            if (Anim != null)

                Anim.SetBool("isCharging", false);

            SetChargeEffectAnimator(false, 0);

        }

        if (isAttackCooldown || isAttacking)

            return;

        // 死ぬとアイテム削除

        if (controller.isDead)

        {

            BreakMetalBat();

            BreakBrokenBat();

            if (shield != null)

            {

                shield.hasItem = false;

                if (shield.shieldObject != null)

                    shield.shieldObject.SetActive(false);

            }

        }

        if (controller.isItemStunned || controller.isDead || controller.isRespawning)

            return;

        KeyCode attackKey = player2 ? KeyCode.DownArrow : KeyCode.S;

        KeyCode gamepadAttackKey = player2

            ? KeyCode.Joystick2Button5

            : KeyCode.Joystick1Button5;

        bool keyDown = Input.GetKeyDown(attackKey) || Input.GetKeyDown(gamepadAttackKey);

        bool keyHeld = Input.GetKey(attackKey) || Input.GetKey(gamepadAttackKey);

        bool keyUp = Input.GetKeyUp(attackKey) || Input.GetKeyUp(gamepadAttackKey);

        // 溜め開始

        if (keyDown && !isCharging)

        {

            isCharging = true;

            currentChargeTime = 0f;

            if (Anim != null)

                Anim.SetBool("isCharging", true);

            SetChargeEffectAnimator(true, 0);

        }

        if (isCharging && keyHeld)
        {
            currentChargeTime += Time.deltaTime;

            // miyata：中溜め完了時に1回だけ音とアニメーションを切り替える
            if (currentChargeTime >= mediumChargeThreshold &&
                currentChargeStage == 0)
            {
                currentChargeStage = 1;

                if (mediumChargeCompleteSound != null &&
                    chargeAudioSource != null)
                {
                    chargeAudioSource.PlayOneShot(mediumChargeCompleteSound);
                }

                SetChargeEffectAnimator(true, 1);
            }

            // miyata：強溜め完了時に1回だけ音とアニメーションを切り替える
            if (currentChargeTime >= maxChargeTime &&
                currentChargeStage == 1)
            {
                currentChargeStage = 2;

                if (maxChargeCompleteSound != null &&
                    chargeAudioSource != null)
                {
                    chargeAudioSource.PlayOneShot(maxChargeCompleteSound);
                }

                SetChargeEffectAnimator(true, 2);
            }

            // miyata：6秒で自動攻撃
            if (currentChargeTime >= autoReleaseTime)
            {
                currentChargeTime = autoReleaseTime;
                ReleaseAttack();
                return;
            }
        }

    }

    // P1・P2それぞれの向きに合わせて攻撃方向を取得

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

        float direction = GetFacingDirection();

        // 攻撃範囲内のゾンビ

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

            ZombieKnockback zombie = hit.GetComponent<ZombieKnockback>();

            if (zombie == null)

                zombie = hit.GetComponentInParent<ZombieKnockback>();

            if (zombie != null)

                return true;

        }

        // 相手プレイヤー

        if (enemy != null)

        {

            float dx = (enemy.position.x - transform.position.x) * direction;

            float dy = Mathf.Abs(enemy.position.y - transform.position.y);

            if (dx >= 0f && dx <= attackRangeX && dy <= attackRangeY)

                return true;

        }

        return false;

    }

    private void ReleaseAttack()

    {

        isCharging = false;

        // 攻撃開始時のバットの種類を保存

        releasedWithMetalBat = hasMetalBat;

        // 溜めエフェクトを消す

        SetChargeEffectAnimator(false, 0);

        if (Anim != null)

            Anim.SetBool("isCharging", false);

        currentChargeStage = 0;

        // 攻撃を離した瞬間の溜め段階を保存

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

        AudioClip attackSound;

        float soundVolume;

        if (releasedChargeTime >= maxChargeTime)

        {

            cooldownDuration = chargedAttackCooldown;

            powerX = chargedPowerX;

            powerY = chargedPowerY;

            hitStun = chargedHitStun;

            attackSound = maxAttacksound;

            soundVolume = 10f;

        }

        else if (releasedChargeTime >= mediumChargeThreshold)

        {

            cooldownDuration = mediumAttackCooldown;

            powerX = mediumPowerX;

            powerY = mediumPowerY;

            hitStun = mediumHitStun;

            attackSound = mediumAttacksound;

            soundVolume = 10f;

        }

        else

        {

            cooldownDuration = normalAttackCooldown;

            powerX = normalPowerX;

            powerY = normalPowerY;

            hitStun = normalHitStun;

            attackSound = weakAttacksound;

            soundVolume = 5f;

        }

        bool hadMetalBatBeforeAttack = hasMetalBat;

        bool attackingWoodBox = IsWoodBoxInRange();

        // 空振り

        if (!IsTargetInRange())

        {

            if (airAttacksound != null && audioSource != null)

                audioSource.PlayOneShot(airAttacksound);

            if (Anim != null)

                Anim.SetTrigger("attack");

            // 空振り時は0.2秒だけ移動と攻撃をロック

            StartCoroutine(AttackCooldown(0.2f));

            StartCoroutine(MissAttackRoutine());

            return;

        }

        // エフェクトは Animation Event で再生するため、ここでは再生しない

        bool hit = ExecuteAttack(powerX, powerY, hitStun);

        if (!hit)

        {

            if (Anim != null)

                Anim.SetTrigger("attack");

            return;

        }

        if (audioSource != null)

        {

            if (hadMetalBatBeforeAttack && !hasMetalBat)

            {

                // 金属バットが壊れた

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

        StartCoroutine(AttackAnimationRoutine());

    }

    // 空振り時だけ0.2秒間ロック

    private IEnumerator MissAttackRoutine()

    {

        isAttacking = true;

        yield return new WaitForSeconds(0.2f);

        isAttacking = false;

    }

    private IEnumerator AttackAnimationRoutine()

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

            finalPowerX *= brokenPowerMultiplier;

            finalPowerY *= brokenPowerMultiplier;

        }

        float direction = GetFacingDirection();

        // ① 相手プレイヤーへの攻撃

        if (enemy != null)

        {

            float dx = (enemy.position.x - transform.position.x) * direction;

            float dy = Mathf.Abs(enemy.position.y - transform.position.y);

            if (dx >= 0f && dx <= attackRangeX && dy <= attackRangeY)

            {

                Controller enemyController = enemy.GetComponent<Controller>();

                if (enemyController != null)

                {

                    // シールドで防がれたら、攻撃側が硬直する

                    AutoGuardItem guard = enemy.GetComponent<AutoGuardItem>();

                    if (guard != null && guard.TryBlock(controller))

                    {

                        if (controller != null)

                            controller.ApplyItemStun(1.5f);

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

        // ② ゾンビへの攻撃(いちばん近い1体)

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

        HashSet<ZombieKnockback> checkedZombies = new HashSet<ZombieKnockback>();

        foreach (Collider2D hit in zombieHits)

        {

            ZombieKnockback zombie = hit.GetComponent<ZombieKnockback>();

            if (zombie == null)

                zombie = hit.GetComponentInParent<ZombieKnockback>();

            if (zombie == null)

                continue;

            if (!checkedZombies.Add(zombie))

                continue;

            float dx = (zombie.transform.position.x - transform.position.x) * direction;

            float dy = Mathf.Abs(zombie.transform.position.y - transform.position.y);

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

                controller

            );

            OnSuccessfulHit();

            return true;

        }

        // ③ 木箱への攻撃

        Collider2D[] boxHits = Physics2D.OverlapBoxAll(

            attackCenter,

            new Vector2(attackRangeX, attackRangeY * 2f),

            0f,

            LayerMask.GetMask("WoodBox")

        );

        foreach (Collider2D hit in boxHits)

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

    private IEnumerator AttackCooldown(float duration)

    {

        isAttackCooldown = true;

        if (controller != null)

            controller.isAttackLocked = true;

        yield return new WaitForSeconds(duration);

        if (controller != null)

            controller.isAttackLocked = false;

        isAttackCooldown = false;

    }

    // 木箱を壊したプレイヤーにランダムでアイテムを付与

    public void GetRandomItem()

    {

        AutoGuardItem currentGuard = GetComponent<AutoGuardItem>();

        Controller currentController = GetComponent<Controller>();

        // すでに何かアイテムを持っている場合は、新しいアイテムを取得しない
        if (hasMetalBat ||
            hasBrokenBat ||
            (currentGuard != null && currentGuard.hasItem) ||
            (currentController != null && currentController.hasSpeedUpItem) ||
            (currentController != null && currentController.hasSpeedDownItem))
        {
            return;
        }

        // 0～4の5種類からランダム選択

        int itemNumber = Random.Range(0, 5);

        switch (itemNumber)

        {

            case 0:

                // 金属バット

                EquipMetalBat();

                break;

            case 1:

                // オートガード

                AutoGuardItem guard = GetComponent<AutoGuardItem>();

                if (guard != null)

                {

                    guard.hasItem = true;

                    if (guard.shieldObject != null)

                        guard.shieldObject.SetActive(true);

                }

                else

                {

                    Debug.LogWarning("AutoGuardItemがプレイヤーに付いていません。");

                }

                break;

            case 2:

                // スピードアップ

                if (controller != null)

                    controller.StartCoroutine(controller.SpeedUp());

                break;

            case 3:

                // 壊れかけのバット

                EquipBrokenBat();

                break;

            case 4:

                // スピードダウン

                if (controller != null)

                    controller.StartCoroutine(controller.SpeedDown());

                break;

        }

    }

    // 金属バットを入手

    public void EquipMetalBat()

    {

        hasMetalBat = true;

        metalBatDurability = 3;

        if (metalBatObject != null)

            metalBatObject.SetActive(true);

        UpdateWoodBatVisual();

    }

    private void BreakMetalBat()

    {

        hasMetalBat = false;

        metalBatDurability = 3;

        if (metalBatObject != null)

            metalBatObject.SetActive(false);

        UpdateWoodBatVisual();

    }

    // 壊れかけのバットを入手

    public void EquipBrokenBat()

    {

        hasBrokenBat = true;

        brokenBatDurability = 3;

        if (brokenBatObject != null)

            brokenBatObject.SetActive(true);

        UpdateWoodBatVisual();

    }

    private void BreakBrokenBat()

    {

        hasBrokenBat = false;

        brokenBatDurability = 1;

        if (brokenBatObject != null)

            brokenBatObject.SetActive(false);

        UpdateWoodBatVisual();

    }

    // 攻撃が命中したときだけ耐久値を減らす

    public void OnSuccessfulHit()

    {

        if (hasMetalBat)

        {

            metalBatDurability--;

            if (metalBatDurability <= 0)

                BreakMetalBat();

        }

        if (hasBrokenBat)

        {

            brokenBatDurability--;

            if (brokenBatDurability <= 0)

                BreakBrokenBat();

        }

    }

    // 装備中のバットと溜め段階に応じて攻撃エフェクトを再生(Animation Event から呼ぶ)

    public void PlayBatAttackEffectFromAnimationEvent()

    {

        float direction = GetFacingDirection();

        ParticleSystem selectedEffect;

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

        // 画像だけを左右反転

        Vector3 effectScale = selectedEffect.transform.localScale;

        effectScale.x = Mathf.Abs(effectScale.x) * direction;

        selectedEffect.transform.localScale = effectScale;

        selectedEffect.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

        selectedEffect.Play(false);

    }

    // 3枚目の Animation Event から全攻撃エフェクトを停止

    public void StopBatAttackEffectFromAnimationEvent()

    {

        StopEffect(normalAttackEffect);

        StopEffect(mediumAttackEffect);

        StopEffect(maxAttackEffect);

        StopEffect(metalNormalAttackEffect);

        StopEffect(metalMediumAttackEffect);

        StopEffect(metalMaxAttackEffect);

    }

    private void StopEffect(ParticleSystem effect)

    {

        if (effect != null)

            effect.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

    }

    // 溜めエフェクト用 Animator に、溜め中かどうかと段階を伝える

    private void SetChargeEffectAnimator(bool charging, int stage)

    {

        if (chargeEffectAnimator == null)

            return;

        chargeEffectAnimator.SetBool("isCharging", charging);

        chargeEffectAnimator.SetInteger("chargeStage", stage);

    }

    // 金属・壊れかけのバットを持っている間は、木のバットを隠す

    private void UpdateWoodBatVisual()

    {

        if (woodBatObject == null)

            return;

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
