using System.IO;
using CavesOfOoo.Rendering;
using UnityEditor;
using UnityEngine;

namespace CavesOfOoo.Editor
{
    // Both atlases are drawn at the same world size and the same instant.
    internal sealed class WildlifeDetailPreview : EditorWindow
    {
        const string Path = "Sprites/Live16x24/Wildlife/";
        const string TitlesPath = "Tools/Live16x24/Wildlife/behaviors.json";
        static readonly string[] Animals = { "Reedback Grazer", "Gin Frog" };
        static readonly string[] AnimalsInGame = { "ReedbackGrazer-Field", "GinFrog-Marsh" };
        static readonly string[] Studies = { "ReedbackGrazer", "GinFrog" };

        [System.Serializable]
        sealed class Behaviors
        {
            public string[] ReedbackGrazer = null;
            public string[] GinFrog = null;
        }

        [SerializeField] int animal, behavior, frame;
        [SerializeField] bool playing = true, slow, cycle = true, preview;
        double last;
        Behaviors labels;
        Texture2D original, study;

        [MenuItem("Tools/Caves of Ooo/Art/Wildlife Resolution Study")]
        static void Open() => GetWindow<WildlifeDetailPreview>("Wildlife at 3×").Show();

        void OnEnable()
        {
            minSize = new Vector2(540, 368);
            if (File.Exists(TitlesPath))
                labels = JsonUtility.FromJson<Behaviors>(File.ReadAllText(TitlesPath));
            LoadPair();
            EnvironmentSpriteRenderer.PreviewDetailedWildlife = preview;
        }

        void OnDisable() => EnvironmentSpriteRenderer.PreviewDetailedWildlife = false;

        void LoadPair()
        {
            original = Resources.Load<Texture2D>(Path + AnimalsInGame[animal]);
            study = Resources.Load<Texture2D>(Path + "Detail/" + Studies[animal]);
            last = EditorApplication.timeSinceStartup;
        }

        void Update()
        {
            if (!playing) return;
            double speed = slow ? 6 : 12;
            int steps = (int)((EditorApplication.timeSinceStartup - last) * speed);
            if (steps < 1) return;
            last += steps / speed;
            frame += steps;
            if (cycle) behavior = (behavior + frame / 36) % 10;
            frame %= 36;
            Repaint();
        }

        void OnGUI()
        {
            if (!original || !study || labels?.GinFrog == null || labels.ReedbackGrazer == null)
            {
                EditorGUILayout.HelpBox("Import both wildlife sheets and the behavior list.", MessageType.Warning);
                if (GUILayout.Button("Reload")) OnEnable();
                return;
            }
            using (new EditorGUILayout.HorizontalScope(EditorStyles.toolbar))
            {
                int next = EditorGUILayout.Popup(animal, Animals, EditorStyles.toolbarPopup);
                if (animal != next)
                {
                    animal = next;
                    behavior = frame = 0;
                    LoadPair();
                }
                int selected = EditorGUILayout.Popup(behavior,
                    animal == 0 ? labels.ReedbackGrazer : labels.GinFrog, EditorStyles.toolbarPopup);
                if (selected != behavior)
                {
                    behavior = selected;
                    cycle = false;
                    frame = 0;
                    last = EditorApplication.timeSinceStartup;
                }
                if (GUILayout.Button(playing ? "Pause" : "Play", EditorStyles.toolbarButton))
                {
                    playing = !playing;
                    last = EditorApplication.timeSinceStartup;
                }
                slow = GUILayout.Toggle(slow, "Half speed", EditorStyles.toolbarButton);
                cycle = GUILayout.Toggle(cycle, "Cycle all", EditorStyles.toolbarButton);
            }
            var area = GUILayoutUtility.GetRect(1, 1, GUILayout.ExpandHeight(true), GUILayout.ExpandWidth(true));
            EditorGUI.DrawRect(area, new Color(.12f,.21f,.22f));
            float zoom = Mathf.Max(1, Mathf.Floor(Mathf.Min(area.width * .5f, area.height - 30) / 96));
            int pose = behavior * 36 + frame;
            var uv = new Rect(pose % 18 / 18f, 1f - (pose / 18 + 1) / 20f, 1f/18, 1f/20);

            void Paint(float x, Texture2D texture, string description)
            {
                var square = new Rect(Mathf.Round(x - 48*zoom), Mathf.Round(area.center.y - 48*zoom - 10),
                    96*zoom, 96*zoom);
                GUI.DrawTextureWithTexCoords(square, texture, uv);
                GUI.Label(new Rect(x-115, area.yMax-26, 230, 22), description, EditorStyles.centeredGreyMiniLabel);
            }
            Paint(area.width*.25f, original, "Original   ·   16 pixels per unit");
            Paint(area.width*.75f, study, "3×   ·   48 pixels per unit");
            int n = EditorGUILayout.IntSlider("Frame", frame + 1, 1, 36) - 1;
            if (n != frame) { frame = n; playing = false; }
            preview = EditorGUILayout.ToggleLeft("Preview 3× idles in Play Mode while this window is open", preview);
            EnvironmentSpriteRenderer.PreviewDetailedWildlife = preview;
        }
    }
}
