using UnityEngine;
using TMPro;
using System.Collections.Generic;
using UnityEngine.UI;

public class QuizManager : MonoBehaviour
{
    public Button nextButton;
    public TMP_Text kanjiText;
    public TMP_Text resultText;
    public TMP_Dropdown answerDropdown;
    public KanjiStrokeImageGenerator strokeGenerator;

    private List<Question> questions;
    private int currentIndex = 0;
    private int selectedAnswer = 0;

    void Start()
    {
        // 問題リストを作成
        questions = new List<Question>()
        {
            new Question { kanjiName = "悪", isCorrectOrder = false },
            new Question { kanjiName = "様", isCorrectOrder = true },
        };

        answerDropdown.onValueChanged.AddListener(i => selectedAnswer = i);
        nextButton.onClick.AddListener(OnNextClicked);

        ShowQuestion(questions[currentIndex]);
    }

    void ShowQuestion(Question q)
    {
        kanjiText.text = $"問{currentIndex + 1}：{q.kanjiName}の正しい書き順を選択してください。";

        strokeGenerator.GenerateSingleKanji(q.kanjiName, true);   // 正解の順序
        strokeGenerator.GenerateSingleKanji(q.kanjiName, false);  // 間違いの順序

        answerDropdown.ClearOptions();
        answerDropdown.AddOptions(new List<string> { "①", "②" });
        answerDropdown.value = 0;
        selectedAnswer = 0;

        resultText.text = "";
    }

    void OnNextClicked()
    {
        var currentQuestion = questions[currentIndex];
        bool isCorrect = (selectedAnswer == 0) == currentQuestion.isCorrectOrder;

        resultText.text = isCorrect ? "正解！" : "不正解．．．";

        currentIndex++;

        if (currentIndex < questions.Count)
        {
            ShowQuestion(questions[currentIndex]);
        }
        else
        {
            kanjiText.text = "すべての問題が終了しました！";
            answerDropdown.gameObject.SetActive(false);
            nextButton.gameObject.SetActive(false);
        }
    }
}
