using UnityEngine;
using System.Collections;
using System.Collections.Generic;
using System.Xml;
using System;
using System.Text.RegularExpressions;
using TMPro;
using UnityEngine.UI;

/// <summary>
/// SVGファイルから漢字のストローク（筆順）を抽出し、LineRendererで描画するクラス
/// </summary>
public class KanjiStrokeImageGenerator : MonoBehaviour
{
    // SVGファイルの置き場（Assetsフォルダの中の相対パス）
    private const string svgPath = "/TechC/JPQ/SVG/";

    // 表示したい漢字（1文字）
    public string kanji = "様";

    // ストロークを描画するためのLineRendererのプレハブ（インスペクタから設定）
    public LineRenderer lineRendererPrefab;

    // ストローク描画用に共通で使うマテリアル（透明UI向け）
    private Material sharedMaterial;

    // ストロークのスケール倍率（大きさ調整用）
    public float scaleFactor = 3.0f;

    void Start()
    {
        // UI用の透過シェーダーでマテリアルを作成
        sharedMaterial = new Material(Shader.Find("UI/Unlit/Transparent"));
    }

    /// <summary>
    /// 漢字のUnicodeコードポイントから対応するSVGファイルのパスを作成する
    /// 例：「様」→ Unicode 0x6A23 → "06a23.svg"
    /// </summary>
    /// <param name="kanji">漢字1文字</param>
    /// <returns>SVGファイルのフルパス</returns>
    private string MakeSingleKanjiStrokePath(string kanji)
    {
        // 漢字のUnicodeコードを16進4桁で取得
        var code = $"{char.ConvertToUtf32(kanji, 0):X4}";
        Debug.Log($"kanji文字: {kanji}, Unicode: U+{code}");
        // Application.dataPathはAssetsフォルダのフルパス、ここにsvgPathとファイル名を結合
        return $"{Application.dataPath + svgPath}0{code.ToLower()}.svg";
    }

    /// <summary>
    /// 指定漢字のSVGファイルを読み込み、全ストロークのd属性を取得する
    /// </summary>
    /// <param name="kanji">漢字1文字</param>
    /// <returns>d属性（パス情報）のリスト</returns>
    List<string> LoadSingleKanjiStrokes(string kanji)
    {
        var path = MakeSingleKanjiStrokePath(kanji);
        return LoadStrokeSVG(path);
    }

    /// <summary>
    /// SVGファイルを読み込み、pathタグのd属性を全て抽出する
    /// </summary>
    /// <param name="path">SVGファイルパス</param>
    /// <returns>d属性のリスト</returns>
    List<string> LoadStrokeSVG(string path)
    {
        Debug.Log(path);
        List<string> strokePaths = new List<string>();

        // XmlDocumentでSVGファイルを読み込み
        XmlDocument doc = new XmlDocument();
        doc.Load(path);

        // pathタグを全部取得
        XmlNodeList paths = doc.GetElementsByTagName("path");

        foreach (XmlNode node in paths)
        {
            // pathタグのd属性を取得
            var dAttr = node.Attributes["d"];
            if (dAttr != null)
            {
                // d属性の値（パス文字列）をリストに追加
                strokePaths.Add(dAttr.Value);
            }
        }
        return strokePaths;
    }

    /// <summary>
    /// ストロークのd属性リストを受け取り、LineRendererで描画を開始するコルーチン
    /// </summary>
    /// <param name="strokes">d属性のリスト</param>
    IEnumerator GenerateStrokeImages(List<string> strokes)
    {
        // 各ストロークの座標リストを格納するリスト
        List<List<Vector3>> strokePointsList = new List<List<Vector3>>();

        // それぞれのd属性をパースして座標列に変換
        foreach (string stroke in strokes)
        {
            strokePointsList.Add(ParsePath(stroke)); // ParsePathメソッドでSVGパスを座標に変換
        }

        // 「正しい順」のストローク描画用ラベル作成（①）
        CreateOptionLabel(1, new Vector3(0.5f, -0.5f, 0));

        // 正しい順でストロークを累積描画
        yield return StartCoroutine(DrawCumulativeStrokes(strokePointsList, "kanji", new Vector3(0, 0, 0), Color.black));

        // 「間違った順」のストローク描画用ラベル作成（②）
        CreateOptionLabel(2, new Vector3(0.5f, -3f, 0));

        // ストロークの順序をシャッフルして間違った順を作成
        List<List<Vector3>> shuffledPoints = new List<List<Vector3>>(strokePointsList);
        ShuffleList(shuffledPoints);

        // 間違った順でストロークを累積描画（下にずらす）
        yield return StartCoroutine(DrawCumulativeStrokes(shuffledPoints, "wrong_kanji", new Vector3(0, -2.5f, 0), Color.black));
    }

