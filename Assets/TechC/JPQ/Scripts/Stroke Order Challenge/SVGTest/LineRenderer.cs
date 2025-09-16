using UnityEngine;

public class LineRendererTest : MonoBehaviour
{
    [SerializeField] private string lineObjectName = "TestLine";
    [SerializeField] private Vector3 startPoint = new Vector3(0, 0, 0);
    [SerializeField] private Vector3 endPoint = new Vector3(1, 1, 0);
    [SerializeField] private float lineWidth = 0.5f;
    [SerializeField] private Color lineColor = Color.red;

    private LineRenderer lr;
    private GameObject go;

    void Start()
    {
        // 新しい空のGameObjectを作成して名前を付ける
        go = new GameObject(lineObjectName);

        // LineRenderer コンポーネントを追加
        lr = go.AddComponent<LineRenderer>();

        // 頂点数
        lr.positionCount = 2;

        // 頂点の位置
        lr.SetPositions(new Vector3[] { startPoint, endPoint });

        // 太さ
        lr.startWidth = lineWidth;
        lr.endWidth = lineWidth;

        // マテリアル（デフォルトのSprite用シェーダー）
        lr.material = new Material(Shader.Find("Sprites/Default"));

        // 色
        lr.startColor = lineColor;
        lr.endColor = lineColor;

        // 配置
        go.transform.position = Vector3.zero;
    }
}
