using UnityEngine;
using System.Collections;
using System.Collections.Generic;
using System.Xml;          // XML解析用
using System.Xml.XPath;    // XPath検索用
using System;
using System.Text.RegularExpressions; // SVGパス解析(Regex)用
using System.IO;           // ファイル読み書き用
using Path = System.IO.Path; // System.IO.Pathを明示

/// <summary>
/// SVGファイル(KanjiVG形式)を読み込み、漢字のストロークデータを生成・描画するクラス。
/// 漢字全体の取得機能と、部首のみをXPathで特定して抽出する機能を持つ。
/// </summary>
public class FKStrokeImageGenerator : MonoBehaviour
{
    #region Inspector Settings
    [Header("Drawing Settings")]
    [Tooltip("描画に使用するLineRendererのプレハブ")]
    [SerializeField] private LineRenderer lineRendererPrefab;

    [Tooltip("SVG座標からUnityワールド座標への変換倍率")]
    [SerializeField] private float scaleFactor = 3.0f;

    // LineRendererで共有するマテリアル
    private Material sharedMaterial;
    #endregion

    #region Unity Lifecycle
    void Awake()
    {
        // 描画用シェーダーのセットアップ
        Shader shader = Shader.Find("Sprites/Default");
        if (shader == null)
        {
            Debug.LogError("[FKStrokeImageGenerator] 'Sprites/Default' シェーダが見つかりません。");
            return;
        }
        // マテリアルを共有する LineRenderer の設定に必要
        sharedMaterial = new Material(shader);
    }

    /// <summary>
    /// 全ての描画オブジェクトを破棄します。
    /// </summary>
    public void ClearStrokes()
    {
        // 子オブジェクトをすべて破棄
        foreach (Transform child in transform)
        {
            Destroy(child.gameObject);
        }
    }
    #endregion

    #region 1. Path Generation (ファイルパス生成)

    /// <summary>
    /// 漢字文字から対応するSVGファイルのパスを生成します。
    /// </summary>
    public string MakeSingleKanjiStrokePath(string kanji)
    {
        // 文字をUTF-32のコードポイントに変換し、16進数小文字4桁の文字列にする
        var code = $"{char.ConvertToUtf32(kanji, 0):x4}";

        // KanjiVGのファイル命名規則 (0xxxx.svg) に従う
        var filename = $"0{code}.svg";

        // StreamingAssets/SVG/ フォルダ直下を参照するパスを作成
        // Unity Editor/Standalone では Application.streamingAssetsPath を使用
        return Path.Combine(Application.streamingAssetsPath, "SVG", filename);
    }

    #endregion

    #region 2. SVG Loading Strategy (ロード処理)

    /// <summary>
    /// 漢字全体のストローク（部首含むすべて）のSVGパス文字列リストをロードします。
    /// </summary>
    public List<string> LoadSingleKanjiStrokes(string kanji)
    {
        var path = MakeSingleKanjiStrokePath(kanji);
        return LoadFullKanjiSVG(path);
    }

    /// <summary>
    /// XPathを使用して「部首」として定義されているストロークのみを抽出してロードします。
    /// </summary>
    public List<List<Vector3>> LoadSingleKanjiRadicalStrokes(string kanjiName)
    {
        var path = MakeSingleKanjiStrokePath(kanjiName);
        // パス文字列を抽出してから点群に変換する
        List<string> radicalPaths = GetRadicalPathsFromSVG(path);
        List<List<Vector3>> radicalStrokes = new List<List<Vector3>>();
        foreach (var d in radicalPaths)
        {
            radicalStrokes.Add(ParsePath(d));
        }
        return radicalStrokes;
    }

    // ★★★ 追加メソッド ★★★
    /// <summary>
    /// 漢字全体のストロークから部首のストロークを除外し、残りのパス文字列リストをロードします。
    /// </summary>
    public List<string> LoadSingleKanjiNonRadicalStrokes(string kanji)
    {
        // 1. 漢字全体のストロークパスを取得
        List<string> fullStrokes = LoadSingleKanjiStrokes(kanji);

        // 2. 部首のストロークパスを取得
        List<string> radicalStrokes = GetRadicalPathsFromSVG(MakeSingleKanjiStrokePath(kanji));

        // 3. 差分を計算 (全体から部首を引く)
        // HashSetを使用して効率的に差分を計算します。
        HashSet<string> radicalSet = new HashSet<string>(radicalStrokes);
        List<string> nonRadicalStrokes = new List<string>();

        foreach (string strokePath in fullStrokes)
        {
            if (!radicalSet.Contains(strokePath))
            {
                nonRadicalStrokes.Add(strokePath);
            }
        }

        if (nonRadicalStrokes.Count == fullStrokes.Count)
        {
            Debug.LogWarning($"[FKStrokeImageGenerator] '{kanji}' の部首ストロークが検出されませんでした。全体がそのまま表示されます。");
        }

        return nonRadicalStrokes;
    }
    // ★★★ 追加メソッド 終了 ★★★

