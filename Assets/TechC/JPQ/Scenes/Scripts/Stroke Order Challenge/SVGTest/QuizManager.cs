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
        public int correctAnswerIndex = -1;      // 0〜2のどれが正解か（①②③）
        public int userSelectedAnswerIndex = -1; // -1 なら未回答

        // ストロークを保持（キャッシュ）
        public List<List<Vector3>> correctStrokes = null;
        public List<List<Vector3>> wrongStrokes1 = null;
        public List<List<Vector3>> wrongStrokes2 = null;
    }

    public Button backButton;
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
        // Resources フォルダ内の non_kyouiku_joyo_kanji.txt を読み込む
        TextAsset textAsset = Resources.Load<TextAsset>("non_kyouiku_joyo_kanji");
        questions = LoadQuestionsFromText(textAsset);

        // ランダムに5問だけ選ぶ
        ShuffleList(questions);
        questions = questions.GetRange(0, Mathf.Min(5, questions.Count));

        answerDropdown.onValueChanged.AddListener(i =>
        {
            selectedAnswer = i;
            questions[currentIndex].userSelectedAnswerIndex = i; // 選択を保存
        });

        nextButton.onClick.AddListener(OnNextClicked);
        backButton.onClick.AddListener(OnBackClicked);

        ShowQuestion(questions[currentIndex]);
        UpdateBackButtonState();
    }

    public List<Question> LoadQuestionsFromText(TextAsset textFile)
    {
        List<Question> questions = new List<Question>();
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
        kanjiText.text = $"問{currentIndex + 1}：{q.kanjiName}の正しい書き順を選んでください。";

        // 初回のみストローク生成＆正解位置を決定
        if (q.correctStrokes == null)
        {
            List<string> strokes = strokeGenerator.LoadSingleKanjiStrokes(q.kanjiName);
            q.correctStrokes = strokeGenerator.GenerateStrokePoints(strokes, true);
            q.wrongStrokes1 = strokeGenerator.GenerateStrokePoints(strokes, false);
            q.wrongStrokes2 = strokeGenerator.GenerateStrokePoints(strokes, false);
            q.correctAnswerIndex = UnityEngine.Random.Range(0, 3);
        }

        // 選択肢を配置
        List<List<List<Vector3>>> options = new List<List<List<Vector3>>> { null, null, null };
        options[q.correctAnswerIndex] = q.correctStrokes;

        int wrongIndex = 0;
        for (int i = 0; i < 3; i++)
        {
            if (i == q.correctAnswerIndex) continue;
            options[i] = (wrongIndex == 0) ? q.wrongStrokes1 : q.wrongStrokes2;
            wrongIndex++;
        }

        // 既存の描画を削除
        foreach (Transform child in strokeGenerator.transform)
        {
            Destroy(child.gameObject);
        }

        // 選択肢の描画（①②③）
        for (int i = 0; i < 3; i++)
        {
            Vector3 offset = new Vector3(0, -3.0f * i, 0);
            strokeGenerator.CreateOptionLabel(i + 1, new Vector3(-1f, offset.y + 0.5f, 0));
            strokeGenerator.StartCoroutine(
                strokeGenerator.DrawCumulativeStrokes(options[i], $"Option{i + 1}", offset, Color.black)
            );
        }

        // 選択肢UIの初期化・復元
        answerDropdown.ClearOptions();
        answerDropdown.AddOptions(new List<string> { "①", "②", "③" });

        selectedAnswer = (q.userSelectedAnswerIndex >= 0) ? q.userSelectedAnswerIndex : 0;
        answerDropdown.value = selectedAnswer;

        resultText.text = "";
        UpdateBackButtonState();
    }

    void OnNextClicked()
    {
        var currentQuestion = questions[currentIndex];
        bool isCorrect = (selectedAnswer == currentQuestion.correctAnswerIndex);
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
            backButton.gameObject.SetActive(false);
        }
    }

    void OnBackClicked()
    {
        if (currentIndex > 0)
        {
            currentIndex--;
            ShowQuestion(questions[currentIndex]);
            resultText.text = "";
        }
    }

    void UpdateBackButtonState()
    {
        backButton.interactable = (currentIndex > 0);
    }

    void ShuffleList<T>(List<T> list)
    {
        System.Random rng = new System.Random();
        int n = list.Count;
        while (n > 1)
        {
            n--;
            int k = rng.Next(n + 1);
            T value = list[k];
            list[k] = list[n];
            list[n] = value;
        }
    }
}
