using UnityEngine;
using TMPro;
using System.Collections.Generic;

public class QuizManager : MonoBehaviour
{
    public TMP_Text kanjiText;                         // 問題の漢字を表示するUI
    public TMP_Text resultText;                        // 正解/不正解を表示するUI

    public TMP_Dropdown answerDropdown;                // ユーザーが選ぶドロップダウン
    public KanjiStrokeImageGenerator strokeGenerator;  // 漢字のストローク描画
    private int questionIndex = 1; // 1問目からスタート

    private Question currentQuestion;

    void Start()
    {
        // テスト用の1問を作成
        currentQuestion = new Question()
        {
            kanjiName = "様",
            isCorrectOrder = true  // 「正しい順」＝①が正解
        };

        ShowQuestion(currentQuestion);
    }

   void ShowQuestion(Question q)
{
    // 現在の問題番号に基づくヘッダー表示（例：問1：様の正しい書き順を選択してください。）
    kanjiText.text = $"問{questionIndex}：{q.kanjiName}の正しい書き順を選択してください。";

    // 漢字ストロークの描画（正しい順 / ランダム順 の両方を表示）
    strokeGenerator.GenerateSingleKanji(q.kanjiName, true);  // 正解の順序
    strokeGenerator.GenerateSingleKanji(q.kanjiName, false); // 間違いの順序

    // ドロップダウンの初期化（①②の選択肢を設定）
    answerDropdown.ClearOptions();
    answerDropdown.AddOptions(new List<string> { "①", "②" });

    // リスナーの再登録（重複しないよう一度全て削除してから追加）
    answerDropdown.onValueChanged.RemoveAllListeners();
    answerDropdown.onValueChanged.AddListener(OnDropdownChanged);

    // 結果のテキストは空に初期化
    resultText.text = "";
}


    void OnDropdownChanged(int selectedIndex)
    {
        // 正しい順が①で、間違った順が②と仮定
        bool userSelectedCorrect = (selectedIndex == 0); // ①ならtrue
        bool isCorrect = (userSelectedCorrect == currentQuestion.isCorrectOrder);

        resultText.text = isCorrect ? "正解！" : "不正解．．．";
    }
}
