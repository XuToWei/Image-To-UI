using System;
using System.IO;
using System.Linq;
using Newtonsoft.Json.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.UIElements;

namespace ImageToUI.Editor
{
    public sealed class UiPrefabGeneratorWindow : EditorWindow
    {
        [MenuItem("Tools/Image to UI/Generate Prefab")]
        private static void Open()
        {
            var window = GetWindow<UiPrefabGeneratorWindow>();
            window.titleContent = new GUIContent("Generate UI Prefab");
            window.minSize = new Vector2(420, 320);
        }

        public void CreateGUI()
        {
            var root = rootVisualElement;
            var scriptPath = AssetDatabase.GetAssetPath(MonoScript.FromScriptableObject(this));
            var template = AssetDatabase.LoadAssetAtPath<VisualTreeAsset>(Path.ChangeExtension(scriptPath, ".uxml"));
            template.CloneTree(root);
            var structure = root.Q<TextField>("structurePath");
            var assets = root.Q<TextField>("assetsPath");
            var output = root.Q<TextField>("prefabPath");
            var font = root.Q<TextField>("defaultFontPath");
            var fontMap = root.Q<TextField>("fontMap");
            var overwrite = root.Q<Toggle>("overwrite");
            var details = root.Q<Foldout>("details");
            var status = root.Q<HelpBox>("status");

            root.Q<Button>("browseStructure").clicked += () => SetIfChosen(structure,
                EditorUtility.OpenFilePanel("Choose UI structure", "", "json"));
            root.Q<Button>("addFolder").clicked += () =>
            {
                var folder = EditorUtility.OpenFolderPanel("Add sprite folder", "", "");
                if (folder.Length > 0) assets.value = string.IsNullOrWhiteSpace(assets.value) ? folder : assets.value.TrimEnd() + "\n" + folder;
            };
            root.Q<Button>("browseOutput").clicked += () => SetIfChosen(output,
                EditorUtility.SaveFilePanelInProject("Choose prefab destination", "View", "prefab", "Choose a path under Assets."));
            root.Q<Button>("browseFont").clicked += () => SetIfChosen(font,
                EditorUtility.OpenFilePanelWithFilters("Choose default font", "", new[] { "Font", "ttf,otf" }));

            root.Q<Button>("generate").clicked += () =>
            {
                details.AddToClassList("hidden");
                status.RemoveFromClassList("hidden");
                try
                {
                    var roots = assets.value.Split(new[] { '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries)
                        .Select(path => path.Trim()).Where(path => path.Length > 0);
                    var options = new JObject
                    {
                        ["structurePath"] = structure.value.Trim(),
                        ["assetsPath"] = new JArray(roots),
                        ["prefabPath"] = output.value.Trim(),
                        ["defaultFontPath"] = font.value.Trim(),
                        ["overwrite"] = overwrite.value
                    };
                    if (!string.IsNullOrWhiteSpace(fontMap.value)) options["fontMap"] = JObject.Parse(fontMap.value);
                    var result = JObject.FromObject(UiPrefabBuilder.Build(options));
                    var path = (string)result["prefabPath"];
                    var warnings = result["warnings"].Values<string>().ToArray();
                    status.messageType = warnings.Length == 0 ? HelpBoxMessageType.Info : HelpBoxMessageType.Warning;
                    status.text = "Generated " + path;
                    if (warnings.Length > 0) status.text += "\n" + string.Join("\n", warnings);
                    root.Q<TextField>("report").value = result.ToString();
                    details.RemoveFromClassList("hidden");
                    var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
                    Selection.activeObject = prefab;
                    EditorGUIUtility.PingObject(prefab);
                }
                catch (Exception ex)
                {
                    status.messageType = HelpBoxMessageType.Error;
                    status.text = ex.Message;
                }
            };
        }

        private static void SetIfChosen(TextField field, string path)
        {
            if (!string.IsNullOrEmpty(path)) field.value = path;
        }
    }
}
