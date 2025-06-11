using UnityEngine;

public class LineRendererTest : MonoBehaviour
{
    void Start()
    {
        var go = new GameObject("TestLine");
        var lr = go.AddComponent<LineRenderer>();

        lr.positionCount = 2;
        lr.SetPositions(new Vector3[] { new Vector3(0, 0, 0), new Vector3(1, 1, 0) });

        lr.startWidth = 0.5f;
        lr.endWidth = 0.5f;
        lr.material = new Material(Shader.Find("Sprites/Default"));
        lr.startColor = Color.red;
        lr.endColor = Color.red;

        go.transform.position = Vector3.zero;
    }
}