    /// <summary>
    /// ファイルから漢字全体のパスデータ(d属性)を読み込みます。
    /// </summary>
    private List<string> LoadFullKanjiSVG(string path)
    {
        List<string> strokePaths = new List<string>();
        // ... (実装は変更なし) ...
        if (!File.Exists(path))
        {
            Debug.LogError($"[LoadFullKanjiSVG] ファイルが見つかりません: {path}");
            return strokePaths;
        }

        try
        {
            XmlDocument doc = new XmlDocument();
            doc.Load(path);
            XmlNodeList paths = doc.GetElementsByTagName("path");

            foreach (XmlNode node in paths)
            {
                var dAttr = node.Attributes["d"];
                var idAttr = node.Attributes["id"];

                // KanjiVGデータ形式に基づき、Strokeデータ(-sが含まれるID)を抽出
                if (dAttr != null && idAttr != null && idAttr.Value.Contains("-s"))
                {
                    strokePaths.Add(dAttr.Value);
                }
            }
        }
        catch (Exception e)
        {
            Debug.LogError($"[LoadFullKanjiSVG] 読み込みエラー ({path}): {e.Message}");
        }

        return strokePaths;
    }

    /// <summary>
    /// XMLノードを全探索して部首のパス文字列を抽出します。（LoadSingleKanjiNonRadicalStrokes用）
    /// </summary>
    private List<string> GetRadicalPathsFromSVG(string path)
    {
        HashSet<string> uniqueStrokePaths = new HashSet<string>();

        // パスの統一
        string unifiedPath = path.Replace('/', Path.DirectorySeparatorChar)
                             .Replace('\\', Path.DirectorySeparatorChar);

        if (!File.Exists(unifiedPath))
        {
            Debug.LogError($"[GetRadicalPathsFromSVG] ファイルが見つかりません: {unifiedPath}");
            return new List<string>();
        }

        try
        {
            // XMLロード
            string xmlText = File.ReadAllText(unifiedPath);
            XmlDocument doc = new XmlDocument();
            doc.LoadXml(xmlText);

            // ロジック 1: radical属性によるグループ検索
            XmlNodeList allGroups = doc.GetElementsByTagName("g");

            foreach (XmlNode group in allGroups)
            {
                foreach (XmlAttribute attr in group.Attributes)
                {
                    if (attr.LocalName == "radical")
                    {
                        string val = attr.Value;
                        // 部首と認定される属性値 ('general' | 'tradit' | 'nelson' など) 
                        if (val == "general" || val == "tradit" || val == "nelson" || !string.IsNullOrEmpty(val))
                        {
                            CollectPathsRecursive(group, uniqueStrokePaths);
                            // 最初の部首グループが見つかった時点で処理を終了してもOK（複数の部首は稀なケースのため）
                            goto RadicalFound;
                        }
                    }
                }
            }

            // ロジック 2: フォールバック (ID検索)
            Debug.LogWarning($"[SVG Loader] ファイル {Path.GetFileName(unifiedPath)} に部首属性が見つかりませんでした。ID検索を試行します。");

            XmlNodeList allPaths = doc.GetElementsByTagName("path");
            foreach (XmlNode pathNode in allPaths)
            {
                var idAttr = pathNode.Attributes["id"];
                if (idAttr != null && idAttr.Value.Contains("-r"))
                {
                    var dAttr = pathNode.Attributes["d"];
                    if (dAttr != null)
                    {
                        uniqueStrokePaths.Add(dAttr.Value);
                    }
                }
            }

        RadicalFound:
            if (uniqueStrokePaths.Count > 0)
            {
                //Debug.Log($"[SVG Loader] 部首ストローク抽出成功: {Path.GetFileName(unifiedPath)} ({uniqueStrokePaths.Count}本)");
            }
            else
            {
                // Debug.LogError($"[SVG Loader] 部首データの抽出に失敗しました: {Path.GetFileName(unifiedPath)}");
            }

        }
        catch (Exception e)
        {
            Debug.LogError($"[SVG Loader] XML解析致命的エラー ({unifiedPath}): {e.Message}");
        }

        return new List<string>(uniqueStrokePaths);
    }

