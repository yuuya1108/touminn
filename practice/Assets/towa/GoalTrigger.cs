using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;
#if UNITY_EDITOR
using UnityEditor;
#endif

public class GoalTrigger : MonoBehaviour
{
    [SerializeField] private float waitTime = 3.0f; // ゴール演出を待つ秒数
    [SerializeField] private GameObject targetPlayer; // このゴールに反応するプレイヤー

#if UNITY_EDITOR
    [SerializeField] private SceneAsset goalScene; // Inspectorでドラッグ＆ドロップするシーン
#endif
    [SerializeField, HideInInspector] private string goalSceneName = ""; // 実行時に読み込むシーン名

    private static bool isGoal = false; // 両方のゴールで二重判定を防止

#if UNITY_EDITOR
    private void OnValidate()
    {
        goalSceneName = goalScene != null ? goalScene.name : "";
    }
#endif

    private void Awake()
    {
        // シーン開始時にリセット（再プレイ時にも動くようにするため）
        isGoal = false;
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (isGoal || !other.CompareTag("Player")) return;

        Transform hitTransform = other.transform;
        bool isTarget = targetPlayer == null
            || hitTransform == targetPlayer.transform
            || hitTransform.IsChildOf(targetPlayer.transform);

        if (isTarget && !string.IsNullOrEmpty(goalSceneName))
        {
            isGoal = true;
            StartCoroutine(GoToGoalScene());
        }
    }

    private IEnumerator GoToGoalScene()
    {
        yield return new WaitForSeconds(waitTime);
        SceneManager.LoadScene(goalSceneName);
    }
}

