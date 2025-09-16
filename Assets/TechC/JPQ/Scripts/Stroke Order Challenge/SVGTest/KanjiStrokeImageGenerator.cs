using UnityEngine;
using System.Collections;
using System.Collections.Generic;
using System.Xml;
using System;
using System.Text.RegularExpressions;
using TMPro;
using UnityEngine.UI;

public class KanjiStrokeImageGenerator : MonoBehaviour
{
    // SVGファイルが入っているフォルダのパス
    private const string svgPath = "/TechC/JPQ/SVG/";

    // テスト用の漢字（"様"）
    [SerializeField] [HideInInspector] private string kanji; // 警告は出るけどInspector非表示


    // LineRendererのプレハブ（ストローク描画に使う）
    [SerializeField] private LineRenderer lineRendererPrefab;

    // 共有するマテリアル（描画に必要）
    private Material sharedMaterial;

    // 漢字全体をどのくらい拡大縮小するか
    [SerializeField] private float scaleFactor = 3.0f;

    void Start()
    {
        // 最初に一度だけ、LineRenderer用のマテリアルを作成して保持しておく
        sharedMaterial = new Material(Shader.Find("UI/Unlit/Transparent"));
    }

    // 1つの漢字に対応するSVGファイルのパスを作成する
    private string MakeSingleKanjiStrokePath(string kanji)
    {
        // 漢字をUnicodeに変換して16進文字列にする
        var code = $"{char.ConvertToUtf32(kanji, 0):X4}";
        Debug.Log($"kanji文字: {kanji}, Unicode: U+{code}");

        // ファイル名は "0xxxx.svg" という形式
        return $"{Application.dataPath + svgPath}0{code.ToLower()}.svg";
    }

    // 漢字のストローク情報を読み込む（SVGファイルから）
    public List<string> LoadSingleKanjiStrokes(string kanji)
    {
        var path = MakeSingleKanjiStrokePath(kanji);
        return LoadStrokeSVG(path);
    }

    // SVGファイルを読み込み、ストローク情報（パスの"d"属性）を取得する
    List<string> LoadStrokeSVG(string path)
    {
        Debug.Log(path);
        List<string> strokePaths = new List<string>();
        XmlDocument doc = new XmlDocument();
        doc.Load(path); // XMLとして読み込む

        // <path> タグをすべて取得
        XmlNodeList paths = doc.GetElementsByTagName("path");

        foreach (XmlNode node in paths)
        {
            var dAttr = node.Attributes["d"];   // ストロークの座標情報
            var idAttr = node.Attributes["id"]; // id属性

            // idが "-s" を含む（ストロークを表す）ものだけ取り出す
            if (dAttr != null && idAttr != null && idAttr.Value.Contains("-s"))
                strokePaths.Add(dAttr.Value);
        }

        return strokePaths;
    }

    // 正しい／間違った順でストロークの点リストを返す
    public List<List<Vector3>> GenerateStrokePoints(List<string> strokes, bool correctOrder)
    {
        List<string> strokeCopy = new List<string>(strokes);

        // 間違った順ならランダムに並べ替える
        if (!correctOrder) ShuffleList(strokeCopy);

        // ストロークごとにパースして座標リストに変換
        List<List<Vector3>> strokePointsList = new List<List<Vector3>>();
        foreach (string d in strokeCopy)
        {
            strokePointsList.Add(ParsePath(d));
        }
        return strokePointsList;
    }

    // （テスト用）正しい・間違ったストロークを両方描画する
    IEnumerator GenerateStrokeImages(List<string> strokes)
    {
        List<List<Vector3>> strokePointsList = new List<List<Vector3>>();
        foreach (string stroke in strokes)
            strokePointsList.Add(ParsePath(stroke));

        // ① 正しい書き順
        CreateOptionLabel(1, new Vector3(-1f, 0.5f, 0));
        yield return StartCoroutine(DrawCumulativeStrokes(strokePointsList, "kanji", new Vector3(0, 0, 0), Color.black));

        // ② ランダム順（間違った書き順）
        CreateOptionLabel(2, new Vector3(-1f, -2f, 0));
        List<List<Vector3>> shuffledPoints = new List<List<Vector3>>(strokePointsList);
        ShuffleList(shuffledPoints);
        yield return StartCoroutine(DrawCumulativeStrokes(shuffledPoints, "wrong_kanji", new Vector3(0, -2.5f, 0), Color.black));
    }

