using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace ShaderLabCourse
{
    // 仅供课堂操作。Quad 使用的 Shader 不依赖这个脚本。
    [RequireComponent(typeof(Camera))]
    public sealed class Lesson01Lab : MonoBehaviour
    {
        public UniversalRenderPipelineAsset lessonPipeline;
        public MeshRenderer quad;

        Camera view;
        RenderPipelineAsset previous;
        int preset = 1;
        bool hideControls;
        GUIStyle label;
        Font font;
        MaterialPropertyBlock colors;
        static readonly string[] Presets = { "纯色", "材质渐变", "双色实验", "验证课堂题" };

        void OnEnable()
        {
            view = GetComponent<Camera>();
            colors = new MaterialPropertyBlock();
            previous = QualitySettings.renderPipeline;
            if (lessonPipeline) QualitySettings.renderPipeline = lessonPipeline;
        }

        void OnDisable()
        {
            if (lessonPipeline && QualitySettings.renderPipeline == lessonPipeline)
                QualitySettings.renderPipeline = previous;
            if (quad) quad.SetPropertyBlock(null);
        }

        void LateUpdate()
        {
            // 保持实验用正方形在窄窗口中也完整可见。
            view.orthographicSize = Mathf.Max(0.76f, 0.59f / view.aspect);
            if (Input.GetKeyDown(KeyCode.H)) hideControls = !hideControls;
        }

        public void ShowPreset(int index)
        {
            preset = index;
            if (index == 1)
            {
                quad.SetPropertyBlock(null);  // 恢复 Inspector 中的材质值。
                return;
            }

            Color a = Color.black, b = Color.green;
            if (index == 0) a = b = Color.red;
            if (index == 2)
            {
                a = new Color32(83, 52, 229, 255);
                b = new Color32(40, 239, 210, 255);
            }
            colors.SetColor("_ColorA", a);
            colors.SetColor("_ColorB", b);
            quad.SetPropertyBlock(colors);
        }

        void OnGUI()
        {
            if (hideControls || !quad || !view) return;
            if (label == null)
            {
                font = Font.CreateDynamicFontFromOSFont(
                    new[] { "Microsoft YaHei UI", "Microsoft YaHei", "PingFang SC", "Arial" }, 18);
                label = new GUIStyle(GUI.skin.label) { alignment = TextAnchor.MiddleCenter, padding = new RectOffset() };
                if (font) label.font = font;
            }

            float w = Screen.width, h = Screen.height;
            float side = h / (2 * view.orthographicSize);
            float left = (w - side) / 2, top = (h - side) / 2;
            float scale = Mathf.Min(h / 580, w / 510, 1.65f);
            Color mint = new Color32(91, 236, 194, 255);
            Color light = new Color32(213, 226, 236, 255);
            Color panel = new Color32(35, 46, 61, 255);
            Color ink = new Color32(12, 19, 30, 255);
            Vector2 p = Event.current.mousePosition;
            bool inside = new Rect(left, top, side, side).Contains(p);
            float u = inside ? (p.x - left) / side : .5f;
            float v = inside ? 1f - (p.y - top) / side : .5f;
            var oldColor = GUI.color;
            GUI.color = Color.white;

            void Text(Rect rect, string text, Color color, int size)
            {
                label.fontSize = Mathf.Max(8, Mathf.RoundToInt(size * scale));
                label.normal.textColor = color;
                GUI.Label(rect, text, label);
            }

            Text(new Rect(0, top / 2 - 32 * scale, w, 26 * scale),
                "01    /    UV  渐变实验    ·    URP", mint, 15);
            Text(new Rect(0, top / 2 - 5 * scale, w, 26 * scale),
                inside ? $"U   {u:F3}       V   {v:F3}" : "移动鼠标查看 UV      ·      H 隐藏面板", light, 14);
            for (int i = 0; i <= 4; ++i)
            {
                float x = left + side * i / 4;
                GUI.DrawTexture(new Rect(x, top + side + 3, 1, 5 * scale), Texture2D.whiteTexture,
                    ScaleMode.StretchToFill, false, 0, light, 0, 0);
                Text(new Rect(x - 22 * scale, top + side + 8 * scale, 44 * scale, 19 * scale),
                    (i / 4f).ToString("0.00"), light, 12);
            }

            for (int i = 0; i < Presets.Length; i++)
            {
                var r = new Rect(w / 2 + (i - 2) * 110 * scale + 3 * scale,
                    h - top / 2 - 4 * scale, 104 * scale, 33 * scale);
                var bg = i == preset ? mint : (r.Contains(p) ? (Color)new Color32(61, 78, 101, 255) : panel);
                GUI.DrawTexture(r, Texture2D.whiteTexture, ScaleMode.StretchToFill, true, 0, bg, 0, 6 * scale);
                if (GUI.Button(r, GUIContent.none, GUIStyle.none)) ShowPreset(i);
                Text(r, Presets[i], i == preset ? ink : light, 14);
            }
            GUI.color = oldColor;
        }
    }
}
