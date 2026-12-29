using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;
using TMPro;
using UnityEngine;
using UnityEngine.UI;


public interface ICharacterDebugString
{
    void GetDebugString(StringBuilder Builder);
}


public class CharacterDebugScreen : MonoBehaviour
{
#if UNITY_EDITOR || DEVELOPMENT_BUILD
    // 位置
    [SerializeField] private Transform TargetTransform;
    [SerializeField] private Camera ViewCamera;
    [SerializeField] private Vector3 WorldOffset = new Vector3(0f, 1.0f, 0f);
    
    // 单位为屏幕像素
    [SerializeField] private Vector2 ScreenOffset = new Vector2(0f, 0f);

    // 可见范围
    private bool ClampToScreen = false;
    private bool HideWhenBehindCamera = true;

    
    private int SortingOrder = 32760;
    private float UiScale = 0.7f;
    
    // 使用 unscaledTime；0 表示每帧刷新。
    private float RefreshInterval = 0.1f;
    private float FontSize = 16f;
    private float PanelWidth = 300f;
    private float Padding = 10f;
    
    private const string LabelColor = "#8AB4D6";
    private const string WarningColor = "#FFB86C";
    private readonly Color BackgroundColor = new(0.04f, 0.05f, 0.07f, 0.86f);
    private readonly Color TextColor = new(0.92f, 0.95f, 1f, 1f);

    // 需要中文字形时指定对应的 TMP 字体，留空使用 TMP 默认字体
    [SerializeField] private TMP_FontAsset FontAsset;

    /// <summary>返回非空字符串时替换内置文本。</summary>
    public Func<CharacterDebugScreen, string> TextProvider { get; set; }

    private static readonly FGameTag[] StateTags =
    {
        TDGameTags.IsMove,
        TDGameTags.IsAttack,
        TDGameTags.IsStun,
        TDGameTags.IsUsingSkill,
        TDGameTags.IsUsingPSkill,
        TDGameTags.IsPlayer,
        TDGameTags.IsAlly,
    };

    private static readonly string[] StateNames =
    {
        "Move", "Attack", "Stun", "Skill", "PSkill", "Player", "Ally",
    };

    private static TMP_FontAsset YaHeiFont;

    private readonly StringBuilder TextBuilder = new StringBuilder(256);

    private GameObject CanvasRoot;
    private Canvas OverlayCanvas;
    private RectTransform CanvasRect;
    private RectTransform PanelRect;
    private TextMeshProUGUI Label;

    private Transform ComponentsFor;
    private CharacterStats Stats;
    private AbilitySystemComponent Ability;
    private Controller ControllerRef;

    private bool TargetInitialized;
    private float NextRefreshTime;

    public Transform Target => TargetTransform;

    private void Awake()
    {
        InitializeTarget();
    }

    private void OnEnable()
    {
        InitializeTarget();
        if (CanvasRoot != null) CanvasRoot.SetActive(true);
    }

    private void OnDisable()
    {
        if (CanvasRoot != null) CanvasRoot.SetActive(false);
    }

    private void OnDestroy()
    {
        DestroyDisplay();
    }

    private void InitializeTarget()
    {
        if (TargetInitialized) return;
        TargetInitialized = true;
        if (TargetTransform == null) TargetTransform = transform;
    }

    public void SetTarget(Transform NewTarget)
    {
        InitializeTarget();
        TargetTransform = NewTarget != null ? NewTarget : transform;
        NextRefreshTime = 0f;
    }

    [ContextMenu("重建调试屏")]
    public void Rebuild()
    {
        DestroyDisplay();
        NextRefreshTime = 0f;
    }

    private void OnValidate()
    {
        if (UiScale < 0.1f) UiScale = 0.1f;
        if (FontSize < 1f) FontSize = 1f;
        if (PanelWidth < 1f) PanelWidth = 1f;
        if (Padding < 0f) Padding = 0f;
        if (RefreshInterval < 0f) RefreshInterval = 0f;
    }

    private void LateUpdate()
    {
        InitializeTarget();

        Transform Follow = TargetTransform;
        if (Follow == null) { Hide(); return; }

        Camera Cam = ViewCamera != null ? ViewCamera : Camera.main;
        if (Cam == null) { Hide(); return; }

        if (Follow != ComponentsFor) ResolveComponents(Follow);

        Vector3 ScreenPoint = Cam.WorldToScreenPoint(Follow.position + WorldOffset);
        if (HideWhenBehindCamera && ScreenPoint.z <= 0f) { Hide(); return; } // z <= 0 表示在相机背后

        if (CanvasRoot == null) CreateDisplay();
        if (PanelRect == null) return;

        SetVisible(true);

        float Interval = Mathf.Max(0f, RefreshInterval);
        if (Interval <= 0f || Time.unscaledTime >= NextRefreshTime)
        {
            NextRefreshTime = Time.unscaledTime + Interval;
            RefreshText();
        }

        if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(CanvasRect, ScreenPoint, null, out Vector2 LocalPoint))
        {
            Hide();
            return;
        }

