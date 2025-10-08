using UnityEngine;                        // Unityの基本機能（GameObject, MonoBehaviourなど）
using System.Collections;                  // IEnumerator, コルーチン用
using System.Collections.Generic;          // List, Dictionaryなど
using System.Xml;                          // XML操作用（SVG読み込み）
using System;                              // 基本型、例外など
using System.Text.RegularExpressions;      // 正規表現（SVG path解析）
using TMPro;                               // TextMeshPro UI
using UnityEngine.UI;                      // UI要素（Text, Image）

public class KanjiStrokeImageGenerator : MonoBehaviour
{
    // SVGファイルが入っているフォルダのパス
    private const string svgPath = "/StreamingAssets/SVG/";

    // ストローク描画用 LineRenderer プレハブ
    [SerializeField] private LineRenderer lineRendererPrefab;

    // 描画用マテリアルを保持
    private Material sharedMaterial;

    // SVG座標をUnityに変換する倍率
    [SerializeField] private float scaleFactor = 3.0f;

   void Start()
{
    Shader shader = Shader.Find("Sprites/Default");  // ← こちらに変更
    if (shader == null)
    {
        Debug.LogError("Sprites/Default シェーダが見つかりません。");
        return;
    }
    sharedMaterial = new Material(shader);
}


    // 1文字の漢字に対応するSVGファイルパスを生成
    private string MakeSingleKanjiStrokePath(string kanji)
    {
        // 文字をUnicodeコードポイントに変換して16進文字列にする
        var code = $"{char.ConvertToUtf32(kanji, 0):X4}";
        Debug.Log($"kanji文字: {kanji}, Unicode: U+{code}");

        // ファイル名は "0xxxx.svg" の形式
        return $"{Application.dataPath + svgPath}0{code.ToLower()}.svg";
    }

    // 漢字1文字のSVGからストローク文字列リストを取得
    public List<string> LoadSingleKanjiStrokes(string kanji)
    {
        var path = MakeSingleKanjiStrokePath(kanji); // ファイルパス生成
        return LoadStrokeSVG(path);                  // SVG読み込みしてパス取得
    }

    // SVGファイルを読み込み、<path> タグの "d" 属性を抽出
    List<string> LoadStrokeSVG(string path)
    {
        Debug.Log(path);                           // デバッグ: 読み込みパス確認
        List<string> strokePaths = new List<string>();
        XmlDocument doc = new XmlDocument();
        doc.Load(path);                            // XMLとしてSVGを読み込む

        XmlNodeList paths = doc.GetElementsByTagName("path"); // <path>タグを取得

        foreach (XmlNode node in paths)
        {
            var dAttr = node.Attributes["d"];       // pathの座標情報
            var idAttr = node.Attributes["id"];     // pathのid属性

            // idに "-s" が含まれるものだけストロークとして抽出
            if (dAttr != null && idAttr != null && idAttr.Value.Contains("-s"))
                strokePaths.Add(dAttr.Value);      // "d"文字列を追加
        }

        return strokePaths;                         // ストローク文字列リストを返す
    }

    // SVG文字列リスト → Vector3リストに変換（正しい順 or ランダム順）
    public List<List<Vector3>> GenerateStrokePoints(List<string> strokes, bool correctOrder)
    {
        List<string> strokeCopy = new List<string>(strokes); // 元の順番は保持

        if (!correctOrder) ShuffleList(strokeCopy);         // 間違った順の場合はシャッフル

        List<List<Vector3>> strokePointsList = new List<List<Vector3>>();
        foreach (string d in strokeCopy)
        {
            strokePointsList.Add(ParsePath(d));             // SVG文字列 → Vector3リスト
        }
        return strokePointsList;
    }

    // 正しい順と間違った順を両方描画
    IEnumerator GenerateStrokeImages(List<string> strokes)
    {
        List<List<Vector3>> strokePointsList = new List<List<Vector3>>();
        foreach (string stroke in strokes)
            strokePointsList.Add(ParsePath(stroke));       // SVG文字列 → Vector3

        // ① 正しい書き順ラベル
        CreateOptionLabel(1, new Vector3(-1f, 0.5f, 0));
        yield return StartCoroutine(DrawCumulativeStrokes(strokePointsList, "kanji", new Vector3(0, 0, 0), Color.black));

        // ② ランダム順（間違った書き順）
        CreateOptionLabel(2, new Vector3(-1f, -2f, 0));
        List<List<Vector3>> shuffledPoints = new List<List<Vector3>>(strokePointsList);
        ShuffleList(shuffledPoints);                       // シャッフル
        yield return StartCoroutine(DrawCumulativeStrokes(shuffledPoints, "wrong_kanji", new Vector3(0, -2.5f, 0), Color.black));
    }

