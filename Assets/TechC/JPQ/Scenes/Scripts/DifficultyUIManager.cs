using UnityEngine;
using TMPro;
using UnityEngine.UI;
using System.Collections;
using UnityEngine.SceneManagement;

public class DifficultyUIManager : MonoBehaviour
{
    [Header("UI")]
    public TMP_Text timeText;
    public TMP_Text questionCountText;
    public GameObject difficultyPanel;
    public GameObject confirmPanel;
    public TMP_Text countdownText;

    [Header("カメラ")]
    public Camera mainCamera;
    public Vector3 easyCamPos;
    public Vector3 normalCamPos;
    public Vector3 hardCamPos;

    private string selectedDifficulty = "";
    private string currentlySelectedDifficulty = "";
    private string currentGameMode = "";
    private Vector3 targetCamPos;

    void Start()
    {
        difficultyPanel.SetActive(true);
        confirmPanel.SetActive(false);
        countdownText.gameObject.SetActive(false);

        timeText.gameObject.SetActive(false);
        questionCountText.text = "<size=28>難易度を選択してください</size>";

        // 初期化時に状態リセットを明確に
        selectedDifficulty = "";
        currentlySelectedDifficulty = "";
    }

    // ゲームモード名を外部からセット（GameModeUIManagerなどから呼ばれる）
    public void SetGameMode(string mode)
    {
        currentGameMode = mode;
        Debug.Log("ゲームモードが設定されました：" + currentGameMode);
    }
    
    public void OnEasySelected()
    {
        OnDifficultySelected("Easy");
    }

    public void OnNormalSelected()
    {
        OnDifficultySelected("Normal");
    }

    public void OnHardSelected()
    {
        OnDifficultySelected("Hard");
    }

    private void SetInfo(int questionCount, int secondsPerQuestion)
    {
        int totalSeconds = questionCount * secondsPerQuestion;

        string timeDisplay = (secondsPerQuestion == 0)
            ? "なし"
            : $"全{totalSeconds / 60}分";

        timeText.text = $"制限時間：{timeDisplay}";
        timeText.gameObject.SetActive(true);

        questionCountText.text = $"問題数   ：全{questionCount}問";

        Debug.Log($"SetInfo called. timeText: {timeText}, QuestionCountText: {questionCountText}");
    }

    private void PrepareStart(string difficulty, Vector3 camPos)
    {
        selectedDifficulty = difficulty;
        targetCamPos = camPos;
        confirmPanel.SetActive(true);
    }

    // 「はい」ボタン押下時の処理
    public void OnConfirmStart()
    {
        confirmPanel.SetActive(false);
        StartCoroutine(StartGameSequence());
    }

    // 「いいえ」ボタン押下時の処理
    public void OnCancelStart()
    {
        confirmPanel.SetActive(false);
        // 難易度選択状態をリセット
        currentlySelectedDifficulty = "";
        selectedDifficulty = "";
    }

    // 確認パネル表示中に戻るボタン押下時
    public void OnBackButtonPressed()
    {
        if (confirmPanel.activeSelf)
        {
            confirmPanel.SetActive(false);
            // 状態リセット
            currentlySelectedDifficulty = "";
            selectedDifficulty = "";
        }
    }

    private void OnDifficultySelected(string difficulty)
    {
        // 二回目の同じ難易度選択で確認パネルを表示
        if (difficulty == currentlySelectedDifficulty)
        {
            PrepareStart(difficulty, targetCamPos);
        }
        else
        {
            // 初回選択時は情報表示を更新し、確認パネルは出さない
            currentlySelectedDifficulty = difficulty;

            // ゲームモードごとに難易度別の問題数・制限時間を設定
            switch (currentGameMode)
            {
                case "文章の精査術":
                    ApplySettingsForMode(difficulty, 5, 0, 10, 60, 15, 45);
                    break;
                case "書き順判断":
                    ApplySettingsForMode(difficulty, 6, 0, 10, 60, 15, 45);
                    break;
                case "実在漢字問題":
                    ApplySettingsForMode(difficulty, 7, 0, 10, 60, 15, 45);
                    break;
                default:
                    Debug.LogWarning("未対応のゲームモード:" + currentGameMode);
                    break;
            }

            Debug.Log($"難易度「{difficulty}」が選択されました（もう一度クリックで開始確認）");
        }
    }

    // モード別、難易度別の問題数・制限時間のセット
    private void ApplySettingsForMode(string difficulty, int easyQ, int easyT, int normalQ, int normalT, int hardQ, int hardT)
    {
        switch (difficulty)
        {
            case "Easy":
                SetInfo(easyQ, easyT);
                targetCamPos = easyCamPos;
                break;
            case "Normal":
                SetInfo(normalQ, normalT);
                targetCamPos = normalCamPos;
                break;
            case "Hard":
                SetInfo(hardQ, hardT);
                targetCamPos = hardCamPos;
                break;
        }
    }

    // ゲーム開始時のカウントダウンとカメラ移動
    private IEnumerator StartGameSequence()
    {
        // カメラ移動
        mainCamera.transform.position = targetCamPos;

        // カウントダウン表示
        countdownText.gameObject.SetActive(true);
        string[] countStrings = { "1", "2", "3", "はじめ！" };

        foreach (string count in countStrings)
        {
            countdownText.text = count;
            yield return new WaitForSeconds(1f);
        }

        countdownText.gameObject.SetActive(false);

        difficultyPanel.SetActive(false);

        Debug.Log($"難易度「{selectedDifficulty}」でテスト開始！");

        // 難易度とゲームモードに応じてシーン遷移
        LoadGameScene();
    }

    // シーン遷移処理（ゲームモード＋難易度で読み込むシーン決定）
    private void LoadGameScene()
    {
        string sceneName = "KanjiVG Test";

        if (!string.IsNullOrEmpty(currentGameMode) && !string.IsNullOrEmpty(selectedDifficulty))
        {
            // 例: 「書き順判断」→「書き順判断_Normal」 などに対応
            sceneName = currentGameMode + "_" + selectedDifficulty;

            Debug.Log("シーン遷移： + KanjiVG Test");

            // 実際のシーン名に合わせて変更してください
            SceneManager.LoadScene("KanjiVG Test");
        }
        else
        {
            Debug.LogError("ゲームモードか難易度が未設定のため、シーン遷移できません。");
        }
    }
}
