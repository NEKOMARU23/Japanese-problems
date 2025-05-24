using UnityEngine;

using UnityEngine.UI;

public class GmeModeUIManager : MonoBehaviour
{

    public Text gameModeText;                //モード名表示用
    public GameObject difficultyPanel;       //難易度選択UI

    public string[] gameModes = { "classic", "Endless", "Puzzle" };
    private int currentIndex = 0;

    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {
        UpdateGameModeDisplay();
        difficultyPanel.SetActive(false);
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
        difficultyPanel.SetActive(true);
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
        gameModeText.text = gameModes[currentIndex];
    }
}
