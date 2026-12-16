using System.Collections;

using UnityEngine;

using UnityEngine.UI;

using UnityEngine.SceneManagement;

public class TutorialPages : MonoBehaviour

{

    [Header("説明画像")]

    public Image displayImage;

    public Sprite[] pages;

    [Header("ゲーム開始時のシーン名")]

    public string gameSceneName;

    [Header("決定音")]

    public AudioClip decideSound;

    [Header("フェード")]

    public CanvasGroup fadeGroup;

    public float fadeDuration = 0.5f;

    [Header("次のページへ進むボタン")]

    public KeyCode nextPageKey = KeyCode.JoystickButton0;

    private AudioSource audioSource;

    private int currentPage = 0;

    private bool isTransitioning = false;

    void Start()

    {

        audioSource = GetComponent<AudioSource>();

        if (fadeGroup != null)

        {

            fadeGroup.alpha = 0f;

        }

        ShowPage();

    }

    void Update()

    {

        if (isTransitioning) return;

        if (Input.GetKeyDown(nextPageKey) ||

            Input.GetKeyDown(KeyCode.Return))

        {

            NextPage();

        }

    }

    void NextPage()

    {

        if (pages == null || pages.Length == 0) return;

        // 決定音を再生

        if (decideSound != null && audioSource != null)

        {

            audioSource.PlayOneShot(decideSound,8f);

        }

        currentPage++;

        // 最後のページを超えたらゲーム開始

        if (currentPage >= pages.Length)

        {

            StartCoroutine(StartGameRoutine());

            return;

        }

        ShowPage();

    }

    void ShowPage()

    {

        if (displayImage != null &&

            pages != null &&

            currentPage < pages.Length)

        {

            displayImage.sprite = pages[currentPage];

        }

    }

    IEnumerator StartGameRoutine()

    {

        isTransitioning = true;

        yield return FadeToBlack();

        SceneManager.LoadScene(gameSceneName);

    }

    IEnumerator FadeToBlack()

    {

        if (fadeGroup == null)

            yield break;

        float time = 0f;

        while (time < fadeDuration)

        {

            time += Time.unscaledDeltaTime;

            fadeGroup.alpha = Mathf.Clamp01(time / fadeDuration);

            yield return null;

        }

        fadeGroup.alpha = 1f;

    }

}
