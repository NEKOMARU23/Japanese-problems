using UnityEngine;
using System.Collections;
using System.Collections.Generic;
using System.Xml;           // XML解析用
using System.Xml.XPath;     // XPath検索用
using System;
using System.Text.RegularExpressions; // SVGパス解析(Regex)用
using System.IO;            // ファイル読み書き用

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
        sharedMaterial = new Material(shader);
    }
    #endregion

    #region 1. Path Generation (ファイルパス生成)

    /// <summary>
    /// 漢字文字から対応するSVGファイルのパスを生成します。
    /// </summary>
    /// <param name="kanji">対象の漢字文字（例: "亜"）</param>
    /// <returns>StreamingAssets内のフルパス</returns>
    public string MakeSingleKanjiStrokePath(string kanji)
    {
        // 文字をUTF-32のコードポイントに変換し、16進数小文字4桁の文字列にする
        // 例: '避' -> 907f, '蜜' -> 871c
        var code = $"{char.ConvertToUtf32(kanji, 0):x4}";

        // KanjiVGのファイル命名規則 (0xxxx.svg) に従う
        // ※コードポイントが5桁の場合の対応が必要な場合はロジック追加が必要ですが、基本漢字はこれでOK
        var filename = $"0{code}.svg";

        // StreamingAssets/SVG/ フォルダ直下を参照するパスを作成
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
        // IDベースの抽出（後方互換性のため残存）または単純な全パス取得
        return LoadFullKanjiSVG(path);
    }

    /// <summary>
    /// XPathを使用して「部首」として定義されているストロークのみを抽出してロードします。
    /// </summary>
    public List<List<Vector3>> LoadSingleKanjiRadicalStrokes(string kanjiName)
    {
        var path = MakeSingleKanjiStrokePath(kanjiName);
        // XPathを用いた高度な抽出処理
        return LoadRadicalSVGByXPath(path);
    }

    /// <summary>
    /// ファイルから漢字全体のパスデータ(d属性)を読み込みます。
    /// </summary>
    private List<string> LoadFullKanjiSVG(string path)
    {
        List<string> strokePaths = new List<string>();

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
                // ※全画表示なら条件なしで取得しても良いが、筆順番号などを除外するためIDチェックを行う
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
    /// XPathを使用してSVG内の「部首(radical)」タグが付与されたグループを特定・抽出します。
    /// </summary>
    /// <summary>
    /// 【最終版】XPathを使わず、XMLノードを全探索して部首を特定・抽出します。
    /// これにより名前空間や環境によるパースエラーを完全に回避します。
    /// </summary>
    private List<List<Vector3>> LoadRadicalSVGByXPath(string path)
    {
        List<List<Vector3>> radicalStrokes = new List<List<Vector3>>();

        // パスの統一
        string unifiedPath = path.Replace('/', Path.DirectorySeparatorChar)
                                 .Replace('\\', Path.DirectorySeparatorChar);

        if (!File.Exists(unifiedPath))
        {
            Debug.LogError($"[LoadRadicalSVGByXPath] ファイルが見つかりません: {unifiedPath}");
            return radicalStrokes;
        }

        try
        {
            // XMLロード
            string xmlText = File.ReadAllText(unifiedPath);
            XmlDocument doc = new XmlDocument();
            doc.LoadXml(xmlText);

            // 重複排除用セット
            HashSet<string> uniqueStrokePaths = new HashSet<string>();

            // --- ロジック 1: 全グループ(<g>)を走査して属性チェック (XPath不使用) ---
            // 名前空間プレフィックスを無視して "g" タグを全て取得
            XmlNodeList allGroups = doc.GetElementsByTagName("g");

            foreach (XmlNode group in allGroups)
            {
                // グループの属性を全チェック
                foreach (XmlAttribute attr in group.Attributes)
                {
                    // 属性名が "radical" (または "kvg:radical") かつ、値が対象のものか
                    // LocalNameを使うことで "kvg:" の有無に関わらず "radical" を判定可能
                    if (attr.LocalName == "radical")
                    {
                        string val = attr.Value;
                        if (val == "general" || val == "tradit" || val == "nelson")
                        {
                            // 部首グループ発見！
                            // このグループ以下のすべての <path> を再帰的に取得
                            CollectPathsRecursive(group, uniqueStrokePaths);
                        }
                    }
                }
            }

            // --- ロジック 2: フォールバック (ID検索も全探索で行う) ---
            if (uniqueStrokePaths.Count == 0)
            {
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
            }

            // 収集したストロークを変換してリストに追加
            if (uniqueStrokePaths.Count > 0)
            {
                Debug.Log($"[SVG Loader] 部首ストローク抽出成功: {Path.GetFileName(unifiedPath)} ({uniqueStrokePaths.Count}本)");
                foreach (var d in uniqueStrokePaths)
                {
                    radicalStrokes.Add(ParsePath(d));
                }
            }
            else
            {
                Debug.LogError($"[SVG Loader] 部首データの抽出に失敗しました: {Path.GetFileName(unifiedPath)}");
            }
        }
        catch (Exception e)
        {
            Debug.LogError($"[SVG Loader] XML解析致命的エラー ({unifiedPath}): {e.Message}");
        }

        return radicalStrokes;
    }

    /// <summary>
    /// 指定ノード以下のすべての <path> タグの d属性を収集する再帰ヘルパー関数
    /// </summary>
    private void CollectPathsRecursive(XmlNode node, HashSet<string> collectedPaths)
    {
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
        // 参照渡しを防ぐため新しいリストを作成
        List<List<Vector3>> strokeCopy = new List<List<Vector3>>(strokes);
        if (!correctOrder) ShuffleList(strokeCopy);
        return strokeCopy;
    }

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
            strokePointsList.Add(ParsePath(d));
        }

        return strokePointsList;
    }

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

    /// <summary>
    /// 数字を丸数字のUnicode文字に変換します。
    /// </summary>
    private string GetCircledNumber(int number)
    {
        if (number >= 1 && number <= 20)
            return ((char)('\u2460' + number - 1)).ToString();
        return number.ToString();
    }

    /// <summary>
    /// 抽出されたストロークデータをLineRendererを使用して描画します。
    /// </summary>
    /// <param name="strokes">点群データのリスト</param>
    /// <param name="prefix">生成されるオブジェクト名の接頭辞</param>
    /// <param name="offset">表示位置のオフセット</param>
    /// <param name="color">線の色</param>
    public void DrawFinalStrokes(List<List<Vector3>> strokes, string prefix, Vector3 offset, Color color)
    {
        if (strokes == null || strokes.Count == 0) return;

        // 親オブジェクトを作成してまとめる
        GameObject parent = new GameObject($"{prefix}_FinalStroke");
        parent.transform.SetParent(transform, false);

        // 表示位置の微調整 (SVG座標系との合わせ込み)
        float xAdjustment = 2.0f;
        float yAdjustment = 0.5f;
        parent.transform.localPosition = offset + new Vector3(xAdjustment, yAdjustment, 0);

        for (int j = 0; j < strokes.Count; j++)
        {
            GameObject strokeObj = new GameObject($"{prefix}Stroke{j + 1}");
            strokeObj.transform.SetParent(parent.transform, false);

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

            // マテリアル割り当て（メモリリーク防止のため共有マテリアルを使用）
            lr.material = sharedMaterial;
        }
    }

    #endregion

    #region 5. SVG Parsing Logic (SVGパス解析・数学処理)

    /// <summary>
    /// SVGの座標(0〜109)をUnityのローカル座標系に正規化・スケーリングします。
    /// SVG原点(左上)をUnity原点(中心)等に合わせる補正を含みます。
    /// </summary>
    private Vector3 Normalize(Vector2 p)
    {
        // KanjiVGの標準サイズは109x109
        float size = 109f;
        // 中心を(0,0)に持ってくる計算
        float x = (p.x - size / 2f) / size * scaleFactor;
        // Y軸を反転させる（SVGは下向き正、Unityは上向き正）
        float y = -(p.y - size / 2f) / size * scaleFactor;
        return new Vector3(x, y, 0);
    }

    /// <summary>
    /// 3次ベジェ曲線(Cubic Bezier)を指定分割数でサンプリングし、点群に変換します。
    /// </summary>
    private List<Vector3> SampleBezier(Vector2 p0, Vector2 p1, Vector2 p2, Vector2 p3, int segments = 30)
    {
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
    /// M, L, H, V, C, S, Z コマンドに対応。
    /// </summary>
    /// <param name="d">SVGパス文字列</param>
    /// <returns>Vector3のリスト</returns>
    private List<Vector3> ParsePath(string d)
    {
        List<Vector3> points = new List<Vector3>();
        try
        {
            // コマンド(1文字)と引数(数字列)に分割
            MatchCollection matches = Regex.Matches(d, @"([MmLlHhVvCcSsZz])([^MmLlHhVvCcSsZz]*)");

            Vector2 currentPos = Vector2.zero;
            Vector2 startPoint = Vector2.zero; // 'Z'コマンドで閉じる場合の戻り先
            Vector2 lastControlPoint = Vector2.zero; // 'S'コマンド用の制御点記憶
            bool lastControlPointSet = false; // 直前のコマンドがカーブだったか

            foreach (Match match in matches)
            {
                string command = match.Groups[1].Value;
                string argsStr = match.Groups[2].Value.Trim();

                // 数値を抽出（負の符号や小数点を考慮）
                List<float> args = new List<float>();
                foreach (Match m in Regex.Matches(argsStr, @"-?\d+\.?\d*"))
                    args.Add(float.Parse(m.Value));

                int idx = 0;

                // 各SVGコマンドの処理
                switch (command)
                {
                    case "M": // MoveTo (絶対)
                    case "m": // MoveTo (相対)
                        while (idx + 1 < args.Count)
                        {
                            Vector2 p = (command == "M")
                                ? new Vector2(args[idx], args[idx + 1])
                                : currentPos + new Vector2(args[idx], args[idx + 1]);
                            currentPos = p;
                            if (idx == 0) startPoint = currentPos;
                            idx += 2;
                        }
                        lastControlPointSet = false;
                        break;

                    case "L": // LineTo (絶対)
                    case "l": // LineTo (相対)
                        while (idx + 1 < args.Count)
                        {
                            Vector2 p = (command == "L")
                                ? new Vector2(args[idx], args[idx + 1])
                                : currentPos + new Vector2(args[idx], args[idx + 1]);
                            points.Add(Normalize(currentPos));
                            points.Add(Normalize(p));
                            currentPos = p;
                            idx += 2;
                        }
                        lastControlPointSet = false;
                        break;

                    case "H": // Horizontal Line (水平線)
                    case "h":
                        while (idx < args.Count)
                        {
                            Vector2 p = (command == "H")
                                ? new Vector2(args[idx], currentPos.y)
                                : currentPos + new Vector2(args[idx], 0);
                            points.Add(Normalize(currentPos));
                            points.Add(Normalize(p));
                            currentPos = p;
                            idx++;
                        }
                        lastControlPointSet = false;
                        break;

                    case "V": // Vertical Line (垂直線)
                    case "v":
                        while (idx < args.Count)
                        {
                            Vector2 p = (command == "V")
                                ? new Vector2(currentPos.x, args[idx])
                                : currentPos + new Vector2(0, args[idx]);
                            points.Add(Normalize(currentPos));
                            points.Add(Normalize(p));
                            currentPos = p;
                            idx++;
                        }
                        lastControlPointSet = false;
                        break;

                    case "C": // Cubic Bezier (3次ベジェ)
                    case "c":
                        while (idx + 5 < args.Count)
                        {
                            Vector2 p1 = (command == "C") ? new Vector2(args[idx], args[idx + 1]) : currentPos + new Vector2(args[idx], args[idx + 1]);
                            Vector2 p2 = (command == "C") ? new Vector2(args[idx + 2], args[idx + 3]) : currentPos + new Vector2(args[idx + 2], args[idx + 3]);
                            Vector2 p3 = (command == "C") ? new Vector2(args[idx + 4], args[idx + 5]) : currentPos + new Vector2(args[idx + 4], args[idx + 5]);

                            points.AddRange(SampleBezier(currentPos, p1, p2, p3));

                            currentPos = p3;
                            lastControlPoint = p2;
                            lastControlPointSet = true;
                            idx += 6;
                        }
                        break;

                    case "S": // Smooth Cubic Bezier (滑らかな3次ベジェ)
                    case "s":
                        while (idx + 3 < args.Count)
                        {
                            // 前回の制御点の点対称位置を第1制御点とする
                            Vector2 p1 = lastControlPointSet ? 2 * currentPos - lastControlPoint : currentPos;
                            Vector2 p2 = (command == "S") ? new Vector2(args[idx], args[idx + 1]) : currentPos + new Vector2(args[idx], args[idx + 1]);
                            Vector2 p3 = (command == "S") ? new Vector2(args[idx + 2], args[idx + 3]) : currentPos + new Vector2(args[idx + 2], args[idx + 3]);

                            points.AddRange(SampleBezier(currentPos, p1, p2, p3));

                            currentPos = p3;
                            lastControlPoint = p2;
                            lastControlPointSet = true;
                            idx += 4;
                        }
                        break;

                    case "Z": // Close Path (パスを閉じる)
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
            Debug.LogError($"[ParsePath Error] Path解析失敗: {e.Message} \nPathData: {d}");
        }
        return points;
    }

    #endregion
}