    /// <summary>
    /// ストロークを1画ずつ累積描画するコルーチン
    /// 1画目だけ→1画目+2画目→1～3画目…という感じで増やしていく
    /// </summary>
    /// <param name="strokes">座標リストのリスト</param>
    /// <param name="prefix">生成オブジェクトの名前接頭辞</param>
    /// <param name="baseOffset">全体の位置オフセット</param>
    /// <param name="color">描画色</param>
    IEnumerator DrawCumulativeStrokes(List<List<Vector3>> strokes, string prefix, Vector3 baseOffset, Color color)
    {
        for (int i = 1; i <= strokes.Count; i++)
        {
            // i画目までのストロークをまとめる親オブジェクトを作成
            GameObject parent = new GameObject($"{prefix}_{i}Strokes");

            for (int j = 0; j < i; j++)
            {
                // それぞれのストローク用オブジェクトを作成し、親にセット
                GameObject strokeObj = new GameObject($"{prefix}Stroke{j + 1}");
                strokeObj.transform.SetParent(parent.transform, false);

                // LineRendererをプレハブから生成
                var lr = Instantiate(lineRendererPrefab, strokeObj.transform);
                var points = strokes[j]; // ストロークの座標リスト

                // 点の数を設定して位置をセット
                lr.positionCount = points.Count;
                lr.SetPositions(points.ToArray());
                lr.useWorldSpace = false; // ローカル座標で描画

                // 見た目の調整（角丸）
                lr.numCornerVertices = 10;
                lr.numCapVertices = 10;

                // 線の太さ
                lr.startWidth = lr.endWidth = 0.15f;

                // 線の色（スタート・エンド両方）
                lr.startColor = lr.endColor = color;

                // マテリアル設定（透明対応）
                lr.material = sharedMaterial;
            }

            // 親オブジェクトをこのスクリプトのオブジェクトの子にセット
            parent.transform.SetParent(transform, false);

            // x方向にずらして重ならないように配置
            parent.transform.localPosition = new Vector3(i * 2.0f, baseOffset.y, baseOffset.z);

            // 1フレーム待つ（重くならないように）
            yield return null;
        }
    }

    /// <summary>
    /// ストローク選択肢の左に丸数字ラベルを表示するためのメソッド
    /// </summary>
    /// <param name="number">数字（1,2,3…）</param>
    /// <param name="position">表示位置</param>
    void CreateOptionLabel(int number, Vector3 position)
    {
        GameObject labelObj = new GameObject($"OptionLabel_{number}");
        labelObj.transform.SetParent(transform, false);
        labelObj.transform.localPosition = position;

        // TextMeshで丸数字を表示
        var text = labelObj.AddComponent<TextMesh>();

        // 丸数字を文字列で取得
        text.text = GetCircledNumber(number);

        text.fontSize = 100;          // フォントサイズ大きめ
        text.characterSize = 0.15f;   // 文字の大きさ調整
        text.color = Color.black;     // 黒色
        text.anchor = TextAnchor.MiddleLeft; // 左寄せ中央揃え
    }

    /// <summary>
    /// 数字を丸数字（①〜⑳）に変換する
    /// </summary>
    /// <param name="number">1～20の数字</param>
    /// <returns>丸数字文字列</returns>
    string GetCircledNumber(int number)
    {
        if (number >= 1 && number <= 20)
        {
            // Unicodeの丸数字は「①」がU+2460から連続している
            return ((char)('\u2460' + number - 1)).ToString();
        }
        return number.ToString(); // 範囲外はそのまま数字を返す
    }

    /// <summary>
    /// 外部から呼び出して1文字の漢字をストローク表示
    /// correctOrder: true=正しい書き順、false=ランダムにシャッフル
    /// </summary>
    /// <param name="kanji">漢字1文字</param>
    /// <param name="correctOrder">正しい順かどうか</param>
    public void GenerateSingleKanji(string kanji, bool correctOrder)
    {
        // SVGのd属性リストを取得
        List<string> strokes = LoadSingleKanjiStrokes(kanji);

        // 各ストロークの座標リストを格納
        List<List<Vector3>> strokePointsList = new List<List<Vector3>>();

        foreach (string stroke in strokes)
        {
            strokePointsList.Add(ParsePath(stroke)); // d属性文字列を座標に変換
        }

        // 正しい順でなければ座標リストをシャッフル（間違った順の表示用）
        if (!correctOrder)
        {
            ShuffleList(strokePointsList);
        }

        // 既存の描画オブジェクトを全部削除してクリア
        foreach (Transform child in transform)
        {
            Destroy(child.gameObject);
        }

        // 描画コルーチン開始
        StartCoroutine(GenerateStrokeImages(strokes));
    }

    /// <summary>
    /// SVGの座標系からUnityのローカル座標系に変換・中心化・スケーリング
    /// SVGのviewBoxサイズは109x109で想定
    /// </summary>
    /// <param name="p">SVG座標</param>
    /// <returns>Unity座標（Z=0）</returns>
    Vector3 Normalize(Vector2 p)
    {
        float size = 109f; // SVG viewBoxの基準サイズ
        // Xは中央を0にして-0.5～0.5の範囲に正規化しscaleFactorで拡大
        float x = (p.x - size / 2f) / size * scaleFactor;
        // YはSVGの座標系が上下逆なので反転して正規化＋拡大
        float y = -(p.y - size / 2f) / size * scaleFactor;
        return new Vector3(x, y, 0);
    }