    // 複数のストロークを順に描画していく（徐々に積み重なる）
    public IEnumerator DrawCumulativeStrokes(List<List<Vector3>> strokes, string prefix, Vector3 baseOffset, Color color)
    {
        for (int i = 1; i <= strokes.Count; i++)
        {
            // 親オブジェクトを作成（i本のストロークをまとめる）
            GameObject parent = new GameObject($"{prefix}_{i}Strokes");

            for (int j = 0; j < i; j++)
            {
                // 個別ストローク用オブジェクトを作成
                GameObject strokeObj = new GameObject($"{prefix}Stroke{j + 1}");
                strokeObj.transform.SetParent(parent.transform, false);

                // LineRendererを使って線を描画
                var lr = Instantiate(lineRendererPrefab, strokeObj.transform);
                var points = strokes[j];

                lr.positionCount = points.Count;
                lr.SetPositions(points.ToArray());
                lr.useWorldSpace = false;
                lr.numCornerVertices = 10; // 角を滑らかに
                lr.numCapVertices = 10;    // 端を丸く
                lr.startWidth = lr.endWidth = 0.15f;
                lr.startColor = lr.endColor = color;
                lr.material = sharedMaterial;
            }

            // 親オブジェクトを配置
            parent.transform.SetParent(transform, false);
            parent.transform.localPosition = new Vector3(i * 2.0f, baseOffset.y, baseOffset.z);

            yield return null; // 1フレーム待つ
        }
    }

    // 「①②③…」の丸数字ラベルを作成
    public void CreateOptionLabel(int number, Vector3 position)
    {
        GameObject labelObj = new GameObject($"OptionLabel_{number}");
        labelObj.transform.SetParent(transform, false);
        labelObj.transform.localPosition = position;

        var text = labelObj.AddComponent<TextMesh>();
        text.text = GetCircledNumber(number); // 丸数字に変換
        text.fontSize = 100;
        text.characterSize = 0.15f;
        text.color = Color.black;
        text.anchor = TextAnchor.MiddleLeft;
    }

    // 数字を丸数字に変換（①〜⑳まで対応）
    string GetCircledNumber(int number)
    {
        if (number >= 1 && number <= 20)
            return ((char)('\u2460' + number - 1)).ToString();
        return number.ToString();
    }

    // 1つの漢字を生成・表示（正しい順／間違った順）
    public void GenerateSingleKanji(string kanji, bool correctOrder)
    {
        List<string> strokes = LoadSingleKanjiStrokes(kanji);
        List<List<Vector3>> strokePointsList = new List<List<Vector3>>();

        foreach (string stroke in strokes)
            strokePointsList.Add(ParsePath(stroke));

        if (!correctOrder)
            ShuffleList(strokePointsList);

        // 以前の描画を削除
        foreach (Transform child in transform)
            Destroy(child.gameObject);

        // 新しい描画開始
        StartCoroutine(GenerateStrokeImages(strokes));
    }

    // SVG座標をUnity用に正規化して中央寄せする
    Vector3 Normalize(Vector2 p)
    {
        float size = 109f; // SVGの基準サイズ
        float x = (p.x - size / 2f) / size * scaleFactor;
        float y = -(p.y - size / 2f) / size * scaleFactor;
        return new Vector3(x, y, 0);
    }

    // ベジェ曲線を一定間隔でサンプリングして点リストに変換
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

