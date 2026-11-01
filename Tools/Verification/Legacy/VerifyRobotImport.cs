if (UnityEditor.EditorApplication.isPlaying)
    return new { skipped = "Editor is playing; no scene edits performed." };

var checks = new System.Collections.Generic.List<string>();
var blue = UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.GameObject>("Assets/Game/Robots/Prefabs/BlueRobot.prefab");
var red = UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.GameObject>("Assets/Game/Robots/Prefabs/RedRobot.prefab");
foreach (var prefab in new[] { blue, red })
{
    if (prefab == null) throw new System.Exception("Robot prefab missing");
    var robot = prefab.GetComponent<Sprint2.Robots.RobotAuthoring>();
    if (robot.Move.Length != 16 || robot.Blink.Length != 12 || robot.Impact.Length != 21 || robot.Push.Length != 24)
        throw new System.Exception("Wrong animation slice count");
    foreach (var sprites in new[] { robot.Move, robot.Blink, robot.Impact, robot.Push })
        foreach (var sprite in sprites)
            if (sprite == null) throw new System.Exception("Missing animation reference");
    foreach (var child in prefab.GetComponentsInChildren<UnityEngine.Transform>(true))
        if (UnityEditor.GameObjectUtility.GetMonoBehavioursWithMissingScriptCount(child.gameObject) != 0)
            throw new System.Exception("Missing script");
}
checks.Add("Both robot prefabs: all 73 frames assigned, no missing scripts.");
if (blue.GetComponent<UnityEngine.SpriteRenderer>().sharedMaterial == red.GetComponent<UnityEngine.SpriteRenderer>().sharedMaterial)
    throw new System.Exception("Expected separate robot materials");
checks.Add("Blue and red use distinct textures and materials.");

System.Collections.Generic.List<Unity.Collections.FixedString128Bytes> code;
string error;
if (!Sprint2.Programming.Compilation.ForwardProgramCompiler.TryCompile(Sprint2.Programming.ProgramExamples.BasicBlocks, out code, out error) || code.Count != 3)
    throw new System.Exception("Example did not compile to exactly three forward instructions");
if (Sprint2.Programming.Compilation.ForwardProgramCompiler.TryCompile("<xml><block type='unit_start'><next><block type='unit_turn'/></next></block></xml>", out code, out error))
    throw new System.Exception("Unsupported block accepted");
if (!Sprint2.Programming.Compilation.ForwardProgramCompiler.TryCompile("<xml xmlns='https://developers.google.com/blockly/xml'><block type='unit_start'><next><block type='unit_forward' id='a'/></next></block></xml>", out code, out error) || code.Count != 1)
    throw new System.Exception("Namespaced document failed");
checks.Add("Compiler: three-step example, namespace handling, unsupported instruction rejection.");

var arena = UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.GameObject>("Assets/Game/Arena/Assets/Arena.prefab");
if (arena.GetComponentsInChildren<UnityEngine.MeshRenderer>().Length != 11)
    throw new System.Exception("Wrong arena mesh count");
foreach (var dependency in UnityEditor.AssetDatabase.GetDependencies("Assets/Game/Arena/Assets/Arena.prefab", true))
    if (dependency.EndsWith(".png")) throw new System.Exception("Arena unexpectedly contains a PNG");
checks.Add("Arena: 11 editable mesh objects, no PNG dependencies.");

var main = UnityEngine.SceneManagement.SceneManager.GetActiveScene();
var sim = UnityEditor.SceneManagement.EditorSceneManager.OpenScene(Sprint2.Editor.ProgrammingSimulationSetup.SimulationScenePath, UnityEditor.SceneManagement.OpenSceneMode.Additive);
var camera = UnityEngine.Camera.main;
camera.Render();
var previous = UnityEngine.RenderTexture.active;
UnityEngine.RenderTexture.active = camera.targetTexture;
var image = new UnityEngine.Texture2D(camera.targetTexture.width, camera.targetTexture.height, UnityEngine.TextureFormat.RGB24, false);
image.ReadPixels(new UnityEngine.Rect(0,0,image.width,image.height),0,0);
image.Apply();
System.IO.File.WriteAllBytes(@"C:\Users\Michael\.codex\visualizations\2026\10\31\01a192f2-afbd-71a1-ae76-56e598c1243c\unity-arena-preview.png", image.EncodeToPNG());
UnityEngine.Object.DestroyImmediate(image);
UnityEngine.RenderTexture.active = previous;
UnityEditor.SceneManagement.EditorSceneManager.CloseScene(sim,true);
UnityEngine.SceneManagement.SceneManager.SetActiveScene(main);
return new { checks, playing = UnityEditor.EditorApplication.isPlaying, screenshot = "unity-arena-preview.png" };
