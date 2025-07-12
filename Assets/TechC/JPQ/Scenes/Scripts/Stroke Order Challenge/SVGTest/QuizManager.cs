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
        public int correctAnswerIndex; // 0〜2のどれが正解か（①②③）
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
        // Resources フォルダ内の non_kyouiku_joyo_kanji.txt を読み込む
        TextAsset textAsset = Resources.Load<TextAsset>("non_kyouiku_joyo_kanji");
        questions = LoadQuestionsFromText(textAsset);

        // ランダムに5問だけ選ぶ
        ShuffleList(questions);
        questions = questions.GetRange(0, Mathf.Min(5, questions.Count));

        answerDropdown.onValueChanged.AddListener(i => selectedAnswer = i);
        nextButton.onClick.AddListener(OnNextClicked);

        ShowQuestion(questions[currentIndex]);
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

    // 正解位置をランダムで決定（0〜2）
    q.correctAnswerIndex = UnityEngine.Random.Range(0, 3);

    // SVGストロークリスト取得
    List<string> strokes = strokeGenerator.LoadSingleKanjiStrokes(q.kanjiName);

    // 正しい順序のパターンを取得
    List<List<Vector3>> correct = strokeGenerator.GenerateStrokePoints(strokes, true);

    // 間違った順の候補を2つ作成（シャッフル）
    List<List<Vector3>> wrong1 = strokeGenerator.GenerateStrokePoints(strokes, false);
    List<List<Vector3>> wrong2 = strokeGenerator.GenerateStrokePoints(strokes, false);

    // 全候補をリストに（サイズ3）
    List<List<List<Vector3>>> options = new List<List<List<Vector3>>> { null, null, null };

    // ランダムな位置に正解を入れる
    options[q.correctAnswerIndex] = correct;

    // 残り2つのインデックスに不正解を入れる
    int wrongIndex = 0;
    for (int i = 0; i < 3; i++)
    {
        if (i == q.correctAnswerIndex) continue;
        options[i] = (wrongIndex == 0) ? wrong1 : wrong2;
        wrongIndex++;
    }

    // 既存の描画を消去
    foreach (Transform child in strokeGenerator.transform)
    {
        Destroy(child.gameObject);
    }

    // 各選択肢を描画（①②③）
    for (int i = 0; i < 3; i++)
    {
        Vector3 offset = new Vector3(0, -3.0f * i, 0);
        strokeGenerator.CreateOptionLabel(i + 1, new Vector3(-1f, offset.y + 0.5f, 0));
        strokeGenerator.StartCoroutine(
            strokeGenerator.DrawCumulativeStrokes(options[i], $"Option{i + 1}", offset, Color.black)
        );
    }

    // 選択肢UIを初期化
    answerDropdown.ClearOptions();
    answerDropdown.AddOptions(new List<string> { "①", "②", "③" });
    answerDropdown.value = 0;
    selectedAnswer = 0;

    resultText.text = "";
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
        }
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
