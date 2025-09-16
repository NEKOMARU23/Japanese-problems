using UnityEngine;
using UnityEngine.EventSystems; // IPointerClickHandler を使うために必要

// ▼ Dropdown（プルダウンメニュー）がクリックされた時の処理を受け取るクラス
//   IPointerClickHandler を実装することで「クリックイベント」を受け取れるようになる
public class DropdownClickHandler : MonoBehaviour, IPointerClickHandler
{
    // QuizManager（クイズを管理するスクリプト）への参照
    // UnityのInspectorからドラッグして設定する
    [SerializeField] private QuizManager quizManager;

    // ▼ Dropdown がクリックされたときに自動的に呼び出される関数
    // eventData にはクリックに関する情報（クリック位置やボタンなど）が入っている
    public void OnPointerClick(PointerEventData eventData)
    {
        // quizManager に「ドロップダウンが開かれたよ」と伝える
        // → QuizManager の OnDropdownOpened() 関数を実行する
        quizManager.OnDropdownOpened();
    }
}
