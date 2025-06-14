using UnityEngine;

using UnityEngine.UI;

using TMPro;

public class GmeModeUIManager : MonoBehaviour
{

    public TMP_Text GameModeText;                //モード名表示用
    public GameObject gameModePanel;           //モード選択UIのルート
    public GameObject difficultyPanel;       //難易度選択UI

    public DifficultyUIManager difficultyUIManager;

    public string[] gameModes = { "文章の精査術", "書き順判断", "実在漢字問題" };
    private int currentIndex = 0;

    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {
        UpdateGameModeDisplay();
        difficultyPanel.SetActive(false);
        gameModePanel.SetActive(true);
    }

    public void OnLeftArrowClicked()
    {
        currentIndex = (currentIndex - 1 + gameModes.Length) % gameModes.Length;
        UpdateGameModeDisplay();
    }

    public void OnRightArrowClicked()
    {
        currentIndex = (currentIndex + 1) % gameModes.Length;
        UpdateGameModeDisplay();
    }

    public void OnGameModeClicked()
    {
        gameModePanel.SetActive(false);
        difficultyPanel.SetActive(true);

        string selectedMode = gameModes[currentIndex];
        difficultyUIManager.SetGameMode(selectedMode);
    }

    public void OnHelpClicked()
    {
        string currentMode = gameModes[currentIndex];
        Debug.Log("ヘルプ表示：" + currentMode);
        //ここにヘルプ画面を出す処理を追加してもよい
    }

    public void OnBackButtonPressed()
    {
        if (difficultyPanel.activeSelf)
        {
            difficultyPanel.SetActive(false);
            gameModePanel.SetActive(true);
        }
    }

    // Update is called once per frame
    void UpdateGameModeDisplay()
    {
        GameModeText.text = gameModes[currentIndex];
    }
}
