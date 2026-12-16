using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace ShaderToyCases.EndfieldCharacter
{
    public sealed class CharacterViewerUI : MonoBehaviour
    {
        private CharacterStudy study;
        private Font font;
        private Text angle, renderLabel;
        private Image fullButton, portraitButton;
        private Slider lightSlider;
        private readonly List<Action> refresh = new List<Action>();
        private readonly Color textColor = new Color(0.14f, 0.18f, 0.19f);
        private readonly Color muted = new Color(0.47f, 0.51f, 0.53f);
        private readonly Color accent = new Color(0.15f, 0.37f, 0.36f);
        private readonly Color rule = new Color(0.87f, 0.89f, 0.89f);

        public void Initialize(CharacterStudy owner)
        {
            study = owner;
            font = Font.CreateDynamicFontFromOSFont(new[] { "Microsoft YaHei", "Segoe UI", "Arial" }, 16);
            if (font == null) font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            var canvas = gameObject.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceCamera;
            canvas.worldCamera = study.viewCamera;
            canvas.planeDistance = 0.2f;
            canvas.sortingOrder = 10;
            var scaler = gameObject.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1440, 900);
            scaler.matchWidthOrHeight = 1;
            gameObject.AddComponent<GraphicRaycaster>();
            if (EventSystem.current == null) new GameObject("Viewer input", typeof(EventSystem), typeof(StandaloneInputModule));

            RectTransform header = Rect("Header", transform, new Vector2(0, 1), new Vector2(1, 1), new Vector2(0, 1), Vector2.zero, new Vector2(0, 68));
            Fill(header, new Color(0.98f, 0.984f, 0.985f));
            Label(header, "ASTER", 28, 13, 140, 40, 24, textColor, true);
            Label(header, "角色渲染研究", 148, 23, 240, 26, 13, muted);
            RectTransform status = Rect("Status", header, Vector2.one, Vector2.one, Vector2.one, new Vector2(-28, -21), new Vector2(250, 26));
            Text statusLabel = status.gameObject.AddComponent<Text>();
            Style(statusLabel, "URP 14  /  实时渲染", 12, muted);
            statusLabel.alignment = TextAnchor.MiddleRight;
            Line(header, 0, 67, 0, true);

            RectTransform panel = Rect("Inspector", transform, new Vector2(1, 0), Vector2.one, Vector2.one, new Vector2(0, -68), new Vector2(280, -112));
            Fill(panel, new Color(0.975f, 0.98f, 0.98f));
            Label(panel, "场景设置", 24, 26, 220, 30, 17, textColor, true);
            Label(panel, "镜头", 24, 81, 220, 24, 12, muted);
            fullButton = Button(panel, "全身", 24, 113, 112, () => study.SetPortrait(false));
            portraitButton = Button(panel, "半身", 144, 113, 112, () => study.SetPortrait(true));
            Line(panel, 24, 171, 232);
            Label(panel, "光照", 24, 191, 220, 24, 12, muted);
            angle = Label(panel, "", 170, 191, 86, 24, 12, textColor);
            angle.alignment = TextAnchor.MiddleRight;
            var sliderRect = RectAt(panel, "Light angle", 24, 231, 232, 20);
            Fill(sliderRect, new Color(0, 0, 0, 0));
            var track = RectAt(sliderRect, "Track", 0, 9, 232, 2); Fill(track, rule);
            var handle = RectAt(sliderRect, "Handle", 0, 3, 12, 14); var handleImage = Fill(handle, accent);
            var slider = sliderRect.gameObject.AddComponent<Slider>();
            lightSlider = slider;
            slider.handleRect = handle; slider.targetGraphic = handleImage;
            handle.sizeDelta = new Vector2(10, -8);
            handle.anchoredPosition = new Vector2(0, -4);
            slider.minValue = -180; slider.maxValue = 180; slider.value = study.lightAngle;
            slider.onValueChanged.AddListener(v => study.lightAngle = v);
            Toggle(panel, "自动旋转光源", 24, 269, () => study.rotateLight, v => study.rotateLight = v);
            Line(panel, 24, 321, 232);
            Label(panel, "渲染", 24, 340, 220, 24, 12, muted);
            Toggle(panel, "轮廓描边", 24, 381, () => study.outlines.activeSelf, v => study.outlines.SetActive(v));
            Toggle(panel, "环境遮蔽", 24, 423, () => study.ambientOcclusion.isActive, v => study.ambientOcclusion.SetActive(v));
            Toggle(panel, "颜色调整", 24, 465, () => study.volume.enabled, v => study.volume.enabled = v);
            Line(panel, 24, 523, 232);
            Label(panel, "材质分解", 24, 542, 220, 24, 12, muted);
            GameObject menu = null;
            var debug = Button(panel, "Render mode", 24, 580, 232, () => menu.SetActive(!menu.activeSelf));
            renderLabel = debug.GetComponentInChildren<Text>();
            Button(panel, "恢复视角", 24, 632, 232, study.ResetView);
            var menuRect = RectAt(panel, "视图菜单", 24, 376, 232, 196);
            menu = menuRect.gameObject;
            Fill(menuRect, Color.white);
            string[] modes = { "最终画面", "基础色", "光照 / SDF", "表面法线", "高光 / 边缘光" };
            for (int i = 0; i < modes.Length; i++)
            {
                int selected = i;
                Button(menuRect, modes[i], 6, 3 + i * 38, 220, () => { study.DebugView = selected; menu.SetActive(false); });
            }
            menu.SetActive(false);

            RectTransform footer = Rect("Footer", transform, Vector2.zero, Vector2.right, Vector2.zero, Vector2.zero, new Vector2(0, 44));
            Fill(footer, new Color(0.98f, 0.984f, 0.985f));
            Label(footer, "ASTER  /  01", 28, 8, 280, 25, 12, muted);
            Line(footer, 0, 0, 0, true);
            Label(footer, "原创角色", 220, 8, 200, 25, 12, muted);
        }

        private void Update()
        {
            if (study == null) return;
            angle.text = Mathf.RoundToInt(study.lightAngle) + "°";
            lightSlider.SetValueWithoutNotify(study.lightAngle);
            foreach (var update in refresh) update();
            fullButton.color = study.closeUp ? Color.white : new Color(0.86f, 0.92f, 0.91f);
            portraitButton.color = study.closeUp ? new Color(0.86f, 0.92f, 0.91f) : Color.white;
            renderLabel.text = new[] { "最终画面", "基础色", "光照 / SDF", "表面法线", "高光 / 边缘光" }[study.DebugView] + "   ▾";
        }

        public void VerifyBindings()
        {
            Click("全身");
            if (study.closeUp) throw new InvalidOperationException("Full-body button failed");
            Click("半身");
            if (!study.closeUp) throw new InvalidOperationException("Portrait button failed");
            float savedAngle = study.lightAngle;
            lightSlider.value = 67;
            if (Mathf.Abs(study.lightAngle - 67) > 0.01f) throw new InvalidOperationException("Light slider failed");
            lightSlider.value = savedAngle;
            Click("Render mode");
            Click("表面法线");
            if (study.DebugView != 3) throw new InvalidOperationException("Render-mode menu failed");
            Click("Render mode");
            Click("最终画面");
            bool original = study.ambientOcclusion.isActive;
            foreach (var button in GetComponentsInChildren<Button>(true))
            {
                if (button.transform.parent.name != "环境遮蔽") continue;
                button.onClick.Invoke();
                if (study.ambientOcclusion.isActive == original) throw new InvalidOperationException("AO toggle failed");
                button.onClick.Invoke();
            }
            Debug.Log("VIEWER_CONTROLS_OK camera/light/menu/AO");
        }

        private void Click(string buttonName)
        {
            foreach (var button in GetComponentsInChildren<Button>(true))
            {
                if (button.name != buttonName) continue;
                ExecuteEvents.Execute(button.gameObject, new PointerEventData(EventSystem.current), ExecuteEvents.pointerClickHandler);
                return;
            }
            throw new InvalidOperationException("Missing button: " + buttonName);
        }

        private void Toggle(Transform parent, string name, float x, float y, Func<bool> read, Action<bool> write)
        {
            var root = RectAt(parent, name, x, y, 232, 30);
            Label(root, name, 0, 0, 180, 30, 14, textColor);
            var track = RectAt(root, "Toggle", 198, 6, 34, 18);
            var image = Fill(track, read() ? accent : rule);
            var thumb = RectAt(track, "Thumb", read() ? 18 : 2, 2, 14, 14);
            Fill(thumb, Color.white);
            var button = track.gameObject.AddComponent<Button>();
            button.onClick.AddListener(() =>
            {
                bool value = !read(); write(value);
                image.color = value ? accent : rule;
                thumb.anchoredPosition = new Vector2(value ? 18 : 2, -2);
            });
            refresh.Add(() =>
            {
                image.color = read() ? accent : rule;
                thumb.anchoredPosition = new Vector2(read() ? 18 : 2, -2);
            });
        }

        private Image Button(Transform parent, string name, float x, float y, float width, Action action)
        {
            var r = RectAt(parent, name, x, y, width, 38);
            var image = Fill(r, Color.white);
            var border = r.gameObject.AddComponent<Outline>(); border.effectColor = rule; border.effectDistance = new Vector2(1, -1);
            var button = r.gameObject.AddComponent<Button>(); button.targetGraphic = image;
            var colors = button.colors; colors.highlightedColor = new Color(0.9f, 0.94f, 0.94f); colors.pressedColor = new Color(0.8f, 0.88f, 0.87f); button.colors = colors;
            button.onClick.AddListener(() => action());
            var label = Label(r, name, 0, 0, width, 38, 13, textColor);
            label.alignment = TextAnchor.MiddleCenter;
            return image;
        }

        private Text Label(Transform parent, string value, float x, float y, float w, float h, int size, Color color, bool bold = false)
        {
            var r = RectAt(parent, value, x, y, w, h);
            var label = r.gameObject.AddComponent<Text>(); Style(label, value, size, color);
            label.fontStyle = bold ? FontStyle.Bold : FontStyle.Normal;
            return label;
        }

        private void Style(Text label, string value, int size, Color color)
        {
            label.font = font; label.text = value; label.fontSize = size; label.color = color;
            label.alignment = TextAnchor.MiddleLeft; label.raycastTarget = false;
            label.horizontalOverflow = HorizontalWrapMode.Wrap;
        }

        private void Line(Transform parent, float x, float y, float width, bool stretch = false)
        {
            var r = RectAt(parent, "Divider", x, y, width, 1);
            if (stretch) r.anchorMax = new Vector2(1, 1);
            Fill(r, rule).raycastTarget = false;
        }

        private static Image Fill(RectTransform r, Color color) { var image = r.gameObject.AddComponent<Image>(); image.color = color; return image; }
        private static RectTransform RectAt(Transform parent, string name, float x, float y, float w, float h) => Rect(name, parent, Vector2.up, Vector2.up, Vector2.up, new Vector2(x, -y), new Vector2(w, h));
        private static RectTransform Rect(string name, Transform parent, Vector2 min, Vector2 max, Vector2 pivot, Vector2 position, Vector2 size)
        {
            var r = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
            r.SetParent(parent, false); r.anchorMin = min; r.anchorMax = max; r.pivot = pivot; r.anchoredPosition = position; r.sizeDelta = size;
            return r;
        }
    }
}
