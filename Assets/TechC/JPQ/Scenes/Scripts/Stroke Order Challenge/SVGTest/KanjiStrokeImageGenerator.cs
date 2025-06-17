using UnityEngine;
using UnityEngine.UI;
using System.Collections;
using System.Collections.Generic;
using System.Xml;
using System;
using System.Text.RegularExpressions;
using NUnit.Framework;
using UnityEngine.Animations;
using System.Text;

/// <summary>
/// SVGファイルから漢字のストローク（筆順）を抽出し、LineRendererで描画するクラス
/// </summary>
public class KanjiStrokeImageGenerator : MonoBehaviour
{
    public LineRenderer lineRendererPrefab;   // ストローク描画用のLineRendererプレハブ
    public string svgPath = "/TechC/JPQ/SVG/";     // 読み込むSVGファイルのパス

    private Material sharedMaterial;

    void Start()
    {
        sharedMaterial = new Material(Shader.Find("UI/Unlit/Transparent"));
        try
        {
            var path = Application.dataPath + svgPath;
            // SVGからd属性のパス（ストローク）を取得
            List<string> strokes = LoadStrokes(path);
            Debug.Log($"ストローク数: {strokes.Count}");

            // 各ストロークを順に描画
            StartCoroutine(GenerateStrokeImages(strokes));
        }
        catch (Exception e)
        {
            Debug.LogError($"SVG読み込みエラー: {e.Message}");
        }
    }

    /// <summary>
    /// SVGファイルから<path d="..."/>の"d"属性を抽出してリストにする
    /// </summary>
    List<string> LoadStrokes(string path)
    {
        List<string> strokePaths = new List<string>();
        XmlDocument doc = new XmlDocument();
        doc.Load(path);  // SVGファイルを読み込み

        XmlNodeList paths = doc.GetElementsByTagName("path");

        foreach (XmlNode node in paths)
        {
            var dAttr = node.Attributes["d"];
            if (dAttr != null)
            {
                strokePaths.Add(dAttr.Value); // d属性を抽出
            }
        }
        return strokePaths;
    }

    /// <summary>
    /// 各ストロークのパスをLineRendererで描画するコルーチン
    /// </summary>
    IEnumerator GenerateStrokeImages(List<string> strokes)
    {
        //各ストロークをパースして座標リスト化
        List<List<Vector3>> strokePointsList = new List<List<Vector3>>();
        foreach (string Stroke in strokes)

        {
            strokePointsList.Add(ParseMAndCPath(Stroke));// 1画ごとの座標を事前にパースして保存
        }


        // 1画目、1+2画目、1+2+3画目…と累積表示
        for (int i = 1; i <= strokePointsList.Count; i++)
        {
            GameObject parent = new GameObject($"kanji_{i}Strokes");//この段階の累積ストローク全体をまとめる親

            for (int j = 0; j < i; j++)//i本目まで描画
            {
                GameObject strokeOBj = new GameObject($"Stroke{j + 1}");
                strokeOBj.transform.SetParent(parent.transform, false);

                var lr = Instantiate(lineRendererPrefab, strokeOBj.transform);
                List<Vector3> points = strokePointsList[j];//j各目の座標を取得

                // LineRendererに座標を設定
                lr.positionCount = points.Count;
                lr.SetPositions(points.ToArray());

                // 描画のスタイルを設定
                lr.useWorldSpace = false;
                lr.numCornerVertices = 10;
                lr.numCapVertices = 10;
                lr.startWidth = 0.07f;
                lr.endWidth = 0.07f;
                lr.startColor = Color.black;
                lr.endColor = Color.black;

                lr.material = sharedMaterial;
                lr.material.color = Color.black;
            }


            //親ごと横にずらして並べて表示（i * 2.0f の間隔）
            parent.transform.SetParent(transform, false);
            parent.transform.localPosition = new Vector3(i * 2.0f, 0, 0);

            yield return null; //次フレームで続行
        }

        // ===== 間違ったランダム書き順の表示 =====
        List<List<Vector3>> shuffledPoints = new List<List<Vector3>>(strokePointsList);
        ShuffleList(shuffledPoints);

        for (int i = 1; i <= shuffledPoints.Count; i++)
        {
            GameObject parent = new GameObject($"wrong_kanji_{i}Strokes");// i本目までの間違いストロークをまとめる親

            for (int j = 0; j < i; j++) // 1〜i画目まで表示（ランダム順）
            {
                GameObject strokeObj = new GameObject($"WrongStroke{j + 1}");
                strokeObj.transform.SetParent(parent.transform, false);

                var lr = Instantiate(lineRendererPrefab, strokeObj.transform);
                List<Vector3> points = shuffledPoints[j];//ランダムなj番目のストローク


                lr.positionCount = points.Count;
                lr.SetPositions(points.ToArray());

                // 描画のスタイルを設定
                lr.useWorldSpace = false;
                lr.numCornerVertices = 10;
                lr.numCapVertices = 10;
                lr.startWidth = 0.07f;
                lr.endWidth = 0.07f;
                lr.startColor = Color.red;
                lr.endColor = Color.red;

                lr.material = sharedMaterial;
                lr.material.color = Color.red;
            }

            // 正しい書き順の隣に表示（例: +正しい側の幅 + 2.0f）
            parent.transform.SetParent(transform, false);
            parent.transform.localPosition = new Vector3(i * 2.0f, -2.5f, 0); //少し下に表示

            yield return null;//次フレームへ
        }
    }
    