    /// <summary>
    /// 指定ノード以下のすべての <path> タグの d属性を収集する再帰ヘルパー関数
    /// </summary>
    private void CollectPathsRecursive(XmlNode node, HashSet<string> collectedPaths)
    {
        // ... (実装は変更なし) ...
        // 現在のノードが path なら収集
        if (node.Name == "path" || node.LocalName == "path")
        {
            var dAttr = node.Attributes["d"];
            if (dAttr != null)
            {
                collectedPaths.Add(dAttr.Value);
            }
        }

        // 子ノードを再帰的に探索
        foreach (XmlNode child in node.ChildNodes)
        {
            CollectPathsRecursive(child, collectedPaths);
        }
    }

    #endregion

    #region 3. Coordinate Processing (座標変換)

    /// <summary>
    /// ストロークデータのリストをコピーし、必要に応じてシャッフルして返します (Vector3リスト版)。
    /// </summary>
    public List<List<Vector3>> GenerateStrokePoints(List<List<Vector3>> strokes, bool correctOrder)
    {
        // ... (実装は変更なし) ...
        List<List<Vector3>> strokeCopy = new List<List<Vector3>>(strokes);
        if (!correctOrder) ShuffleList(strokeCopy);
        return strokeCopy;
    }

    // ★★★ アクセス修飾子を private から public に変更 ★★★
    /// <summary>
    /// ストロークデータの文字リストを解析し、Vector3リストに変換して返します (文字列リスト版)。
    /// </summary>
    public List<List<Vector3>> GenerateStrokePoints(List<string> strokes, bool correctOrder)
    {
        List<string> strokeCopy = new List<string>(strokes);
        if (!correctOrder) ShuffleList(strokeCopy);

        List<List<Vector3>> strokePointsList = new List<List<Vector3>>();
        foreach (string d in strokeCopy)
        {
            // ParsePath は private のまま
            strokePointsList.Add(ParsePath(d));
        }

        return strokePointsList;
    }
    // ★★★ 変更箇所 終了 ★★★

    /// <summary>
    /// リストの要素をシャッフルします (Fisher-Yatesアルゴリズム)。
    /// </summary>
    private void ShuffleList<T>(List<T> list)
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

    #endregion

    #region 4. Visualization (描画処理)

    /// <summary>
    /// 筆順を表す丸数字(①など)のラベルを生成します。
    /// </summary>
    public void CreateOptionLabel(int number, Vector3 position, Transform parent)
    {
        // ... (実装は変更なし) ...
        GameObject labelObj = new GameObject($"OptionLabel_{number}");
        labelObj.transform.SetParent(parent, false);
        labelObj.transform.localPosition = position;

        var text = labelObj.AddComponent<TextMesh>();
        text.text = GetCircledNumber(number);
        text.fontSize = 100;
        text.characterSize = 0.2f;
        text.color = Color.black;
        text.anchor = TextAnchor.MiddleLeft;
    }

    /// <summary>
    /// 数字を丸数字のUnicode文字に変換します。
    /// </summary>
    private string GetCircledNumber(int number)
    {
        // ... (実装は変更なし) ...
        if (number >= 1 && number <= 20)
            return ((char)('\u2460' + number - 1)).ToString();
        return number.ToString();
    }

