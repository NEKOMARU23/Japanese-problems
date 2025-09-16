using UnityEngine;
using UnityEngine.UI;
using TMPro;

// ゲームモード（3種類）を選択する UI を管理するクラス
public class GmeModeUIManager : MonoBehaviour
{
    [Header("UI")] 
    [SerializeField] private TMP_Text gameModeText;           // 現在のモード名を表示するテキスト
    [SerializeField] private GameObject gameModePanel;        // モード選択画面のパネル（親オブジェクト）
    [SerializeField] private GameObject difficultyPanel;      // 難易度選択画面のパネル

    [Header("Difficulty")]
    [SerializeField] private DifficultyUIManager difficultyUIManager; // 難易度管理用スクリプトを参照する

    [Header("Game Modes")]
    [SerializeField] private string[] gameModes = { "文章の精査術", "書き順判断", "実在漢字問題" }; // ゲームモード一覧

    private int currentIndex = 0;           // 現在どのモードを指しているか（配列の番号）

    // ゲーム開始時に一度だけ呼ばれる
    void Start()
    {
        UpdateGameModeDisplay();        // モード名をテキストに表示
        difficultyPanel.SetActive(false); // 最初は難易度選択画面を非表示
        gameModePanel.SetActive(true);   // モード選択画面を表示
    }

    // ← ボタンを押したときの処理
    public void OnLeftArrowClicked()
    {
        currentIndex = (currentIndex - 1 + gameModes.Length) % gameModes.Length;
        UpdateGameModeDisplay();
    }

    // → ボタンを押したときの処理
    public void OnRightArrowClicked()
    {
        currentIndex = (currentIndex + 1) % gameModes.Length;
        UpdateGameModeDisplay();
    }

    // モード名（真ん中のテキスト）をクリックしたときの処理
    public void OnGameModeClicked()
    {
        // モード選択画面を閉じて、難易度選択画面を開く
        gameModePanel.SetActive(false);
        difficultyPanel.SetActive(true);

        // 現在選択されているモード名を取得
        string selectedMode = gameModes[currentIndex];

        // 難易度UIにモードを渡す（難易度UI側で処理できるように）
        difficultyUIManager.SetGameMode(selectedMode);
    }

    // ヘルプボタンを押したときの処理
    public void OnHelpClicked()
    {
        string currentMode = gameModes[currentIndex];
        Debug.Log("ヘルプ表示：" + currentMode);
        // TODO: ここに「説明画面を開く処理」を追加できる
    }

    // 戻るボタンを押したときの処理
    public void OnBackButtonPressed()
    {
        if (difficultyPanel.activeSelf) // 難易度画面が開いている場合
        {
            difficultyPanel.SetActive(false); // 閉じる
            gameModePanel.SetActive(true);    // モード選択画面に戻す
        }
    }

    // モード名をUIに反映する（ゲームモード切り替え時に呼ばれる）
    void UpdateGameModeDisplay()
    {
        gameModeText.text = gameModes[currentIndex];
    }
}
