using UnityEngine;
using TMPro;
using System.Collections.Generic;
using UnityEngine.UI;
using System.Collections;
using UnityEngine.SceneManagement;

public class QuizManager : MonoBehaviour
{
    [System.Serializable]
    public class Question
    {
        public string kanjiName;
        public int correctAnswerIndex = -1;
        public int userSelectedAnswerIndex = -1;
        public bool isAnswered = false;
        public List<List<List<Vector3>>> options = new List<List<List<Vector3>>>();
    }

    [System.Serializable]
    public class QuestionResult
    {
        public string kanjiName;
        public bool isCorrect;
        public int score;
    }

    [System.Serializable]
    public class ResultWrapper
    {
        public List<QuestionResult> results;
    }

    public GameObject confirmPanel;
    public TMP_Text confirmText;
    public Button yesButton;
    public Button noButton;

    public GameObject backgroundUIRoot; // 問題表示用UIの親（テキスト・ボタン・ストロークなど）

    public Button backButton;
    public Button nextButton;
    public TMP_Text kanjiText;
    public TMP_Text resultText;
    public TMP_Dropdown answerDropdown;
    public KanjiStrokeImageGenerator strokeGenerator;

    private List<Question> questions;
    private int currentIndex = 0;
    private int selectedAnswer = -1;

    void Start()
    {
        TextAsset textAsset = Resources.Load<TextAsset>("non_kyouiku_joyo_kanji");
        questions = LoadQuestionsFromText(textAsset);

        ShuffleList(questions);
        questions = questions.GetRange(0, Mathf.Min(5, questions.Count));

        answerDropdown.onValueChanged.AddListener(OnAnswerSelected);
        nextButton.onClick.AddListener(OnNextClicked);
        backButton.onClick.AddListener(OnBackClicked);
        yesButton.onClick.AddListener(OnConfirmYes);
        noButton.onClick.AddListener(OnConfirmNo);
        confirmPanel.SetActive(false);

        StartCoroutine(DelayedShowQuestion());
    }

    IEnumerator DelayedShowQuestion()
    {
        yield return null; // UI初期化待ち＆描画安定用
        ShowQuestion(questions[currentIndex]);
    }

    public List<Question> LoadQuestionsFromText(TextAsset textFile)
    {
        List<Question> questions = new List<Question>();
        string[] lines = textFile.text.Split(new[] { '\n', '\r' }, System.StringSplitOptions.RemoveEmptyEntries);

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

        if (q.options.Count == 0)
        {
            q.correctAnswerIndex = Random.Range(0, 3);

            List<string> strokes = strokeGenerator.LoadSingleKanjiStrokes(q.kanjiName);
            List<List<Vector3>> correct = strokeGenerator.GenerateStrokePoints(strokes, true);
            List<List<Vector3>> wrong1 = strokeGenerator.GenerateStrokePoints(strokes, false);
            List<List<Vector3>> wrong2 = strokeGenerator.GenerateStrokePoints(strokes, false);

            q.options = new List<List<List<Vector3>>> { null, null, null };
            q.options[q.correctAnswerIndex] = correct;

            int wrongIndex = 0;
            for (int i = 0; i < 3; i++)
            {
                if (i == q.correctAnswerIndex) continue;
                q.options[i] = (wrongIndex == 0) ? wrong1 : wrong2;
                wrongIndex++;
            }
        }

        // ストローク描画クリア
        foreach (Transform child in strokeGenerator.transform)
        {
            Destroy(child.gameObject);
        }

        // 選択肢描画
        for (int i = 0; i < 3; i++)
        {
            Vector3 offset = new Vector3(0, -3.0f * i, 0);
            strokeGenerator.CreateOptionLabel(i + 1, new Vector3(-1f, offset.y + 0.5f, 0));
            strokeGenerator.StartCoroutine(
                strokeGenerator.DrawCumulativeStrokes(q.options[i], $"Option{i + 1}", offset, Color.black)
            );
        }

        answerDropdown.ClearOptions();
        answerDropdown.AddOptions(new List<string> { "①", "②", "③" });

        if (q.userSelectedAnswerIndex >= 0)
        {
            selectedAnswer = q.userSelectedAnswerIndex;
            answerDropdown.value = selectedAnswer;
            nextButton.interactable = true;
        }
        else
        {
            selectedAnswer = 0;
            answerDropdown.value = 0;
            nextButton.interactable = false; // ドロップダウン開かれるまで無効化など
        }

        resultText.text = "";
        UpdateBackButtonState();

        backgroundUIRoot.SetActive(true);
        confirmPanel.SetActive(false);
    }

    void OnAnswerSelected(int index)
    {
        selectedAnswer = index;
        questions[currentIndex].userSelectedAnswerIndex = selectedAnswer;
        questions[currentIndex].isAnswered = true;

        nextButton.interactable = true;
    }

    public void OnDropdownOpened()
    {
        nextButton.interactable = true;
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
            confirmText.text = "これでテストを終了してよろしいですか？";
            confirmPanel.SetActive(true);
            backgroundUIRoot.SetActive(false);
            resultText.text = "";
        }
    }

    void OnBackClicked()
    {
        if (currentIndex > 0)
        {
            currentIndex--;
            ShowQuestion(questions[currentIndex]);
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

    void OnConfirmYes()
    {
        SaveResults();
        SceneManager.LoadScene("Scoring Screen");
    }

    void OnConfirmNo()
    {
        confirmPanel.SetActive(false);
        backgroundUIRoot.SetActive(true);

        currentIndex = questions.Count - 1;
        StartCoroutine(DelayedShowQuestion());
    }

    void SaveResults()
    {
        var results = new List<QuestionResult>();
        foreach (var q in questions)
        {
            bool correct = (q.userSelectedAnswerIndex == q.correctAnswerIndex);
            int score = correct ? 10 : 0; // 例: 正解10点
            results.Add(new QuestionResult()
            {
                kanjiName = q.kanjiName,
                isCorrect = correct,
                score = score,
            });
        }
        var wrapper = new ResultWrapper() { results = results };
        string json = JsonUtility.ToJson(wrapper);
        PlayerPrefs.SetString("QuizResults", json);
        PlayerPrefs.Save();
    }
}
