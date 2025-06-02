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
    private string currentGameMode = "classic";
    private Vector3 targetCamPos;

    void Start()
    {
        difficultyPanel.SetActive(true);
        confirmPanel.SetActive(false);
        countdownText.gameObject.SetActive(false);

        timeText.gameObject.SetActive(false);
        questionCountText.text = "<size=28>難易度を選択してください</size>";
    }

    public void SetGameMode(string modeName)
    {
        currentGameMode = modeName;
        Debug.Log("ゲームモード設定：" + currentGameMode);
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

    private void PrepareStart(string difficulty)
    {
        selectedDifficulty = difficulty;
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
        StartCoroutine(StartGameSequence());
    }

    private void OnDifficultySelected(string difficulty)
    {
        //二度目の同じ選択でConfirmに進む
        if (difficulty == currentlySelectedDifficulty)
        {
            PrepareStart(difficulty);
        }
        else
        {
            //一回目の選択：情報更新＋説明表示  
            currentlySelectedDifficulty = difficulty;

            switch (difficulty)
            {
                case "Easy":
                    SetInfo(5, 0);
                    targetCamPos = easyCamPos;
                    break;
                case "Normal":
                    SetInfo(10, 60);
                    targetCamPos = normalCamPos;
                    break;
                case "Hard":
                    SetInfo(15, 40);
                    targetCamPos = hardCamPos;
                    break;
            }

            Debug.Log($"難易度「{difficulty}」が選択されました（確認はもう一度クリック）");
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
