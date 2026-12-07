using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

public class GoalTrigger : MonoBehaviour
{
    [SerializeField] private float waitTime = 3.0f; // 待機する秒数
    private bool isGoal = false; // 二重判定の防止用

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (!isGoal && other.CompareTag("Player"))
        {
            isGoal = true;
            StartCoroutine(BackToTitle());
        }
    }

    private IEnumerator BackToTitle()
    {
        // 指定した秒数だけ待つ
        yield return new WaitForSeconds(waitTime);

        // ビルド設定の1番目（タイトル画面）へ戻る
        SceneManager.LoadScene(0);
    }
}
