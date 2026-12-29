using UnityEditor;
using UnityEngine;

namespace CavesOfOoo.Editor
{
    // Inspect the actual paired frames without spawning residents into a save.
    internal sealed class OpenGarlandPreview : EditorWindow
    {
        static readonly string[] Names =
        {
            "Petal Step", "Half the Fruit", "Loose End", "The Answer", "Turning Pair",
            "Borrowed Pollen", "Two Beats", "First Breath", "Many Arms", "Free Leap"
        };

        [MenuItem("Tools/Caves of Ooo/Art/Open Garland")]
        static void Open() => GetWindow<OpenGarlandPreview>("Open Garland").Show();

        Texture2D atlas;
        int rite, frame;
        bool playing = true, slow, cycle = true;
        double last;

        void OnEnable()
        {
            minSize = new Vector2(360, 300);
            atlas = Resources.Load<Texture2D>("Sprites/Live16x24/open-garland");
            last = EditorApplication.timeSinceStartup;
        }

        void Update()
        {
            if (!playing) return;
            double time = EditorApplication.timeSinceStartup;
            double rate = slow ? 7.5 : 15;
            int advance = (int)((time - last) * rate);
            if (advance < 1) return;
            last += advance / rate;
            frame += advance;
            if (cycle) rite = (rite + frame / 48) % Names.Length;
            frame %= 48;
            Repaint();
        }

        void OnGUI()
        {
            if (!atlas)
            {
                EditorGUILayout.HelpBox("Missing Open Garland atlas.", MessageType.Error);
                return;
            }
            using (new EditorGUILayout.HorizontalScope(EditorStyles.toolbar))
            {
                if (GUILayout.Button(playing ? "Pause" : "Play", EditorStyles.toolbarButton, GUILayout.Width(54)))
                {
                    playing = !playing;
                    last = EditorApplication.timeSinceStartup;
                }
                int next = EditorGUILayout.Popup(rite, Names, EditorStyles.toolbarPopup);
                if (next != rite) { rite = next; frame = 0; cycle = false; }
                slow = GUILayout.Toggle(slow, "Half speed", EditorStyles.toolbarButton);
                cycle = GUILayout.Toggle(cycle, "Cycle all", EditorStyles.toolbarButton);
            }
            var area = GUILayoutUtility.GetRect(48, 40, GUILayout.ExpandHeight(true), GUILayout.ExpandWidth(true));
            EditorGUI.DrawRect(area, new Color(.18f, .25f, .22f));
            int scale = Mathf.Max(1, Mathf.FloorToInt(Mathf.Min(area.width / 48, area.height / 40)));
            var dest = new Rect(Mathf.Round(area.center.x) - 24 * scale, Mathf.Round(area.center.y) - 20 * scale,
                48 * scale, 40 * scale);
            float h = 40f / atlas.height;
            var uv = new Rect(frame % 12 / 12f, 1 - (rite * 4 + frame / 12 + 1) * h, 1f / 12, h);
            GUI.DrawTextureWithTexCoords(dest, atlas, uv);
            int selected = EditorGUILayout.IntSlider("Frame", frame + 1, 1, 48) - 1;
            if (selected != frame) { frame = selected; playing = false; }
        }
    }
}
