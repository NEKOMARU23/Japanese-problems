// Questionクラス
// ================================
// ・1つの「問題」を表すためのデータのまとまり
// ・クイズで出す漢字と、その正解番号を保存する
// ================================
[System.Serializable] // Unityのインスペクターで中身を見られるようにする属性
public class Question
{
    // 出題する漢字の文字
    public string kanjiName;

    // 正解の選択肢の番号
    // 0 → 「①」が正解
    // 1 → 「②」が正解
    // 2 → 「③」が正解
    public int correctAnswerIndex; 
}
