using UnityEngine;
using System.Collections;
using System.Diagnostics; // ← 今のところ使っていないので削除してOK（なくても動く）

// タイトル画面の「スタート」ボタンを押したときの処理を担当するクラス
public class TitleUI : MonoBehaviour
{
    public GameObject canvasToHide;  // 非表示にするタイトル画面のキャンバス
    public GameObject gameModePanel; // 表示させるゲームモード選択画面のパネル

    // 「スタート」ボタンをクリックしたときに呼ばれる関数
    public void OnStartButtonClick()
    {
        // すぐ切り替えず、ちょっとだけ待ってから画面を切り替えるコルーチンを開始
        StartCoroutine(HideCanvasAfterDelay(0.2f));
    }

    // 一定時間待ってからタイトル画面を非表示にし、モード選択画面を表示する処理
    private IEnumerator HideCanvasAfterDelay(float delay)
    {
        // 指定した時間（delay秒）待つ
        yield return new WaitForSeconds(delay);

        // タイトル画面（canvasToHide）が設定されていれば非表示にする
        if (canvasToHide != null)
        {
            canvasToHide.SetActive(false);
        }

        // モード選択画面（gameModePanel）が設定されていれば表示する
        if (gameModePanel != null)
        {
            gameModePanel.SetActive(true);
        }
    }
}
