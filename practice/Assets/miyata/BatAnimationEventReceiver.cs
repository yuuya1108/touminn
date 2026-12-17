using UnityEngine;

public class BatAnimationEventReceiver : MonoBehaviour
{
    private bat batScript;

    private void Awake()
    {
        // miyata：親オブジェクトからbatを取得
        batScript = GetComponentInParent<bat>();
    }

    // miyata：2枚目で攻撃エフェクトを再生
    public void PlayBatAttackEffectFromAnimationEvent()
    {
        if (batScript != null)
            batScript.PlayBatAttackEffectFromAnimationEvent();
    }

    // miyata：3枚目で攻撃エフェクトを停止
    public void StopBatAttackEffectFromAnimationEvent()
    {
        if (batScript != null)
            batScript.StopBatAttackEffectFromAnimationEvent();
    }
}