    /// <summary>
    /// 抽出されたストロークデータをLineRendererを使用して描画します。
    /// </summary>
    /// <summary>
    /// 抽出されたストロークデータをLineRendererを使用して描画します。
    /// </summary>
    // ★引数に Transform parent を追加しました
    public void DrawFinalStrokes(List<List<Vector3>> strokes, string prefix, Vector3 offset, Color color, Transform parent)
    {
        if (strokes == null || strokes.Count == 0) return;

        // 1. 親オブジェクトを作成 (変数名を synthesizedKanjiRoot に統一)
        GameObject synthesizedKanjiRoot = new GameObject($"{prefix}_FinalStroke");

        // 2. 引数で受け取った parent を親に設定
        synthesizedKanjiRoot.transform.SetParent(parent, false);

        // 表示位置の微調整 (SVG座標系との合わせ込み)
        float xAdjustment = 2.0f;
        float yAdjustment = 0.5f;

        // ローカル座標を設定
        synthesizedKanjiRoot.transform.localPosition = new Vector3(xAdjustment, yAdjustment, 0);

        for (int j = 0; j < strokes.Count; j++)
        {
            GameObject strokeObj = new GameObject($"{prefix}Stroke{j + 1}");
            // 3. 作成した synthesizedKanjiRoot を親に設定
            strokeObj.transform.SetParent(synthesizedKanjiRoot.transform, false);

            var lr = Instantiate(lineRendererPrefab, strokeObj.transform);
            var points = strokes[j];

            if (points == null || points.Count < 2) continue;

            // LineRenderer設定
            lr.positionCount = points.Count;
            lr.SetPositions(points.ToArray());
            lr.useWorldSpace = false;
            lr.widthMultiplier = 1.0f; // Prefabの設定を基準にする
            lr.startWidth = 0.15f;
            lr.endWidth = 0.15f;
            lr.startColor = color;
            lr.endColor = color;

            // マテリアル割り当て
            lr.material = sharedMaterial;
        }
    }



    #endregion

    #region 5. SVG Parsing Logic (SVGパス解析・数学処理)

    /// <summary>
    /// SVGの座標(0〜109)をUnityのローカル座標系に正規化・スケーリングします。
    /// </summary>
    private Vector3 Normalize(Vector2 p)
    {
        // ... (実装は変更なし) ...
        float size = 109f;
        float x = (p.x - size / 2f) / size * scaleFactor;
        float y = -(p.y - size / 2f) / size * scaleFactor;
        return new Vector3(x, y, 0);
    }

    /// <summary>
    /// 3次ベジェ曲線(Cubic Bezier)を指定分割数でサンプリングし、点群に変換します。
    /// </summary>
    private List<Vector3> SampleBezier(Vector2 p0, Vector2 p1, Vector2 p2, Vector2 p3, int segments = 30)
    {
        // ... (実装は変更なし) ...
        List<Vector3> sampledPoints = new List<Vector3>();
        for (int i = 0; i <= segments; i++)
        {
            float t = i / (float)segments;
            float mt = 1 - t;
            // ベジェ曲線の公式: B(t) = (1-t)^3 P0 + 3(1-t)^2 t P1 + 3(1-t)t^2 P2 + t^3 P3
            Vector2 point = mt * mt * mt * p0 +
                            3 * mt * mt * t * p1 +
                            3 * mt * t * t * p2 +
                            t * t * t * p3;
            sampledPoints.Add(Normalize(point));
        }
        return sampledPoints;
    }

