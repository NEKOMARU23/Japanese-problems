using UnityEngine;
using TMPro;
using System.Collections.Generic;
using UnityEngine.UI;
using System;


public class QuizManager : MonoBehaviour
{
        [System.Serializable]
    public class Question
    {
        public string kanjiName;
        public bool correctOrderIsFirst = true; // trueなら①が正解、falseなら②が正解
    }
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
        //Resources フォルダ内の"japanese_kanji_full.txt"を読み込む
        TextAsset textAsset = Resources.Load<TextAsset>("kyouiku_kanji_grade1to6");
        questions = LoadQuestionsFromText(textAsset);

        answerDropdown.onValueChanged.AddListener(i => selectedAnswer = i);
        nextButton.onClick.AddListener(OnNextClicked);

        ShowQuestion(questions[currentIndex]);
    }
    public List<Question> LoadQuestionsFromText(TextAsset textFile)
    {
        List<Question> questions = new List<Question>();

        //改行で分割(WindowsでもMacでも対応)
        string[] lines = textFile.text.Split(new[] { '\n', '\r' }, StringSplitOptions.RemoveEmptyEntries);

        foreach (string line in lines)
        {
            string kanji = line.Trim();
            if (!string.IsNullOrEmpty(kanji))
            {
                questions.Add(new Question { kanjiName = kanji });
            }
        }
        return questions;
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
        bool isCorrect = (selectedAnswer == 0) == currentQuestion.correctOrderIsFirst;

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
