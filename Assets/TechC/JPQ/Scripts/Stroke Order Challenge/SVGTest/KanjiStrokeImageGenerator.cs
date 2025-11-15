using UnityEngine;
using System.Collections;
using System.Collections.Generic;
using System.Xml;
using System;
using System.Text.RegularExpressions;

public class KanjiStrokeImageGenerator : MonoBehaviour
{
    [SerializeField] private LineRenderer lineRendererPrefab;
    [SerializeField] private float scaleFactor = 3.0f;
    private Material sharedMaterial;

    void Awake()
    {
        Shader shader = Shader.Find("Sprites/Default");
        if (shader == null)
        {
            Debug.LogError("Sprites/Default シェーダが見つかりません。");
            return;
        }
        sharedMaterial = new Material(shader);
    }

    public string MakeSingleKanjiStrokePath(string kanji)
    {
        var code = $"{char.ConvertToUtf32(kanji, 0):X4}";
        return $"{Application.dataPath}/StreamingAssets/SVG/0{code.ToLower()}.svg";
    }

    public List<string> LoadSingleKanjiStrokes(string kanji)
    {
        var path = MakeSingleKanjiStrokePath(kanji);
        return LoadStrokeSVG(path);
    }

    List<string> LoadStrokeSVG(string path)
    {
        List<string> strokePaths = new List<string>();
        XmlDocument doc = new XmlDocument();
        doc.Load(path);
        XmlNodeList paths = doc.GetElementsByTagName("path");

        foreach (XmlNode node in paths)
        {
            var dAttr = node.Attributes["d"];
            var idAttr = node.Attributes["id"];
            if (dAttr != null && idAttr != null && idAttr.Value.Contains("-s"))
                strokePaths.Add(dAttr.Value);
        }

        return strokePaths;
    }

    public List<List<Vector3>> GenerateStrokePoints(List<string> strokes, bool correctOrder)
    {
        List<string> strokeCopy = new List<string>(strokes);
        if (!correctOrder) ShuffleList(strokeCopy);

        List<List<Vector3>> strokePointsList = new List<List<Vector3>>();
        foreach (string d in strokeCopy)
            strokePointsList.Add(ParsePath(d));

        return strokePointsList;
    }

    public void CreateOptionLabel(int number, Vector3 position)
    {
        GameObject labelObj = new GameObject($"OptionLabel_{number}");
        labelObj.transform.SetParent(transform, false);
        labelObj.transform.localPosition = position;

        var text = labelObj.AddComponent<TextMesh>();
        text.text = GetCircledNumber(number);
        text.fontSize = 100;
        text.characterSize = 0.15f;
        text.color = Color.black;
        text.anchor = TextAnchor.MiddleLeft;
    }

    string GetCircledNumber(int number)
    {
        if (number >= 1 && number <= 20)
            return ((char)('\u2460' + number - 1)).ToString();
        return number.ToString();
    }

    public IEnumerator DrawCumulativeStrokes(List<List<Vector3>> strokes, string prefix, Vector3 baseOffset, Color color)
    {
        for (int i = 1; i <= strokes.Count; i++)
        {
            GameObject parent = new GameObject($"{prefix}_{i}Strokes");
            for (int j = 0; j < i; j++)
            {
                GameObject strokeObj = new GameObject($"{prefix}Stroke{j + 1}");
                strokeObj.transform.SetParent(parent.transform, false);
                var lr = Instantiate(lineRendererPrefab, strokeObj.transform);
                var points = strokes[j];
                lr.positionCount = points.Count;
                lr.SetPositions(points.ToArray());
                lr.useWorldSpace = false;
                lr.numCornerVertices = 10;
                lr.numCapVertices = 10;
                lr.startWidth = lr.endWidth = 0.15f;
                lr.startColor = lr.endColor = color;
                lr.material = sharedMaterial;
            }
            parent.transform.SetParent(transform, false);
            parent.transform.localPosition = new Vector3(i * 2.5f, baseOffset.y, baseOffset.z);
            yield return null;
        }
    }

    Vector3 Normalize(Vector2 p)
    {
        float size = 109f;
        float x = (p.x - size / 2f) / size * scaleFactor;
        float y = -(p.y - size / 2f) / size * scaleFactor;
        return new Vector3(x, y, 0);
    }

    List<Vector3> SampleBezier(Vector2 p0, Vector2 p1, Vector2 p2, Vector2 p3, int segments = 30)
    {
        List<Vector3> sampledPoints = new List<Vector3>();
        for (int i = 0; i <= segments; i++)
        {
            float t = i / (float)segments;
            float mt = 1 - t;
            Vector2 point = mt * mt * mt * p0 +
                            3 * mt * mt * t * p1 +
                            3 * mt * t * t * p2 +
                            t * t * t * p3;
            sampledPoints.Add(Normalize(point));
        }
        return sampledPoints;
    }

