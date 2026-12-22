using System;
using System.Globalization;
using UnityEngine;

namespace ShaderLabCourse.FuelTank
{
    /// <summary>IMGUI instrument panel. All readings come from the simulation.</summary>
    public sealed class TankGauge : IDisposable
    {
        public enum Action { None, Drain, Refill, TogglePause, ToggleAuto }

        static readonly Color Background = Ink(0x101721), Surface = Ink(0x1B2735), Border = Ink(0x334253);
        static readonly Color Paper = Ink(0xF0F4F8), Muted = Ink(0xA5B5C6), Amber = Ink(0xFFBD57);
        static readonly Color Blue = Ink(0x6FC9FC), Water = Ink(0x245C81);
        static readonly string[] BayLabels = { "1 舱", "2 舱", "3 舱", "4 舱" };
        static readonly CultureInfo Invariant = CultureInfo.InvariantCulture;
        const TextAnchor Left = TextAnchor.MiddleLeft, Right = TextAnchor.MiddleRight, Centre = TextAnchor.MiddleCenter;
        readonly GUIContent content = new GUIContent();
        readonly GUIStyle type = new GUIStyle { clipping = TextClipping.Clip };
        Font chinese, numbers;
        float scale, left, top;

        static Color Ink(int rgb) => new Color32((byte)(rgb >> 16), (byte)(rgb >> 8), (byte)rgb, 255);

        public Action Draw(Rect bounds, float litres, float capacityLitres, float[] bayLitres,
                           float[] wet, float accelerationX, bool paused, bool automatic)
        {
            scale = Mathf.Min(bounds.width / 320f, bounds.height / 720f);
            if (scale <= 0) return Action.None;
            left = (bounds.width - 320 * scale) * .5f;
            top = (bounds.height - 720 * scale) * .5f;
            Color oldColour = GUI.color, oldContent = GUI.contentColor;
            GUI.color = GUI.contentColor = Color.white;
            GUI.BeginGroup(bounds);
            try
            {
                if (Event.current.type == EventType.Repaint)
                {
                    if (!chinese) chinese = Font.CreateDynamicFontFromOSFont(
                        new[] { "Microsoft YaHei", "Microsoft YaHei UI", "SimHei", "PingFang SC", "Noto Sans CJK SC" }, 24);
                    if (!numbers) numbers = Font.CreateDynamicFontFromOSFont(
                        new[] { "Bahnschrift", "Segoe UI", "Arial" }, 32);
                    Paint(new Rect(0, 0, bounds.width, bounds.height), Background);
                    DrawFuel(litres, capacityLitres, paused);
                    DrawBays(bayLitres, capacityLitres, wet);
                    DrawAcceleration(accelerationX);
                    DrawKeys();
                }

                // Reserve the same IDs on every IMGUI event, including Layout.
                Action result = Action.None;
                Button(Action.Drain, 20, 204, "放油   -5%", false, ref result);
                Button(Action.Refill, 165, 204, "加油   +5%", false, ref result);
                Button(Action.TogglePause, 20, 529, paused ? "继续仿真" : "暂停仿真", paused, ref result);
                Button(Action.ToggleAuto, 165, 529, automatic ? "自动摇摆   开" : "自动摇摆   关", automatic, ref result);
                return result;
            }
            finally
            {
                GUI.EndGroup();
                GUI.color = oldColour;
                GUI.contentColor = oldContent;
            }
        }

        void DrawFuel(float litres, float capacity, bool paused)
        {
            float level = capacity > 0 ? Mathf.Clamp01(litres / capacity) : 0;
            // The three rising strokes form a compact level indicator.
            for (int i = 0; i < 3; ++i)
                Bar(20 + 7 * i, 33 - i * 5, 4, 7 + i * 5, Amber);
            Text(51, 12, 160, 36, "燃油监测", 19, Paper);
            Color state = paused ? Amber : Blue;
            Bar(245, 27, 6, 6, state);
            Text(254, 14, 46, 32, paused ? "已暂停" : "仿真中", 13, state, Right);
            Bar(20, 59, 280, 1, Border);

            Text(20, 71, 98, 24, "剩余燃油", 14, Paper);
            Text(113, 71, 187, 24, "总容量  " + capacity.ToString("N0", Invariant) + " L", 13, Muted, Right);
            Text(18, 94, 172, 62, litres.ToString("N0", Invariant), 49, Amber, Left, true);
            float unitX = Mathf.Min(188, 25 + type.CalcSize(content).x / scale);
            Text(unitX, 113, 23, 36, "L", 23, Amber, Left, true);
            Text(211, 102, 89, 50, (level * 100).ToString("0.0", Invariant) + "%", 23, Paper, Right, true);

            // Partial segments preserve the actual fill instead of rounding to a tick.
            for (int i = 0; i < 40; i++)
            {
                float x = 20 + i * 7;
                Bar(x, 159, 5, 13, Border);
                Bar(x, 159, 5 * Mathf.Clamp01(level * 40 - i), 13, Amber);
            }
            Text(20, 174, 40, 19, "0", 12, Muted, Left, true);
            Text(138, 174, 44, 19, "50", 12, Muted, Centre, true);
            Text(251, 174, 49, 19, "100%", 12, Muted, Right, true);
            Bar(20, 259, 280, 1, Border);
        }

