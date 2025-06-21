using UnityEngine;
using System.Collections;
using System.Collections.Generic;
using System.Xml;
using System;
using System.Text.RegularExpressions;
using System.Text;
using TMPro;
using UnityEngine.UI;

/// <summary>
/// SVGファイルから漢字のストローク（筆順）を抽出し、LineRendererで描画するクラス
/// </summary>
public class KanjiStrokeImageGenerator : MonoBehaviour
{
    private const string svgPath = "/TechC/JPQ/SVG/"; // SVGファイルが置かれている相対パス

    public string kanji = "様"; // 表示対象の漢字（1文字）

    public LineRenderer lineRendererPrefab;   // ストローク描画に使うLineRendererプレハブ

    private Material sharedMaterial; // 全ストローク共通のマテリアル（透過UI用）

    void Start()
    {
        sharedMaterial = new Material(Shader.Find("UI/Unlit/Transparent")); // マテリアル初期化

        try
        {
            // 起動時の自動読み込みは現在コメントアウト
             List<string> strokes = LoadSingleKanjiStrokes(kanji);
             StartCoroutine(GenerateStrokeImages(strokes));
        }
        catch (Exception e)
        {
            Debug.LogError($"SVG読み込みエラー: {e.Message}");
        }
    }

    /// <summary>
    /// 指定漢字のUnicodeからSVGファイルのフルパスを生成する
    /// </summary>
    private string MakeSingleKanjiStrokePath(string kanji)
    {
        var encoder = new UnicodeEncoding(true, false);
        var code = $"{char.ConvertToUtf32(kanji, 0):X4}"; // 例：様 → 6A23
        Debug.Log($"kanji文字: {kanji}, Unicode: U+{code}");

        return $"{Application.dataPath + svgPath}0{code.ToLower()}.svg"; // 実際のファイル名に対応（例：06a23.svg）
    }

    /// <summary>
    /// 漢字からSVGファイルを読み、ストローク情報を取得
    /// </summary>
    List<string> LoadSingleKanjiStrokes(string kanji)
    {
        var path = MakeSingleKanjiStrokePath(kanji);
        return LoadStrokeSVG(path);
    }

    /// <summary>
    /// SVGファイルから <path d="..."/> の d属性を全て抽出する
    /// </summary>
    List<string> LoadStrokeSVG(string path)
    {
        Debug.Log(path);
        List<string> strokePaths = new List<string>();
        XmlDocument doc = new XmlDocument();
        doc.Load(path); // SVGファイル読み込み

        XmlNodeList paths = doc.GetElementsByTagName("path"); // 全てのpath要素取得

        foreach (XmlNode node in paths)
        {
            var dAttr = node.Attributes["d"]; // d属性（パス）を取得
            if (dAttr != null)
            {
                strokePaths.Add(dAttr.Value);
            }
        }
        return strokePaths;
    }

    /// <summary>
    /// 与えられたストローク情報を LineRenderer で順に描画（正しい順と間違った順）
    /// </summary>
    IEnumerator GenerateStrokeImages(List<string> strokes)
    {
        // d属性のSVGパスを座標リストに変換
        List<List<Vector3>> strokePointsList = new List<List<Vector3>>();
        foreach (string stroke in strokes)
        {
            strokePointsList.Add(ParseMAndCPath(stroke));
        }

        // 正しい書き順で描画（黒）
        CreateOptionLabel(1, new Vector3(0.5f, -0.5f, 0));
        yield return StartCoroutine(DrawCumulativeStrokes(strokePointsList, "kanji", new Vector3(0, 0, 0), Color.black));

        // 間違った順（ランダム）で描画（黒）
        CreateOptionLabel(2, new Vector3(0.5f, -3f, 0));
        List<List<Vector3>> shuffledPoints = new List<List<Vector3>>(strokePointsList);
        ShuffleList(shuffledPoints);
        yield return StartCoroutine(DrawCumulativeStrokes(shuffledPoints, "wrong_kanji", new Vector3(0, -2.5f, 0), Color.black));
    }

    /// <summary>
    /// ストロークを1画ずつ累積で描画（正解・ランダム共通）
    /// </summary>
    IEnumerator DrawCumulativeStrokes(List<List<Vector3>> strokes, string prefix, Vector3 baseOffset, Color color)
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
                lr.startWidth = lr.endWidth = 0.07f;
                lr.startColor = lr.endColor = Color.black;