    // ==================== ParsePath フル版 ====================
    List<Vector3> ParsePath(string d)
    {
        List<Vector3> points = new List<Vector3>();
        try
        {
            MatchCollection matches = Regex.Matches(d, @"([MmLlHhVvCcSsZz])([^MmLlHhVvCcSsZz]*)");
            Vector2 currentPos = Vector2.zero;
            Vector2 startPoint = Vector2.zero;
            Vector2 lastControlPoint = Vector2.zero;
            bool lastControlPointSet = false;

            foreach (Match match in matches)
            {
                string command = match.Groups[1].Value;
                string argsStr = match.Groups[2].Value.Trim();
                List<float> args = new List<float>();
                foreach (Match m in Regex.Matches(argsStr, @"-?\d+\.?\d*"))
                    args.Add(float.Parse(m.Value));

                int idx = 0;

                switch (command)
                {
                    case "M":
                    case "m":
                        while (idx + 1 < args.Count)
                        {
                            Vector2 p = (command == "M") ? new Vector2(args[idx], args[idx + 1]) : currentPos + new Vector2(args[idx], args[idx + 1]);
                            currentPos = p;
                            if (idx == 0) startPoint = currentPos;
                            idx += 2;
                        }
                        lastControlPointSet = false;
                        break;
                    case "L":
                    case "l":
                        while (idx + 1 < args.Count)
                        {
                            Vector2 p = (command == "L") ? new Vector2(args[idx], args[idx + 1]) : currentPos + new Vector2(args[idx], args[idx + 1]);
                            points.Add(Normalize(currentPos));
                            points.Add(Normalize(p));
                            currentPos = p;
                            idx += 2;
                        }
                        lastControlPointSet = false;
                        break;
                    case "H":
                    case "h":
                        while (idx < args.Count)
                        {
                            Vector2 p = (command == "H") ? new Vector2(args[idx], currentPos.y) : currentPos + new Vector2(args[idx], 0);
                            points.Add(Normalize(currentPos));
                            points.Add(Normalize(p));
                            currentPos = p;
                            idx++;
                        }
                        lastControlPointSet = false;
                        break;
                    case "V":
                    case "v":
                        while (idx < args.Count)
                        {
                            Vector2 p = (command == "V") ? new Vector2(currentPos.x, args[idx]) : currentPos + new Vector2(0, args[idx]);
                            points.Add(Normalize(currentPos));
                            points.Add(Normalize(p));
                            currentPos = p;
                            idx++;
                        }
                        lastControlPointSet = false;
                        break;
                    case "C":
                    case "c":
                        while (idx + 5 < args.Count)
                        {
                            Vector2 p0 = currentPos;
                            Vector2 p1 = (command == "C") ? new Vector2(args[idx], args[idx + 1]) : currentPos + new Vector2(args[idx], args[idx + 1]);
                            Vector2 p2 = (command == "C") ? new Vector2(args[idx + 2], args[idx + 3]) : currentPos + new Vector2(args[idx + 2], args[idx + 3]);
                            Vector2 p3 = (command == "C") ? new Vector2(args[idx + 4], args[idx + 5]) : currentPos + new Vector2(args[idx + 4], args[idx + 5]);
                            points.AddRange(SampleBezier(p0, p1, p2, p3));
                            currentPos = p3;
                            lastControlPoint = p2;
                            lastControlPointSet = true;
                            idx += 6;
                        }
                        break;
                    case "S":
                    case "s":
                        while (idx + 3 < args.Count)
                        {
                            Vector2 p0 = currentPos;
                            Vector2 p1 = lastControlPointSet ? 2 * currentPos - lastControlPoint : currentPos;
                            Vector2 p2 = (command == "S") ? new Vector2(args[idx], args[idx + 1]) : currentPos + new Vector2(args[idx], args[idx + 1]);
                            Vector2 p3 = (command == "S") ? new Vector2(args[idx + 2], args[idx + 3]) : currentPos + new Vector2(args[idx + 2], args[idx + 3]);
                            points.AddRange(SampleBezier(p0, p1, p2, p3));
                            currentPos = p3;
                            lastControlPoint = p2;
                            lastControlPointSet = true;
                            idx += 4;
                        }
                        break;
                    case "Z":
                    case "z":
                        points.Add(Normalize(currentPos));
                        points.Add(Normalize(startPoint));
                        currentPos = startPoint;
                        lastControlPointSet = false;
                        break;
                }
            }
        }
        catch (Exception e)
        {
            Debug.LogError("ParsePath エラー: " + e.Message);
        }
        return points;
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

    /// <summary>
/// 外部から呼び出す用：SVGを読み込み、すぐ描画まで行う
/// （他の処理に影響しない安全ラッパー）
/// </summary>
public void LoadAndDrawFromSVG(string svgPath)
{
    if (string.IsNullOrEmpty(svgPath))
    {
        Debug.LogWarning("[KanjiStrokeImageGenerator] SVG path is null or empty.");
        return;
    }

    try
    {
        // 1️⃣ SVGを読み込む
        List<string> strokes = LoadStrokeSVG(svgPath);
        if (strokes == null || strokes.Count == 0)
        {
            Debug.LogWarning("[KanjiStrokeImageGenerator] No strokes found in SVG.");
            return;
        }

        // 2️⃣ ストロークデータから線分を生成
        List<List<Vector3>> strokePoints = GenerateStrokePoints(strokes, true);

        // 3️⃣ 既存オブジェクトをクリア
        foreach (Transform child in transform)
        {
            Destroy(child.gameObject);
        }

        // 4️⃣ 新しいストロークを即描画
        StartCoroutine(DrawCumulativeStrokes(strokePoints, "DrawnKanji", Vector3.zero, Color.black));

        Debug.Log($"[KanjiStrokeImageGenerator] Successfully loaded and drew SVG: {svgPath}");
    }
    catch (System.Exception ex)
    {
        Debug.LogError($"[KanjiStrokeImageGenerator] Error loading or drawing SVG: {ex.Message}");
    }
}

}
