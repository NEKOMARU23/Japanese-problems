using UnityEngine;

using UnityEngine.UI;

using TMPro;

public class GmeModeUIManager : MonoBehaviour
{

    public TMP_Text GameModeText;                //モード名表示用
    public GameObject gameModePanel;           //モード選択UIのルート
    public GameObject difficultyPanel;       //難易度選択UI

    public string[] gameModes = { "classic", "Endless", "Puzzle" };
    private int currentIndex = 0;

    public DifficultyUIManager difficultyUIManager;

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

    // Update is called once per frame
    void UpdateGameModeDisplay()
    {
        GameModeText.text = gameModes[currentIndex];
    }
}
