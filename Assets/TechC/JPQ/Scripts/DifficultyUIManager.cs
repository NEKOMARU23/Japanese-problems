using UnityEngine;
using TMPro;                     // TextMeshPro を使うために必要
using UnityEngine.UI;            // Unity UI を扱うために必要
using System.Collections;
using UnityEngine.SceneManagement; // シーン遷移をするために必要

// 難易度選択の UI を管理するクラス
public class DifficultyUIManager : MonoBehaviour
{
    [Header("UI")] // Inspector 上でグループ化されて見やすくなる
    [SerializeField] public TMP_Text timeText;            // 制限時間を表示するテキスト
    [SerializeField] public TMP_Text questionCountText;   // 問題数を表示するテキスト
    [SerializeField] public GameObject difficultyPanel;   // 難易度選択画面のパネル
    [SerializeField] public GameObject confirmPanel;      // 「開始しますか？」の確認パネル
    [SerializeField] public TMP_Text countdownText;       // ゲーム開始前のカウントダウン表示

    [Header("カメラ")] 
    [SerializeField] public Camera mainCamera;            // メインカメラ
    [SerializeField] public Vector3 easyCamPos;           // Easy 選択時のカメラ位置
    [SerializeField] public Vector3 normalCamPos;         // Normal 選択時のカメラ位置
    [SerializeField] Vector3 hardCamPos;           // Hard 選択時のカメラ位置

    private string selectedDifficulty = "";          // 実際に選んだ難易度（確定したもの）
    private string currentlySelectedDifficulty = ""; // 今クリックした難易度（一時的）
    private string currentGameMode = "";             // 現在選択中のゲームモード
    private Vector3 targetCamPos;                    // カメラを移動する目標位置

    void Start()
    {
        // 初期状態を設定する
        difficultyPanel.SetActive(true);   // 難易度パネルを表示
        confirmPanel.SetActive(false);     // 確認パネルを非表示
        countdownText.gameObject.SetActive(false); // カウントダウンは非表示

        timeText.gameObject.SetActive(false); // 制限時間は最初は非表示
        questionCountText.text = "<size=28>難易度を選択してください</size>";

        // 状態をリセットしておく
        selectedDifficulty = "";
        currentlySelectedDifficulty = "";
    }

    // 外部（ゲームモードUIなど）からゲームモードを設定する
    public void SetGameMode(string mode)
    {
        currentGameMode = mode;
        Debug.Log("ゲームモードが設定されました：" + currentGameMode);
    }
    
    // ボタンから呼ばれる難易度選択処理
    public void OnEasySelected() { OnDifficultySelected("Easy"); }
    public void OnNormalSelected() { OnDifficultySelected("Normal"); }
    public void OnHardSelected() { OnDifficultySelected("Hard"); }

    // 問題数と制限時間をUIに表示する
    private void SetInfo(int questionCount, int secondsPerQuestion)
    {
        int totalSeconds = questionCount * secondsPerQuestion;

        // 制限時間が0なら「なし」と表示
        string timeDisplay = (secondsPerQuestion == 0)
            ? "なし"
            : $"全{totalSeconds / 60}分";

        timeText.text = $"制限時間：{timeDisplay}";
        timeText.gameObject.SetActive(true);

        questionCountText.text = $"問題数   ：全{questionCount}問";

        Debug.Log($"SetInfo called. timeText: {timeText}, QuestionCountText: {questionCountText}");
    }

    // 難易度を選択 → ゲーム開始確認画面へ
    private void PrepareStart(string difficulty, Vector3 camPos)
    {
        selectedDifficulty = difficulty; // 確定難易度を保存
        targetCamPos = camPos;           // カメラ移動先を保存
        confirmPanel.SetActive(true);    // 確認パネルを表示
    }

    // 「はい」ボタン押下時 → ゲーム開始処理
    public void OnConfirmStart()
    {
        confirmPanel.SetActive(false);
        StartCoroutine(StartGameSequence()); // コルーチンでカウントダウン処理
    }

    // 「いいえ」ボタン押下時 → 選択をキャンセル
    public void OnCancelStart()
    {
        confirmPanel.SetActive(false);
        currentlySelectedDifficulty = "";
        selectedDifficulty = "";
    }

    // 戻るボタン → 確認パネルを閉じる
    public void OnBackButtonPressed()
    {
        if (confirmPanel.activeSelf)
        {
            confirmPanel.SetActive(false);
            currentlySelectedDifficulty = "";
            selectedDifficulty = "";
        }
    }

    // 難易度ボタンが押されたときの処理
    private void OnDifficultySelected(string difficulty)
    {
        // 同じ難易度を2回押したら「開始確認」を出す
        if (difficulty == currentlySelectedDifficulty)
        {
            PrepareStart(difficulty, targetCamPos);
        }
        else
        {
            // 初回クリック時は情報だけ更新
            currentlySelectedDifficulty = difficulty;

            // ゲームモードごとに出題数と制限時間を設定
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

    // 難易度ごとに「問題数」と「制限時間」を反映する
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

    // ゲーム開始時の演出（カメラ移動とカウントダウン）
    private IEnumerator StartGameSequence()
    {
        // カメラを移動
        mainCamera.transform.position = targetCamPos;

        // カウントダウンを表示
        countdownText.gameObject.SetActive(true);
        string[] countStrings = { "1", "2", "3", "はじめ！" };

        foreach (string count in countStrings)
        {
            countdownText.text = count;
            yield return new WaitForSeconds(1f); // 1秒待つ
        }

        countdownText.gameObject.SetActive(false);

        // 難易度パネルを非表示に
        difficultyPanel.SetActive(false);

        Debug.Log($"難易度「{selectedDifficulty}」でテスト開始！");

        // シーンを読み込む
        LoadGameScene();
    }

    // ゲームシーンをロードする処理
    private void LoadGameScene()
    {
        string sceneName = "KanjiVG Test";

        if (!string.IsNullOrEmpty(currentGameMode) && !string.IsNullOrEmpty(selectedDifficulty))
        {
            // 例: 「書き順判断_Normal」みたいにシーン名を組み立てたいとき用
            sceneName = currentGameMode + "_" + selectedDifficulty;

            Debug.Log("シーン遷移： + KanjiVG Test");

            // 実際のシーン名はプロジェクトに合わせて書き換え必要！
            SceneManager.LoadScene("KanjiVG Test");
        }
        else
        {
            Debug.LogError("ゲームモードか難易度が未設定のため、シーン遷移できません。");
        }
    }
}