    /// <summary>
    /// SVGパスのd属性文字列を解析し、座標リストに変換する
    /// 対応コマンドは
    /// M: 絶対移動,
    /// C: 絶対3次ベジェ曲線,
    /// c: 相対3次ベジェ曲線
    /// </summary>
    /// <param name="d">SVGのd属性文字列</param>
    /// <returns>座標リスト</returns>
    List<Vector3> ParsePath(string d)
    {
        List<Vector3> points = new List<Vector3>();

        try
        {
            // M, C, cのコマンドと引数のペアを正規表現で抽出
            MatchCollection matches = Regex.Matches(d, @"([MCc])([^MCc]+)");

            Vector2 currentPos = Vector2.zero; // 現在位置（初期は0,0）

            foreach (Match match in matches)
            {
                string command = match.Groups[1].Value;      // コマンド文字
                string argsStr = match.Groups[2].Value.Trim(); // 引数文字列（空白除去）

                // 引数をすべてfloatに変換してリスト化
                List<float> args = new List<float>();
                foreach (Match m in Regex.Matches(argsStr, @"-?\d+\.?\d*"))
                {
                    args.Add(float.Parse(m.Value));
                }

                int idx = 0;

                if (command == "M")
                {
                    // Mは絶対移動コマンド。座標ペアごとに現在位置を移動し、その点を追加
                    while (idx + 1 < args.Count)
                    {
                        currentPos = new Vector2(args[idx], args[idx + 1]);
                        points.Add(Normalize(currentPos));
                        idx += 2;
                    }
                }
                else if (command == "C")
                {
                    // Cは絶対座標の3次ベジェ曲線。6つずつ（3点×2座標）ベジェ曲線を描く
                    while (idx + 5 < args.Count)
                    {
                        Vector2 p0 = currentPos;                               // 始点（現在位置）
                        Vector2 p1 = new Vector2(args[idx], args[idx + 1]);   // 制御点1（絶対座標）
                        Vector2 p2 = new Vector2(args[idx + 2], args[idx + 3]); // 制御点2（絶対座標）
                        Vector2 p3 = new Vector2(args[idx + 4], args[idx + 5]); // 終点（絶対座標）

                        // ベジェ曲線を分割して座標点を追加
                        points.AddRange(SampleBezier(p0, p1, p2, p3));

                        currentPos = p3; // 現在位置を終点に更新
                        idx += 6;
                    }
                }
                else if (command == "c")
                {
                    // cは相対座標の3次ベジェ曲線。現在位置からのオフセットで座標を計算
                    while (idx + 5 < args.Count)
                    {
                        Vector2 p0 = currentPos;                               // 始点（現在位置）
                        Vector2 p1 = p0 + new Vector2(args[idx], args[idx + 1]);   // 制御点1（相対座標を絶対に変換）
                        Vector2 p2 = p0 + new Vector2(args[idx + 2], args[idx + 3]); // 制御点2
                        Vector2 p3 = p0 + new Vector2(args[idx + 4], args[idx + 5]); // 終点

                        // ベジェ曲線を分割して座標点を追加
                        points.AddRange(SampleBezier(p0, p1, p2, p3));

                        currentPos = p3; // 現在位置を終点に更新
                        idx += 6;
                    }
                }
                else
                {
                    Debug.LogWarning($"未対応コマンド: {command}");
                }
            }
        }
        catch (Exception e)
        {
            Debug.LogError("ParsePath エラー: " + e.Message);
        }

        return points;
    }

    /// <summary>
    /// 3次ベジェ曲線を指定分割数でサンプリングし、座標点リストを返す
    /// </summary>
    /// <param name="p0">始点</param>
    /// <param name="p1">制御点1</param>
    /// <param name="p2">制御点2</param>
    /// <param name="p3">終点</param>
    /// <param name="segments">分割数（デフォルト10）</param>
    /// <returns>分割された座標点リスト</returns>
    List<Vector3> SampleBezier(Vector2 p0, Vector2 p1, Vector2 p2, Vector2 p3, int segments = 10)
    {
        List<Vector3> sampledPoints = new List<Vector3>();

        // tを0～1まで均等に分割して計算
        for (int i = 0; i <= segments; i++)
        {
            float t = i / (float)segments;
            float mt = 1 - t;

            // 3次ベジェ曲線の公式
            Vector2 point =
                mt * mt * mt * p0 +
                3 * mt * mt * t * p1 +
                3 * mt * t * t * p2 +
                t * t * t * p3;

            sampledPoints.Add(Normalize(point)); // Unity座標に変換して追加
        }

        return sampledPoints;
    }

    /// <summary>
    /// リストの中身をランダムシャッフルする汎用メソッド
    /// Fisher-Yatesアルゴリズムを使用
    /// </summary>
    /// <typeparam name="T">リストの型</typeparam>
    /// <param name="list">シャッフルするリスト</param>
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
