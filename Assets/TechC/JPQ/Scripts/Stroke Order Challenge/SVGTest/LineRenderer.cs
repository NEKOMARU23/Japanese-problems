using UnityEngine;

public class LineRendererTest : MonoBehaviour
{
    void Start()
    {
        // 新しい空のGameObjectを作成して「TestLine」と名前を付ける
        var go = new GameObject("TestLine");

        // そのオブジェクトに LineRenderer コンポーネントを追加する
        var lr = go.AddComponent<LineRenderer>();

        // 線の頂点を2つに設定する（始点と終点）
        lr.positionCount = 2;

        // 頂点の位置をセットする
        // (0,0,0) → (1,1,0) の2点を結ぶ赤い線が描かれる
        lr.SetPositions(new Vector3[] { new Vector3(0, 0, 0), new Vector3(1, 1, 0) });

        // 線の太さを指定（始点も終点も0.5）
        lr.startWidth = 0.5f;
        lr.endWidth = 0.5f;

        // 線を描画するためのマテリアルを作成して割り当てる
        lr.material = new Material(Shader.Find("Sprites/Default"));

        // 線の色を赤にする（始点も終点も赤）
        lr.startColor = Color.red;
        lr.endColor = Color.red;

        // 作ったオブジェクトの位置をワールド座標(0,0,0)に置く
        go.transform.position = Vector3.zero;
    }
}
