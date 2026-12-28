using System;
using System.IO;
using System.Text;
using UnityEditor;
using UnityEngine;

// Edits the same language files used by the rulebook and card list; no duplicate copy.
[InitializeOnLoad]
public sealed class RulebookTextEditor : EditorWindow
{
    const string RulesPath = "Assets/Resources/TCardRulebook/rules-ja.json";
    const string GuidePath = "Assets/Resources/TCardRulebook/ja.json";
    [SerializeField] RulebookDocument rules;
    [SerializeField] CardGuideLanguage guide;
    [SerializeField] string rulesOriginal, guideOriginal;
    [SerializeField] bool dirty;
    [SerializeField] int tab;
    Vector2 scroll;
    string search = "";
    GUIStyle bodyStyle;

    static RulebookTextEditor()
    {
        EditorApplication.delayCall += () =>
        {
            if (Application.isBatchMode || SessionState.GetBool("RulebookTextEditor.Opened", false)) return;
            SessionState.SetBool("RulebookTextEditor.Opened", true);
            Open();
        };
    }

    [MenuItem("T-card/Rulebook/Edit Japanese Text")]
    public static void Open()
    {
        var window = GetWindow<RulebookTextEditor>("総合ルール・日本語");
        window.minSize = new Vector2(560, 520);
        window.Show();
    }

    void OnEnable()
    {
        saveChangesMessage = "日本語ルールの変更を保存しますか？";
        hasUnsavedChanges = dirty;
        if (rules == null || guide == null) Load();
    }

    void Load()
    {
        try
        {
            var r = File.ReadAllText(RulesPath, Encoding.UTF8);
            var g = File.ReadAllText(GuidePath, Encoding.UTF8);
            rules = JsonUtility.FromJson<RulebookDocument>(r);
            guide = JsonUtility.FromJson<CardGuideLanguage>(g);
            rulesOriginal = r; guideOriginal = g;
            dirty = hasUnsavedChanges = false;
        }
        catch (Exception e) { Debug.LogException(e); }
    }

    public override void SaveChanges()
    {
        try
        {
            if (rules == null || guide == null) return;
            if (File.ReadAllText(RulesPath, Encoding.UTF8) != rulesOriginal ||
                File.ReadAllText(GuidePath, Encoding.UTF8) != guideOriginal)
            {
                EditorUtility.DisplayDialog("保存を中断しました", "文章ファイルが外部で更新されています。変更を控えてから「再読込」してください。", "OK");
                return;
            }
            string r = JsonUtility.ToJson(rules, true) + "\n";
            string g = JsonUtility.ToJson(guide, true) + "\n";
            if (r != rulesOriginal) File.WriteAllText(RulesPath, r, new UTF8Encoding(false));
            if (g != guideOriginal) File.WriteAllText(GuidePath, g, new UTF8Encoding(false));
            rulesOriginal = r; guideOriginal = g;
            AssetDatabase.ImportAsset(RulesPath);
            AssetDatabase.ImportAsset(GuidePath);
            dirty = hasUnsavedChanges = false;
            base.SaveChanges();
            ShowNotification(new GUIContent("日本語の文章を保存しました"));
        }
        catch (Exception e) { Debug.LogException(e); EditorUtility.DisplayDialog("保存できませんでした", e.Message, "OK"); }
    }

    public override void DiscardChanges() { Load(); base.DiscardChanges(); }
    bool Matches(string text) => string.IsNullOrEmpty(search) || (text ?? "").IndexOf(search, StringComparison.OrdinalIgnoreCase) >= 0;

    string EditBody(string text)
    {
        float width = Mathf.Max(220, position.width - 62);
        float height = Mathf.Max(64, bodyStyle.CalcHeight(new GUIContent(text ?? ""), width) + 18);
        return EditorGUILayout.TextArea(text ?? "", bodyStyle, GUILayout.MinHeight(height));
    }

    void OnGUI()
    {
        if (rules == null || guide == null) { if (GUILayout.Button("文章を読み込む")) Load(); return; }
        if (bodyStyle == null) bodyStyle = new GUIStyle(EditorStyles.textArea) { wordWrap = true, fontSize = 15, padding = new RectOffset(10, 10, 8, 8) };
        using (new EditorGUILayout.HorizontalScope(EditorStyles.toolbar))
        {
            using (new EditorGUI.DisabledScope(!dirty)) if (GUILayout.Button("保存", EditorStyles.toolbarButton, GUILayout.Width(70))) SaveChanges();
            if (GUILayout.Button("再読込", EditorStyles.toolbarButton, GUILayout.Width(70)) &&
                (!dirty || EditorUtility.DisplayDialog("再読込", "未保存の編集を破棄して読み直しますか？", "読み直す", "キャンセル"))) Load();
            GUILayout.FlexibleSpace();
            GUILayout.Label(dirty ? "未保存の変更あり" : "保存済み", EditorStyles.miniLabel);
        }
        EditorGUILayout.HelpBox("既存の日本語データを直接編集します。保存後、ゲームを再生し直すと反映されます。カード・アイコンの文章はカードリストと共通です。数値・効果処理そのものは変更しません。", MessageType.Info);
        tab = GUILayout.Toolbar(tab, new[] { "総合ルール", "カードの説明", "アイコンの説明", "見出し・共通表記" });
        search = EditorGUILayout.TextField("文章を検索", search);
        scroll = EditorGUILayout.BeginScrollView(scroll);
        EditorGUI.BeginChangeCheck();
        if (tab == 0)
        {
            rules.title = EditorGUILayout.TextField("ルールブック名", rules.title);
            foreach (var section in rules.sections)
            {
                if (!Matches(section.title + "\n" + section.body)) continue;
                using (new EditorGUILayout.VerticalScope(EditorStyles.helpBox))
                {
                    section.title = EditorGUILayout.TextField("見出し", section.title);
                    if (section.id == "cards" || section.id == "keywords")
                        EditorGUILayout.HelpBox(section.id == "cards" ? "本文は「カードの説明」タブで編集します。" : "本文は「アイコンの説明」タブで編集します。", MessageType.None);
                    else section.body = EditBody(section.body);
                }
            }
        }
        else
        {
            foreach (var entry in guide.entries)
            {
                bool card = entry.key.StartsWith("card.", StringComparison.Ordinal);
                bool icon = entry.key.StartsWith("keyword.", StringComparison.Ordinal);
                if ((tab == 1 && !card) || (tab == 2 && !icon) || (tab == 3 && (card || icon))) continue;
                if (!Matches(entry.key + "\n" + entry.value)) continue;
                using (new EditorGUILayout.VerticalScope(EditorStyles.helpBox))
                {
                    EditorGUILayout.LabelField(entry.key, EditorStyles.miniLabel);
                    entry.value = EditBody(entry.value);
                }
            }
        }
        if (EditorGUI.EndChangeCheck()) dirty = hasUnsavedChanges = true;
        EditorGUILayout.EndScrollView();
        EditorGUILayout.HelpBox("改行はEnterで入力できます。<b>…</b> は太字、{0} などはゲームが差し込む値なので残してください。", MessageType.None);
        if (Event.current.type == EventType.KeyDown && Event.current.control && Event.current.keyCode == KeyCode.S)
        { SaveChanges(); Event.current.Use(); }
    }
}