        void DrawBays(float[] samples, float capacity, float[] wet)
        {
            Text(20, 270, 120, 28, "各舱油量  L", 15, Paper);
            Bar(213,283,13,2,Amber);
            Text(230, 270, 70, 28, "探针液位", 13, Muted, Right);
            for (int i = 0; i < 4; i++)
            {
                float x = 20 + 72 * i;
                bool available = samples != null && i < samples.Length;
                float value = available ? samples[i] : 0;
                float height = capacity > 0 ? 84 * Mathf.Clamp01(4 * value / capacity) : 0;
                Text(x, 300, 64, 28, available ? value.ToString("N0", Invariant) : "--", 18, Paper, Centre, true);
                Bar(x, 331, 64, 84, Surface);
                Bar(x, 415 - height, 64, height, Water);
                for (int tick = 1; tick < 4; tick++)
                    Bar(x, 331 + tick * 21, tick == 2 ? 10 : 5, 1, Muted);
                if (height > 0) Bar(x, 415 - height, 64, Mathf.Min(2, height), Blue);
                if (wet[i] > .001f) Bar(x+5, 414-82*wet[i], 54, 2, Amber);
                Text(x, 416, 64, 25, BayLabels[i], 13, Muted, Centre);
            }
        }

        void DrawAcceleration(float acceleration)
        {
            float g = acceleration / 9.80665f;
            Text(20, 447, 150, 31, "横向加速度", 14, Paper);
            Text(172, 447, 128, 31, g.ToString("+0.00;-0.00;0.00", Invariant) + " g", 19, Blue, Right, true);
            // Symmetric scale, +/- two standard gravities.
            float tip = 160 + 138 * Mathf.Clamp(g*.5f, -1, 1);
            Bar(22, 490, 276, 3, Border);
            Bar(Mathf.Min(160, tip), 490, Mathf.Abs(tip - 160), 3, Blue);
            for (int i = -10; i <= 10; ++i)
            {
                int h = i % 5 == 0 ? 9 : 4;
                Bar(160 + i * 13.8f, 489 - h, 1, h, i == 0 ? Paper : Muted);
            }
            Bar(tip - 2, 484, 4, 15, Blue);
            Bar(20, 514, 280, 1, Border);
        }

        void DrawKeys()
        {
            Bar(20, 582, 280, 1, Border);
            Key(20, 599, "Space", "暂停 / 继续");
            Key(170, 599, "R", "重置");
            Key(20, 627, "A / D", "左右");
            Key(170, 627, "W / S", "前后");
            Key(20, 655, "1 2 3", "切换视图");
            Key(170, 655, "Tab", "隐藏面板");
            Key(20, 683, "左键", "拖动旋转");
            Key(170, 683, "滚轮", "缩放");
        }

        void Key(float x, float y, string key, string label)
        {
            Bar(x, y, 48, 21, Surface);
            Text(x, y, 48, 21, key, 12, Paper, Centre);
            Text(x + 58, y, 83, 21, label, 13, Muted);
        }

        void Button(Action action, float x, float y, string label, bool active, ref Action result)
        {
            Rect rect = Box(x, y, 135, 35);
            var e = Event.current;
            int id = GUIUtility.GetControlID((int)action, FocusType.Passive, rect);
            bool hover = rect.Contains(e.mousePosition);
            switch (e.GetTypeForControl(id))
            {
                case EventType.MouseDown when hover && e.button == 0:
                    GUIUtility.hotControl = id;
                    e.Use();
                    break;
                case EventType.MouseUp when GUIUtility.hotControl == id && e.button == 0:
                    GUIUtility.hotControl = 0;
                    if (hover) result = action;
                    e.Use();
                    break;
                case EventType.Repaint:
                    bool pressed = GUIUtility.hotControl == id && hover;
                    Color accent = action == Action.ToggleAuto ? Blue : Amber;
                    Paint(rect, hover || active ? accent : Border);
                    Bar(x + 1, y + 1, 133, 33, pressed ? accent : active ? Ink(0x213342) : hover ? Border : Surface);
                    Text(x, y, 135, 35, label, 14, pressed ? Background : active ? accent : Paper, Centre);
                    break;
            }
        }

        // Round edges after scaling, and rasterize fonts at the actual display size.
        Rect Box(float x, float y, float w, float h) => Rect.MinMaxRect(
            Mathf.Round(left + x * scale), Mathf.Round(top + y * scale),
            Mathf.Round(left + (x + w) * scale), Mathf.Round(top + (y + h) * scale));

        static void Paint(Rect rect, Color colour)
        {
            if (rect.width > 0 && rect.height > 0)
                GUI.DrawTexture(rect, Texture2D.whiteTexture, ScaleMode.StretchToFill, true, 0, colour, 0, 0);
        }

        void Bar(float x, float y, float w, float h, Color colour) => Paint(Box(x, y, w, h), colour);

        void Text(float x, float y, float w, float h, string value, int size, Color colour,
                  TextAnchor align = Left, bool numeric = false)
        {
            content.text = value;
            type.font = numeric ? numbers : chinese;
            type.fontSize = Mathf.Max(1, Mathf.RoundToInt(size * scale));
            type.alignment = align;
            type.normal.textColor = colour;
            type.Draw(Box(x, y, w, h), content, false, false, false, false);
        }

        public void Dispose()
        {
            type.font = null;
            Release(chinese);
            Release(numbers);
            chinese = numbers = null;
        }

        static void Release(Font font)
        {
            if (!font) return;
            if (Application.isPlaying) UnityEngine.Object.Destroy(font);
            else UnityEngine.Object.DestroyImmediate(font);
        }
    }
}