    /// <summary>
    /// SVGのパスデータ文字列(d="M ...")を解析し、Unity用の点群リストに変換する主要メソッド。
    /// </summary>
    /// <summary>
        /// SVGのパスデータ文字列(d="M ...")を解析し、Unity用の点群リストに変換する主要メソッド。
        /// </summary>
    private List<Vector3> ParsePath(string d)
    {
        List<Vector3> points = new List<Vector3>();
        // 無限ループ対策用のカウンタを導入
        int safetyCounter = 0;
        const int MAX_ITERATIONS = 10000;

        try
        {
            // 正規表現: コマンド文字 ([MmLlHhVvCcSsZz]) とその後の引数群をマッチさせる
            MatchCollection matches = Regex.Matches(d, @"([MmLlHhVvCcSsZz])([^MmLlHhVvCcSsZz]*)");

            Vector2 currentPos = Vector2.zero; // 現在の描画位置 (SVG座標系)
            Vector2 startPoint = Vector2.zero; // パス開始点 (Mまたはmコマンドで設定)
            Vector2 lastControlPoint = Vector2.zero; // 最後のベジェ曲線の制御点
            bool lastControlPointSet = false; // 制御点が設定されたかどうかのフラグ

            foreach (Match match in matches)
            {
                safetyCounter++;
                if (safetyCounter > MAX_ITERATIONS)
                {
                    Debug.LogError($"[ParsePath] 🚨 安全装置作動: パスデータが複雑すぎるか、解析に失敗しました。処理を中断します。 Data: {d}");
                    break;
                }

                string command = match.Groups[1].Value;
                string argsStr = match.Groups[2].Value.Trim();

                List<float> args = new List<float>();
                // 引数（カンマ、スペース、ハイフン区切りの数値）を解析
                foreach (Match m in Regex.Matches(argsStr, @"-?\d+\.?\d*"))
                    args.Add(float.Parse(m.Value));

                int idx = 0;

                // コマンド処理
                switch (command)
                {
                    // M/m (Move To)
                    case "M":
                    case "m":
                        while (idx + 1 < args.Count)
                        {
                            // M: 絶対座標, m: 相対座標
                            Vector2 p = (command == "M") ? new Vector2(args[idx], args[idx + 1]) : currentPos + new Vector2(args[idx], args[idx + 1]);
                            currentPos = p;
                            if (idx == 0) startPoint = currentPos; // 最初のM/mでパス開始点を設定
                                                                   // 後続の座標ペアはL/lとして扱われるが、KanjiVGでは通常Moveが連続しないため、ここではM/mとして処理を続ける
                            idx += 2;
                        }
                        lastControlPointSet = false;
                        break;

                    // L/l (Line To)
                    case "L":
                    case "l":
                        while (idx + 1 < args.Count)
                        {
                            Vector2 p = (command == "L") ? new Vector2(args[idx], args[idx + 1]) : currentPos + new Vector2(args[idx], args[idx + 1]);
                            points.Add(Normalize(currentPos)); // 始点
                            points.Add(Normalize(p)); // 終点
                            currentPos = p;
                            idx += 2;
                        }
                        lastControlPointSet = false;
                        break;

                    // H/h (Horizontal Line To)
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

                    // V/v (Vertical Line To)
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

                    // C/c (Cubic Bezier Curve To)
                    case "C":
                    case "c":
                        while (idx + 5 < args.Count)
                        {
                            // 制御点1
                            Vector2 p1 = (command == "C") ? new Vector2(args[idx], args[idx + 1]) : currentPos + new Vector2(args[idx], args[idx + 1]);
                            // 制御点2
                            Vector2 p2 = (command == "C") ? new Vector2(args[idx + 2], args[idx + 3]) : currentPos + new Vector2(args[idx + 2], args[idx + 3]);
                            // 終点
                            Vector2 p3 = (command == "C") ? new Vector2(args[idx + 4], args[idx + 5]) : currentPos + new Vector2(args[idx + 4], args[idx + 5]);

                            points.AddRange(SampleBezier(currentPos, p1, p2, p3));
                            currentPos = p3;
                            lastControlPoint = p2;
                            lastControlPointSet = true;
                            idx += 6;
                        }
                        break;

                    // S/s (Smooth Cubic Bezier Curve To)
                    case "S":
                    case "s":
                        while (idx + 3 < args.Count)
                        {
                            // 制御点1: 最後の制御点に対してcurrentPosで鏡像反転
                            Vector2 p1 = lastControlPointSet ? 2 * currentPos - lastControlPoint : currentPos;
                            // 制御点2
                            Vector2 p2 = (command == "S") ? new Vector2(args[idx], args[idx + 1]) : currentPos + new Vector2(args[idx], args[idx + 1]);
                            // 終点
                            Vector2 p3 = (command == "S") ? new Vector2(args[idx + 2], args[idx + 3]) : currentPos + new Vector2(args[idx + 2], args[idx + 3]);

                            points.AddRange(SampleBezier(currentPos, p1, p2, p3));
                            currentPos = p3;
                            lastControlPoint = p2;
                            lastControlPointSet = true;
                            idx += 4;
                        }
                        break;

                    // Z/z (Close Path)
                    case "Z":
                    case "z":
                        points.Add(Normalize(currentPos));
                        points.Add(Normalize(startPoint));
                        currentPos = startPoint; // 現在位置を始点に戻す
                        lastControlPointSet = false;
                        break;

                    default:
                        Debug.LogWarning($"[ParsePath] 未知のSVGコマンド: {command}");
                        lastControlPointSet = false;
                        break;
                }
            }
        }
        catch (Exception e)
        {
            // 例外発生時もフリーズを避けるためエラーログを出して処理を終了
            Debug.LogError($"[ParsePath Error] 致命的なPath解析失敗: {e.Message} \nPathData: {d}");
        }

        // 解析結果が空の場合も念のためログ
        if (points.Count == 0 && !string.IsNullOrEmpty(d))
        {
            Debug.LogWarning("[ParsePath] パスデータは存在するが、描画点が一つも生成されませんでした。");
        }

        return points;
    }

    #endregion
}