                lr.material = sharedMaterial;
                lr.material.color = color;

            }

            parent.transform.SetParent(transform, false);
            parent.transform.localPosition = new Vector3(i * 2.0f, baseOffset.y, baseOffset.z); // 位置ずらし

            yield return null; // 次のフレームへ
        }
    }
    /// <summary>
    /// 選択肢の左に番号ラベル（①、②など）を表示する
    /// </summary>
    void CreateOptionLabel(int number, Vector3 position)
    {
        GameObject labelObj = new GameObject($"OptionLabel_{number}");
        labelObj.transform.SetParent(transform, false);
        labelObj.transform.localPosition = position;

        var text = labelObj.AddComponent<TextMesh>();
        text.text = GetCircledNumber(number);
        text.fontSize = 80;
        text.characterSize = 0.15f;
        text.color = Color.black;
        text.anchor = TextAnchor.MiddleLeft;
    }

    /// <summary>
    /// 1 → ①、2 → ② などの丸数字を返す（1〜20対応）
    /// </summary>
    string GetCircledNumber(int number)
    {
        if (number >= 1 && number <= 20)
        {
            return ((char)('\u2460' + number - 1)).ToString();
        }
        return number.ToString();
    }


    /// <summary>
    /// 外部から呼び出して、1つの漢字を描画（正しい順 or ランダム順）
    /// </summary>
    public void GenerateSingleKanji(string kanji, bool correctOrder)
    {
        List<string> strokes = LoadSingleKanjiStrokes(kanji); // d属性を取得
        List<List<Vector3>> strokePointsList = new List<List<Vector3>>();

        foreach (string stroke in strokes)
        {
            strokePointsList.Add(ParseMAndCPath(stroke));
        }

        if (!correctOrder)
        {
            ShuffleList(strokePointsList);
        }

        foreach (Transform child in transform)
        {
            Destroy(child.gameObject); // 古い描画を削除
        }

        // 実際の描画処理
        StartCoroutine(GenerateStrokeImages(strokes));
    }

    /// <summary>
    /// SVGのd属性からパス（ベジェ曲線）を解析し、点のリストに変換
    /// </summary>
    List<Vector3> ParseMAndCPath(string d)
    {
        List<Vector3> points = new List<Vector3>();

        try
        {
            MatchCollection matches = Regex.Matches(d, @"-?\d+(\.\d+)?"); // 全数値を抽出

            if (matches.Count < 2)
            {
                Debug.LogWarning("座標データが不足しています。");
                return points;
            }

            int idx = 0;
            float startX = float.Parse(matches[idx++].Value);
            float startY = float.Parse(matches[idx++].Value);
            Vector2 currentPos = new Vector2(startX, startY);

            points.Add(new Vector3(currentPos.x / 100f, -currentPos.y / 100f, 0)); // 開始点（上下反転）

            while (idx + 5 < matches.Count)
            {
                Vector2 p0 = currentPos;
                Vector2 p1 = p0 + new Vector2(float.Parse(matches[idx++].Value), float.Parse(matches[idx++].Value));
                Vector2 p2 = p0 + new Vector2(float.Parse(matches[idx++].Value), float.Parse(matches[idx++].Value));
                Vector2 p3 = p0 + new Vector2(float.Parse(matches[idx++].Value), float.Parse(matches[idx++].Value));

                int segments = 10;

                // ベジェ曲線を10分割して線にする
                for (int i = 1; i <= segments; i++)
                {
                    float t = i / (float)segments;
                    float mt = 1 - t;

                    Vector2 point =
                        mt * mt * mt * p0 +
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

    /// <summary>
    /// リストの順序をランダムに並び替える（Fisher–Yatesアルゴリズム）
    /// </summary>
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

// =======================
// 以下は今回省略された未使用コード群（必要に応じて復活可能）
// =======================

/*
【未使用①】StrokeNumberedRenderer クラス（ストロークに番号を振る補助クラス）
- 使用されていないが、番号付きのストローク表示を行いたい場合に活用可能
- DrawStrokesWithNumbers() という表示用メソッドあり

【未使用②】CreateStrokeWithLabel() メソッド（ストロークに TextMeshPro で番号ラベルをつける）
- GenerateStrokeImages などからは現在呼ばれていない
- 番号付きUIラベルが必要な場合には活用できる

【未使用③】GenerateSingleKanji() 内の LineRenderer 直接生成ブロック
- 一度 Destroy → すぐ LineRenderer 生成の旧ロジック
- 現在は GenerateStrokeImages() に統一されており、不要になった

【未使用④】Start() 内部の呼び出し部分（コメントアウト済）
- kanji文字を即時描画する処理がコメントアウトされている
- 動的生成を外部から呼び出す構成にしているため一旦無効化
*/


}