        float Scale = Mathf.Max(0.0001f, OverlayCanvas.scaleFactor);
        Vector2 Anchored = LocalPoint + ScreenOffset / Scale;

        if (ClampToScreen)
        {
            Rect Bounds = CanvasRect.rect;
            Vector2 Size = PanelRect.sizeDelta;

            float MinX = Bounds.xMin + Size.x * 0.5f;
            float MaxX = Bounds.xMax - Size.x * 0.5f;
            float MinY = Bounds.yMin;
            float MaxY = Bounds.yMax - Size.y;

            Anchored.x = MinX <= MaxX ? Mathf.Clamp(Anchored.x, MinX, MaxX) : Bounds.center.x;
            Anchored.y = MinY <= MaxY ? Mathf.Clamp(Anchored.y, MinY, MaxY) : Bounds.center.y - Size.y * 0.5f;
        }

        PanelRect.anchoredPosition = Anchored;
    }

    private void CreateDisplay()
    {
        InitializeTarget();

        CanvasRoot = new GameObject($"[DebugScreen] {TargetTransform.name}");
        CanvasRoot.layer = 5;

        OverlayCanvas = CanvasRoot.AddComponent<Canvas>();
        OverlayCanvas.renderMode = RenderMode.ScreenSpaceOverlay;
        OverlayCanvas.sortingOrder = SortingOrder;
        OverlayCanvas.pixelPerfect = false;
        CanvasRect = (RectTransform)CanvasRoot.transform;

        CanvasScaler Scaler = CanvasRoot.AddComponent<CanvasScaler>();
        Scaler.uiScaleMode = CanvasScaler.ScaleMode.ConstantPixelSize;
        Scaler.scaleFactor = Mathf.Max(0.1f, UiScale);
        Scaler.referencePixelsPerUnit = 100f;
        OverlayCanvas.scaleFactor = Scaler.scaleFactor;

        // 不加 GraphicRaycaster，避免挡住鼠标点选角色

        GameObject PanelObject = new GameObject("Panel", typeof(RectTransform));
        PanelObject.layer = 5;
        PanelObject.transform.SetParent(CanvasRoot.transform, false);

        PanelRect = (RectTransform)PanelObject.transform;
        PanelRect.anchorMin = new Vector2(0.5f, 0.5f);
        PanelRect.anchorMax = new Vector2(0.5f, 0.5f);
        PanelRect.pivot = new Vector2(0.5f, 0.0f);
        PanelRect.anchoredPosition = Vector2.zero;
        PanelRect.sizeDelta = new Vector2(PanelWidth + Padding * 2f, FontSize + Padding * 2f);

        Image Background = PanelObject.AddComponent<Image>();
        Background.color = BackgroundColor;
        Background.raycastTarget = false;

        GameObject TextObject = new GameObject("Text", typeof(RectTransform));
        TextObject.layer = 5;
        TextObject.transform.SetParent(PanelObject.transform, false);

        Label = TextObject.AddComponent<TextMeshProUGUI>();

        TMP_FontAsset ResolvedFont = FontAsset;
        if (ResolvedFont == null)
        {
            if (YaHeiFont == null) YaHeiFont = TMP_FontAsset.CreateFontAsset("Microsoft YaHei", "Regular", 90);
            ResolvedFont = YaHeiFont;
        }
        if (ResolvedFont == null) ResolvedFont = TMP_Settings.defaultFontAsset;

        if (ResolvedFont != null)
        {
            Label.font = ResolvedFont;
        }
        else
        {
            Debug.LogWarning("[CharacterDebugScreen] 找不到可用字体，请在组件上指定 FontAsset。", this);
        }

        Label.fontSize = FontSize;
        Label.color = TextColor;
        Label.richText = true;
        Label.alignment = TextAlignmentOptions.TopLeft;
        Label.raycastTarget = false;
        Label.enableAutoSizing = false;
        Label.textWrappingMode = TextWrappingModes.Normal;
        Label.overflowMode = TextOverflowModes.Overflow;
        Label.margin = Vector4.zero;

        RectTransform TextRect = Label.rectTransform;
        TextRect.anchorMin = new Vector2(0f, 1f);
        TextRect.anchorMax = new Vector2(0f, 1f);
        TextRect.pivot = new Vector2(0f, 1f);
        TextRect.anchoredPosition = new Vector2(Padding, -Padding);
        TextRect.sizeDelta = new Vector2(PanelWidth, FontSize + 2f);

        NextRefreshTime = 0f;
    }

    private void RefreshText()
    {
        if (Label == null) return;

        TextBuilder.Clear();
        string CustomText = TextProvider != null ? TextProvider(this) : null;
        if (!string.IsNullOrEmpty(CustomText)) TextBuilder.Append(CustomText);
        else BuildContent(TextBuilder);

        string Content = TextBuilder.ToString();
        Label.text = Content;

        // 手动算高度，避免 ContentSizeFitter 的延迟和布局重建
        float Width = Mathf.Max(1f, PanelWidth);
        Vector2 PreferredSize = Label.GetPreferredValues(Content, Width, 0f);
        float TextHeight = Mathf.Max(FontSize, Mathf.Ceil(PreferredSize.y));

        Label.rectTransform.sizeDelta = new Vector2(Width, TextHeight);
        PanelRect.sizeDelta = new Vector2(Width + Padding * 2f, TextHeight + Padding * 2f);
    }

    private void ResolveComponents(Transform Follow)
    {
        ComponentsFor = Follow;
        Stats = FindComponent<CharacterStats>(Follow);
        Ability = FindComponent<AbilitySystemComponent>(Follow);
        ControllerRef = FindComponent<Controller>(Follow);
        NextRefreshTime = 0f;
    }

    private static TComponent FindComponent<TComponent>(Transform Root) where TComponent : Component
    {
        if (Root.TryGetComponent(out TComponent Found)) return Found;
        Found = Root.GetComponentInParent<TComponent>(true);
        if (Found != null) return Found;
        return Root.GetComponentInChildren<TComponent>(true);
    }

    private void SetVisible(bool Visible)
    {
        if (CanvasRoot == null) return;
        if (CanvasRoot.activeSelf != Visible) CanvasRoot.SetActive(Visible);
    }

    private void Hide()
    {
        SetVisible(false);
        NextRefreshTime = 0f;
    }

    private void DestroyDisplay()
    {
        if (CanvasRoot != null)
        {
            CanvasRoot.SetActive(false);
            if (Application.isPlaying) Destroy(CanvasRoot);
            else DestroyImmediate(CanvasRoot);
        }

        CanvasRoot = null;
        OverlayCanvas = null;
        CanvasRect = null;
        PanelRect = null;
        Label = null;
    }

    // 默认内容；子类可重写以追加项目自己的数据
    protected virtual void BuildContent(StringBuilder Builder)
    {
        Transform Follow = TargetTransform;
        if (Follow == null) return;

        Builder.Append("<b>").Append(Follow.name).Append("</b>");
        
        if (Stats != null)
        {
            AppendDebugString(Builder, Stats);
        }
        
        if (ControllerRef != null)
        {
            Builder.Append("\n<color=").Append(LabelColor).Append(">Target</color> ");
            CharacterStats TargetStats = ControllerRef.MyTarget;
            Builder.Append(TargetStats != null ? TargetStats.name : "None");
            AppendDebugString(Builder, ControllerRef);
        }

        if (Ability != null)
        {
            AppendTagTree(Ability.Tags, Builder);
            AppendDebugString(Builder, Ability);
        }
    }

    private static void AppendDebugString(StringBuilder Builder, object Source)
    {
        if (Source is ICharacterDebugString DebugString)
        {
            //Builder.Append('\n');
            DebugString.GetDebugString(Builder);
        }
    }

    private static void AppendStateWord(StringBuilder Builder, string Word, ref bool Any)
    {
        if (Any) Builder.Append(", ");
        Builder.Append(Word);
        Any = true;
    }

    private static string Format(float Value)
    {
        return Value.ToString("0.#", CultureInfo.InvariantCulture);
    }

    private static void AppendTagTree(GameTagContainer Container, StringBuilder Builder)
    {
        Dictionary<string, int> Counts = new();
        HashSet<string> Exact = new();

        foreach (FGameTag Tag in Container)
        {
            string FullPath = Tag.ToString();
            if (string.IsNullOrEmpty(FullPath)) continue;

            Exact.Add(FullPath);

            int Start = 0;
            while (true)
            {
                int Dot = FullPath.IndexOf('.', Start);
                string Prefix = Dot < 0 ? FullPath : FullPath.Substring(0, Dot);
                Counts.TryGetValue(Prefix, out int Count);
                Counts[Prefix] = Count + 1;
                if (Dot < 0) break;
                Start = Dot + 1;
            }
        }

        List<string> Paths = new(Counts.Keys);
        Paths.Sort(StringComparer.Ordinal);

        Builder.Append("\n<color=").Append(LabelColor).Append(">Tags</color>");

        foreach (string Path in Paths)
        {
            int Depth = 0;
            foreach (char Ch in Path)
            {
                if (Ch == '.') Depth++;
            }

            Builder.Append('\n').Append(' ', Depth * 2)
                   .Append(Exact.Contains(Path) ? "* " : "- ")
                   .Append(Path.Substring(Path.LastIndexOf('.') + 1));

            if (Counts[Path] > 1) Builder.Append(" (").Append(Counts[Path]).Append(')');
        }
    }
#endif
}
