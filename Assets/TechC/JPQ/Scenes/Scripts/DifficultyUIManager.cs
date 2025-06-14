using UnityEngine;
using TMPro;
using UnityEngine.UI;
using System.Collections;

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
    }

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

        Debug.Log($"SetInfo called. timeText: {timeText},QuestionCountText:{questionCountText}");
    }

    private void PrepareStart(string difficulty, Vector3 camPos)
    {
        selectedDifficulty = difficulty;
        targetCamPos = camPos;
        confirmPanel.SetActive(true);
    }

    public void OnConfirmStart()
    {
        confirmPanel.SetActive(false);
        //difficultyPanel.SetActive(false);
        StartCoroutine(StartGameSequence());
    }

    public void OnCancelStart()
    {
        confirmPanel.SetActive(false);
        currentlySelectedDifficulty = "";
         
    }

    public void OnBackButtonPressed()
    {
        if (confirmPanel.activeSelf)
        {
            confirmPanel.SetActive(false);
            currentlySelectedDifficulty = "";
        }
    }

    private void OnDifficultySelected(string difficulty)
    {
        //二度目の同じ選択でConfirmに進む
        if (difficulty == currentlySelectedDifficulty)
        {
            PrepareStart(difficulty, targetCamPos);
        }
        else
        {
            //一回目の選択：情報更新＋説明表示  
            currentlySelectedDifficulty = difficulty;

            //ゲームモードごとに難易度設定を分岐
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

            Debug.Log($"難易度「{difficulty}」が選択されました（確認はもう一度クリック）");
        }
    }

    //モード別の難易度ごとの設定を一括管理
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
        // TODO: 難易度に応じたゲーム開始処理
    }
}