    // 複数ストロークを順に描画（徐々に積み重ねる）
    public IEnumerator DrawCumulativeStrokes(List<List<Vector3>> strokes, string prefix, Vector3 baseOffset, Color color)
    {
        for (int i = 1; i <= strokes.Count; i++)
        {
            GameObject parent = new GameObject($"{prefix}_{i}Strokes"); // i本までのまとめオブジェクト

            for (int j = 0; j < i; j++)
            {
                GameObject strokeObj = new GameObject($"{prefix}Stroke{j + 1}");
                strokeObj.transform.SetParent(parent.transform, false);

                var lr = Instantiate(lineRendererPrefab, strokeObj.transform); // LineRenderer生成
                var points = strokes[j];

                lr.positionCount = points.Count;
                lr.SetPositions(points.ToArray());    // 線の座標を設定
                lr.useWorldSpace = false;            // 親オブジェクト基準
                lr.numCornerVertices = 10;           // 角を滑らかに
                lr.numCapVertices = 10;              // 線端を丸く
                lr.startWidth = lr.endWidth = 0.15f;
                lr.startColor = lr.endColor = color;
                lr.material = sharedMaterial;       // 共有マテリアル使用
            }

            parent.transform.SetParent(transform, false);
            parent.transform.localPosition = new Vector3(i * 2.5f, baseOffset.y, baseOffset.z); // 配置

            yield return null; // 1フレーム待つ
        }
    }

    // 「①②…」の丸数字ラベル作成
    public void CreateOptionLabel(int number, Vector3 position)
    {
        GameObject labelObj = new GameObject($"OptionLabel_{number}");
        labelObj.transform.SetParent(transform, false);
        labelObj.transform.localPosition = position;

        var text = labelObj.AddComponent<TextMesh>();
        text.text = GetCircledNumber(number); // 丸数字文字列
        text.fontSize = 100;
        text.characterSize = 0.15f;
        text.color = Color.black;
        text.anchor = TextAnchor.MiddleLeft;
    }

    // 数字 → 丸数字に変換（①〜⑳）
    string GetCircledNumber(int number)
    {
        if (number >= 1 && number <= 20)
            return ((char)('\u2460' + number - 1)).ToString();
        return number.ToString();
    }

    // 1文字の漢字を描画（正しい/間違った順）
    public void GenerateSingleKanji(string kanji, bool correctOrder)
    {
        List<string> strokes = LoadSingleKanjiStrokes(kanji); // SVG → 文字列
        List<List<Vector3>> strokePointsList = new List<List<Vector3>>();

        foreach (string stroke in strokes)
            strokePointsList.Add(ParsePath(stroke));           // SVG → Vector3

        if (!correctOrder)
            ShuffleList(strokePointsList);

        // 以前の描画を削除
        foreach (Transform child in transform)
            Destroy(child.gameObject);

        StartCoroutine(GenerateStrokeImages(strokes));         // 描画開始
    }

    // SVG座標をUnity座標に変換して中央寄せ
    Vector3 Normalize(Vector2 p)
    {
        float size = 109f;                               // SVGの基準サイズ
        float x = (p.x - size / 2f) / size * scaleFactor;
        float y = -(p.y - size / 2f) / size * scaleFactor; // Y軸反転
        return new Vector3(x, y, 0);
    }

    // 三次ベジェ曲線を一定間隔でサンプリング
    List<Vector3> SampleBezier(Vector2 p0, Vector2 p1, Vector2 p2, Vector2 p3, int segments = 30)
    {
        List<Vector3> sampledPoints = new List<Vector3>();
        for (int i = 0; i <= segments; i++)
        {
            float t = i / (float)segments;      // 0〜1
            float mt = 1 - t;
            Vector2 point = mt * mt * mt * p0 +
                            3 * mt * mt * t * p1 +
                            3 * mt * t * t * p2 +
                            t * t * t * p3;       // 三次ベジェ式
            sampledPoints.Add(Normalize(point));   // Unity座標に変換
        }
        return sampledPoints;
    }