    // SVGのpathデータ（M,L,C,S,H,Vなど）をパースして座標リストに変換
    List<Vector3> ParsePath(string d)
    {
        List<Vector3> points = new List<Vector3>();

        try
        {
            // コマンド（M,L,Cなど）と引数を正規表現で分解
            MatchCollection matches = Regex.Matches(d, @"([MmLlHhVvCcSsZz])([^MmLlHhVvCcSsZz]*)");

            Vector2 currentPos = Vector2.zero;
            Vector2 startPoint = Vector2.zero;
            Vector2 lastControlPoint = Vector2.zero;
            bool lastControlPointSet = false;
            string lastCommand = "";

            foreach (Match match in matches)
            {
                string command = match.Groups[1].Value;
                string argsStr = match.Groups[2].Value.Trim();
                List<float> args = new List<float>();

                foreach (Match m in Regex.Matches(argsStr, @"-?\d+\.?\d*"))
                    args.Add(float.Parse(m.Value));

                int idx = 0;

                // SVGコマンドごとに処理
                switch (command)
                {
                    case "M": // MoveTo（絶対座標）
                        while (idx + 1 < args.Count)
                        {
                            currentPos = new Vector2(args[idx], args[idx + 1]);
                            startPoint = currentPos;
                            idx += 2;
                        }
                        lastControlPointSet = false;
                        break;

                    case "m": // MoveTo（相対座標）
                        while (idx + 1 < args.Count)
                        {
                            currentPos += new Vector2(args[idx], args[idx + 1]);
                            startPoint = currentPos;
                            idx += 2;
                        }
                        lastControlPointSet = false;
                        break;

                    case "L": // LineTo（絶対）
                        while (idx + 1 < args.Count)
                        {
                            Vector2 p = new Vector2(args[idx], args[idx + 1]);
                            points.Add(Normalize(currentPos));
                            points.Add(Normalize(p));
                            currentPos = p;
                            idx += 2;
                        }
                        lastControlPointSet = false;
                        break;

                    case "l": // LineTo（相対）
                        while (idx + 1 < args.Count)
                        {
                            Vector2 p = currentPos + new Vector2(args[idx], args[idx + 1]);
                            points.Add(Normalize(currentPos));
                            points.Add(Normalize(p));
                            currentPos = p;
                            idx += 2;
                        }
                        lastControlPointSet = false;
                        break;

                    case "H": // 水平線（絶対）
                        while (idx < args.Count)
                        {
                            Vector2 p = new Vector2(args[idx], currentPos.y);
                            points.Add(Normalize(currentPos));
                            points.Add(Normalize(p));
                            currentPos = p;
                            idx++;
                        }
                        lastControlPointSet = false;
                        break;

                    case "h": // 水平線（相対）
                        while (idx < args.Count)
                        {
                            Vector2 p = currentPos + new Vector2(args[idx], 0);
                            points.Add(Normalize(currentPos));
                            points.Add(Normalize(p));
                            currentPos = p;
                            idx++;
                        }
                        lastControlPointSet = false;
                        break;

                    case "V": // 垂直線（絶対）
                        while (idx < args.Count)
                        {
                            Vector2 p = new Vector2(currentPos.x, args[idx]);
                            points.Add(Normalize(currentPos));
                            points.Add(Normalize(p));
                            currentPos = p;
                            idx++;
                        }
                        lastControlPointSet = false;
                        break;

                    case "v": // 垂直線（相対）
                        while (idx < args.Count)
                        {
                            Vector2 p = currentPos + new Vector2(0, args[idx]);
                            points.Add(Normalize(currentPos));
                            points.Add(Normalize(p));
                            currentPos = p;
                            idx++;
                        }
                        lastControlPointSet = false;
                        break;

                    case "C": // 三次ベジェ曲線（絶対）
                        while (idx + 5 < args.Count)
                        {
                            Vector2 p0 = currentPos;
                            Vector2 p1 = new Vector2(args[idx], args[idx + 1]);
                            Vector2 p2 = new Vector2(args[idx + 2], args[idx + 3]);
                            Vector2 p3 = new Vector2(args[idx + 4], args[idx + 5]);
                            points.AddRange(SampleBezier(p0, p1, p2, p3));
                            currentPos = p3;
                            lastControlPoint = p2;
                            lastControlPointSet = true;
                            idx += 6;
                        }
                        break;

                    case "c": // 三次ベジェ曲線（相対）
                        while (idx + 5 < args.Count)
                        {
                            Vector2 p0 = currentPos;
                            Vector2 p1 = p0 + new Vector2(args[idx], args[idx + 1]);
                            Vector2 p2 = p0 + new Vector2(args[idx + 2], args[idx + 3]);
                            Vector2 p3 = p0 + new Vector2(args[idx + 4], args[idx + 5]);
                            points.AddRange(SampleBezier(p0, p1, p2, p3));
                            currentPos = p3;
                            lastControlPoint = p2;
                            lastControlPointSet = true;
                            idx += 6;
                        }
                        break;

                    case "S": // 平滑な三次ベジェ（絶対）
                        while (idx + 3 < args.Count)
                        {
                            Vector2 p0 = currentPos;
                            // 前回の制御点を使って対称制御点を計算
                            Vector2 control1 = (lastCommand == "C" || lastCommand == "c" || lastCommand == "S" || lastCommand == "s") && lastControlPointSet
                                ? p0 + (p0 - lastControlPoint)
                                : p0;

                            Vector2 control2 = new Vector2(args[idx], args[idx + 1]);
                            Vector2 p3 = new Vector2(args[idx + 2], args[idx + 3]);

                            points.AddRange(SampleBezier(p0, control1, control2, p3));
                            currentPos = p3;
                            lastControlPoint = control2;
                            lastControlPointSet = true;
                            idx += 4;
                        }
                        break;

                    case "s": // 平滑な三次ベジェ（相対）
                        while (idx + 3 < args.Count)
                        {
                            Vector2 p0 = currentPos;
                            Vector2 control1 = (lastCommand == "C" || lastCommand == "c" || lastCommand == "S" || lastCommand == "s") && lastControlPointSet
                                ? p0 + (p0 - lastControlPoint)
                                : p0;

                            Vector2 control2 = p0 + new Vector2(args[idx], args[idx + 1]);
                            Vector2 p3 = p0 + new Vector2(args[idx + 2], args[idx + 3]);

                            points.AddRange(SampleBezier(p0, control1, control2, p3));
                            currentPos = p3;
                            lastControlPoint = control2;
                            lastControlPointSet = true;
                            idx += 4;
                        }
                        break;

                    case "Z": // パスを閉じる
                    case "z":
                        points.Add(Normalize(currentPos));
                        points.Add(Normalize(startPoint));
                        currentPos = startPoint;
                        lastControlPointSet = false;
                        break;

                    default:
                        Debug.LogWarning($"未対応コマンド: {command}");
                        break;
                }

                lastCommand = command;
            }
        }
        catch (Exception e)
        {
            Debug.LogError("ParsePath エラー: " + e.Message);
        }

        return points;
    }

    // リストをシャッフル（ランダム並べ替え）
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
}
