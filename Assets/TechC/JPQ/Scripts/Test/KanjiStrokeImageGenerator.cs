using UnityEngine;
using UnityEngine.UI;
using System.Collections;
using System.Collections.Generic;
using System.Xml;
using System;
using System.Text.RegularExpressions;

public class KanjiStrokeImageGenerator : MonoBehaviour
{
    public LineRenderer lineRendererPrefab;
    public RawImage imagePrefab;
    public Transform imageContainer; // UI上に画像を横に並べる親
    public string svgPath = "Assets/SVG/u6a23.svg";

    void Start()
    {
        try
        {
            List<string> strokes = LoadStrokes(svgPath);
            Debug.Log($"ストローク数: {strokes.Count}");
            StartCoroutine(GenerateStrokeImages(strokes));
        }
        catch (Exception e)
        {
            Debug.LogError($"SVG読み込みエラー: {e.Message}");
        }
    }

    List<string> LoadStrokes(string path)
    {
        List<string> strokePaths = new List<string>();
        XmlDocument doc = new XmlDocument();
        doc.Load(path);
        XmlNodeList paths = doc.GetElementsByTagName("path");

        foreach (XmlNode node in paths)
        {
            var dAttr = node.Attributes["d"];
            if (dAttr != null)
            {
                strokePaths.Add(dAttr.Value);
            }
        }
        return strokePaths;
    }

IEnumerator GenerateStrokeImages(List<string> strokes)
    {
        // ストロークごとに描画を行う
        for (int i = 0; i < strokes.Count; i++)
        {
            GameObject strokeObj = new GameObject($"Stroke{i + 1}");
            var lr = Instantiate(lineRendererPrefab, strokeObj.transform);

            // M + cコマンド対応パーサで座標取得
            List<Vector3> points = ParseMAndCPath(strokes[i]);
            Debug.Log($"Stroke {i + 1} points count: {points.Count}");

            lr.positionCount = points.Count;
            lr.SetPositions(points.ToArray());
            lr.startColor = Color.black;
            lr.endColor = Color.black;
            lr.useWorldSpace = false;
            lr.numCornerVertices = 10;
            lr.numCapVertices = 10;
            lr.startColor = Color.black;
            lr.endColor = Color.black;
            lr.startWidth = 0.07f;
            lr.endWidth = 0.07f;
            lr.material = new Material(Shader.Find("UI/Unlit/Transparent"));
            lr.material.color = Color.black;





            // 親を設定（Hierarchy上に並べたい場合）
            strokeObj.transform.SetParent(transform, false);

            yield return null;
        }
    }

    // M + c SVGパス解析（絶対M, 相対cキュービックベジェ曲線）
    List<Vector3> ParseMAndCPath(string d)
    {
        List<Vector3> points = new List<Vector3>();

        try
        {
            // 数値（負の符号・小数点含む）を正規表現で抽出
            MatchCollection matches = Regex.Matches(d, @"-?\d+(\.\d+)?");

            if (matches.Count < 2)
            {
                Debug.LogWarning("座標データが不足しています。");
                return points;
            }

            int idx = 0;

            // M座標（絶対座標）
            float startX = float.Parse(matches[idx++].Value);
            float startY = float.Parse(matches[idx++].Value);
            Vector2 currentPos = new Vector2(startX, startY);
            points.Add(new Vector3(currentPos.x / 100f, -currentPos.y / 100f, 0));

            // cコマンドは6数値ずつ（3点）相対座標のキュービックベジェ曲線
            while (idx + 5 < matches.Count)
            {
                Vector2 p0 = currentPos;

                Vector2 p1 = p0 + new Vector2(float.Parse(matches[idx++].Value), float.Parse(matches[idx++].Value));
                Vector2 p2 = p0 + new Vector2(float.Parse(matches[idx++].Value), float.Parse(matches[idx++].Value));
                Vector2 p3 = p0 + new Vector2(float.Parse(matches[idx++].Value), float.Parse(matches[idx++].Value));

                int segments = 10; // ベジェ曲線の分割数（滑らかさ調整）

                for (int i = 1; i <= segments; i++)
                {
                    float t = i / (float)segments;
                    float mt = 1 - t;

                    Vector2 point = mt * mt * mt * p0 +
                                    3 * mt * mt * t * p1 +
                                    3 * mt * t * t * p2 +
                                    t * t * t * p3;

                    points.Add(new Vector3(point.x / 100f, -point.y / 100f, 0));
                }

                currentPos = p3;
            }
        }
        catch (Exception e)
        {
            Debug.LogError("ParseMAndCPath エラー: " + e.Message);
        }

        return points;
    }
}