    // SVG path文字列をVector3リストに変換（M,L,H,V,C,S,Z）
    List<Vector3> ParsePath(string d)
    {
        List<Vector3> points = new List<Vector3>();
        try
        {
            // コマンドと引数に分解
            MatchCollection matches = Regex.Matches(d, @"([MmLlHhVvCcSsZz])([^MmLlHhVvCcSsZz]*)");

            Vector2 currentPos = Vector2.zero;    // 現在座標
            Vector2 startPoint = Vector2.zero;    // パス開始点（Zで戻る用）
            Vector2 lastControlPoint = Vector2.zero; // 前回の制御点（S/s用）
            bool lastControlPointSet = false;
            string lastCommand = "";

            foreach (Match match in matches)
            {
                string command = match.Groups[1].Value;       // コマンド文字
                string argsStr = match.Groups[2].Value.Trim();// 引数文字列
                List<float> args = new List<float>();

                foreach (Match m in Regex.Matches(argsStr, @"-?\d+\.?\d*"))
                    args.Add(float.Parse(m.Value));           // 引数をfloat化

                int idx = 0;

                // M: MoveTo 絶対座標
                if (command == "M")
                {
                    while (idx + 1 < args.Count)
                    {
                        currentPos = new Vector2(args[idx], args[idx + 1]);
                        startPoint = currentPos;             // 開始点設定
                        idx += 2;
                    }
                    lastControlPointSet = false;
                }
                // m: MoveTo 相対座標
                else if (command == "m")
                {
                    while (idx + 1 < args.Count)
                    {
                        currentPos += new Vector2(args[idx], args[idx + 1]);
                        startPoint = currentPos;
                        idx += 2;
                    }
                    lastControlPointSet = false;
                }
                // L: LineTo 絶対座標
                else if (command == "L")
                {
                    while (idx + 1 < args.Count)
                    {
                        Vector2 p = new Vector2(args[idx], args[idx + 1]);
                        points.Add(Normalize(currentPos));
                        points.Add(Normalize(p));
                        currentPos = p;
                        idx += 2;
                    }
                    lastControlPointSet = false;
                }
                // l: LineTo 相対座標
                else if (command == "l")
                {
                    while (idx + 1 < args.Count)
                    {
                        Vector2 p = currentPos + new Vector2(args[idx], args[idx + 1]);
                        points.Add(Normalize(currentPos));
                        points.Add(Normalize(p));
                        currentPos = p;
                        idx += 2;
                    }
                    lastControlPointSet = false;
                }
                // H: 水平線 絶対座標
                else if (command == "H")
                {
                    while (idx < args.Count)
                    {
                        Vector2 p = new Vector2(args[idx], currentPos.y);
                        points.Add(Normalize(currentPos));
                        points.Add(Normalize(p));
                        currentPos = p;
                        idx++;
                    }
                    lastControlPointSet = false;
                }
                // h: 水平線 相対座標
                else if (command == "h")
                {
                    while (idx < args.Count)
                    {
                        Vector2 p = currentPos + new Vector2(args[idx], 0);
                        points.Add(Normalize(currentPos));
                        points.Add(Normalize(p));
                        currentPos = p;
                        idx++;
                    }
                    lastControlPointSet = false;
                }
                // V: 垂直線 絶対座標
                else if (command == "V")
                {
                    while (idx < args.Count)
                    {
                        Vector2 p = new Vector2(currentPos.x, args[idx]);
                        points.Add(Normalize(currentPos));
                        points.Add(Normalize(p));
                        currentPos = p;
                        idx++;
                    }
                    lastControlPointSet = false;
                }
                // v: 垂直線 相対座標
                else if (command == "v")
                {
                    while (idx < args.Count)
                    {
                        Vector2 p = currentPos + new Vector2(0, args[idx]);
                        points.Add(Normalize(currentPos));
                        points.Add(Normalize(p));
                        currentPos = p;
                        idx++;
                    }
                    lastControlPointSet = false;
                }
                // C: 三次ベジェ 絶対座標
                else if (command == "C")
                {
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
                }
                // c: 三次ベジェ 相対座標
                else if (command == "c")
                {
                    while (idx + 5 < args.Count)
                    {
                        Vector2 p0 = currentPos;
                        Vector2 p1 = currentPos + new Vector2(args[idx], args[idx + 1]);
                        Vector2 p2 = currentPos + new Vector2(args[idx + 2], args[idx + 3]);
                        Vector2 p3 = currentPos + new Vector2(args[idx + 4], args[idx + 5]);
                        points.AddRange(SampleBezier(p0, p1, p2, p3));
                        currentPos = p3;
                        lastControlPoint = p2;
                        lastControlPointSet = true;
                        idx += 6;
                    }
                }
                // S: スムーズ三次ベジェ 絶対座標
                else if (command == "S")
                {
                    while (idx + 3 < args.Count)
                    {
                        Vector2 p0 = currentPos;
                        Vector2 p1 = lastControlPointSet ? 2 * currentPos - lastControlPoint : currentPos;
                        Vector2 p2 = new Vector2(args[idx], args[idx + 1]);
                        Vector2 p3 = new Vector2(args[idx + 2], args[idx + 3]);
                        points.AddRange(SampleBezier(p0, p1, p2, p3));
                        currentPos = p3;
                        lastControlPoint = p2;
                        lastControlPointSet = true;
                        idx += 4;
                    }
                }
                // s: スムーズ三次ベジェ 相対座標
                else if (command == "s")
                {
                    while (idx + 3 < args.Count)
                    {
                        Vector2 p0 = currentPos;
                        Vector2 p1 = lastControlPointSet ? 2 * currentPos - lastControlPoint : currentPos;
                        Vector2 p2 = currentPos + new Vector2(args[idx], args[idx + 1]);
                        Vector2 p3 = currentPos + new Vector2(args[idx + 2], args[idx + 3]);
                        points.AddRange(SampleBezier(p0, p1, p2, p3));
                        currentPos = p3;
                        lastControlPoint = p2;
                        lastControlPointSet = true;
                        idx += 4;
                    }
                }
                // Z/z: パス閉じる
                else if (command == "Z" || command == "z")
                {
                    points.Add(Normalize(currentPos));
                    points.Add(Normalize(startPoint));
                    currentPos = startPoint;
                    lastControlPointSet = false;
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

    // リストをランダム順にシャッフル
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