    public void GenerateSingleKanji(string kanji, bool correctOrder)
{
        var encoder = new UnicodeEncoding(true, false);
        var bytes = encoder.GetBytes(kanji);
        Debug.Log($"kanji文字: {kanji}, Unicode: U+{char.ConvertToUtf32(kanji, 0):X4}");
        Debug.LogFormat("{0:x2}{1:x2}", bytes[0], bytes[1]);
       // Debug.Log(bytes.Length);
        // Debug.Log(
        //  string.Format("{0:x2}", bytes[0]) +
        // string.Format("{0:x2}", bytes[1]));        

        string svgFullPath = Application.dataPath + $"/TechC/JPQ/SVG/{kanji}.svg";
        List<string> strokes = LoadStrokes(svgFullPath);
    List<List<Vector3>> strokePointsList = new List<List<Vector3>>();

    foreach (string stroke in strokes)
    {
        strokePointsList.Add(ParseMAndCPath(stroke));
    }

    if (!correctOrder)
    {
        ShuffleList(strokePointsList);
    }

    // 既存の子オブジェクトを削除
    foreach (Transform child in transform)
    {
        Destroy(child.gameObject);
    }

    GameObject parent = new GameObject($"{kanji}_Strokes");
    parent.transform.SetParent(transform, false);

    foreach (var strokePoints in strokePointsList)
    {
        var strokeObj = new GameObject("Stroke");
        strokeObj.transform.SetParent(parent.transform, false);

        var lr = Instantiate(lineRendererPrefab, strokeObj.transform);
        lr.positionCount = strokePoints.Count;
        lr.SetPositions(strokePoints.ToArray());
        lr.useWorldSpace = false;
        lr.startWidth = lr.endWidth = 0.07f;
        lr.startColor = lr.endColor = correctOrder ? Color.black : Color.red;
        lr.material = new Material(Shader.Find("UI/Unlit/Transparent"));
        lr.material.color = correctOrder ? Color.black : Color.red;
    }
}

    
        /// <summary>
    /// リストをランダムにシャッフルする（Fisher–Yatesアルゴリズム）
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

    /// <summary>
    /// SVGパスデータのM（絶対移動）とc（相対ベジェ曲線）を解析して座標リストに変換
    /// </summary>
    List<Vector3> ParseMAndCPath(string d)
    {
        List<Vector3> points = new List<Vector3>();

        try
        {
            // 数値（負符号や小数含む）を正規表現ですべて抽出
            MatchCollection matches = Regex.Matches(d, @"-?\d+(\.\d+)?");

            if (matches.Count < 2)
            {
                Debug.LogWarning("座標データが不足しています。");
                return points;
            }

            int idx = 0;

            // 最初のMコマンドの絶対座標を取得
            float startX = float.Parse(matches[idx++].Value);
            float startY = float.Parse(matches[idx++].Value);
            Vector2 currentPos = new Vector2(startX, startY);

            // 最初の点を追加（Y軸反転に注意）
            points.Add(new Vector3(currentPos.x / 100f, -currentPos.y / 100f, 0));

            // 以降はc（相対ベジェ曲線）として処理
            while (idx + 5 < matches.Count)
            {
                Vector2 p0 = currentPos;

                // cの6数値を3点の相対座標として解釈
                Vector2 p1 = p0 + new Vector2(float.Parse(matches[idx++].Value), float.Parse(matches[idx++].Value));
                Vector2 p2 = p0 + new Vector2(float.Parse(matches[idx++].Value), float.Parse(matches[idx++].Value));
                Vector2 p3 = p0 + new Vector2(float.Parse(matches[idx++].Value), float.Parse(matches[idx++].Value));

                int segments = 10; // ベジェ曲線の分割数（滑らかさ）

                // ベジェ曲線を分割して座標を生成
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

                // 現在座標を更新（次のcの基準点）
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

