using UnityEngine;
using UnityEngine.SceneManagement;
using TMPro;
using UnityEngine.UI;

public class ResultManager : MonoBehaviour
{
    [SerializeField] private GameObject resultItemPrefab;       // 問題結果のプレハブ
    [SerializeField] private Transform contentParent;           // ScrollView の Content
    [SerializeField] private TextMeshProUGUI totalScoreText;    // 合計スコア表示

    [SerializeField] private Button titleBackButton;            // 「トップに戻る」ボタン
    [SerializeField] private Button tryAgainButton;             // 「再挑戦」ボタン

    void Start()
    {
        ShowResults();

        // ボタンのクリックイベントを登録
        titleBackButton.onClick.AddListener(OnTitleBack);
        tryAgainButton.onClick.AddListener(OnTryAgain);
    }

    void ShowResults()
    {
        int totalScore = 0;
        int questionCount = PlayerPrefs.GetInt("QuestionCount", 0);

        for (int i = 1; i <= questionCount; i++)
        {
            string keyResult = $"Result_{i}";
            string keyScore = $"Score_{i}";

            string result = PlayerPrefs.GetString(keyResult, "不明");
            int score = PlayerPrefs.GetInt(keyScore, 0);

            totalScore += score;

            GameObject item = Instantiate(resultItemPrefab, contentParent);
            TextMeshProUGUI[] texts = item.GetComponentsInChildren<TextMeshProUGUI>();

            if (texts.Length >= 3)
            {
                texts[0].text = $"第{i}問";
                texts[1].text = result;
                texts[2].text = $"{score} 点";
            }
        }

        totalScoreText.text = $"合計スコア：{totalScore} 点";
    }

    void OnTitleBack()
    {
        // トップ画面（タイトルシーン）に戻る
        SceneManager.LoadScene("Main"); // 実際のシーン名に変更してください
    }

    void OnTryAgain()
    {
        // クイズシーン「KanjiVG Test」をロード
        SceneManager.LoadScene("KanjiVG Test");
    }
}
