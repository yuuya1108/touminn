using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

public class GoalSceneManager : MonoBehaviour
{
    [SerializeField] private float waitTime = 3.0f; // タイトルに戻るまでの秒数

    void Start()
    {
        StartCoroutine(BackToTitle());
    }

    private IEnumerator BackToTitle()
    {
        yield return new WaitForSeconds(waitTime);

        // 元のコードと同じく1番目のタイトル画面へ戻る
        SceneManager.LoadScene(0);
    }
}