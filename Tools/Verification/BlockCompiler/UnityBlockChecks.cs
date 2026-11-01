public static class UnityBlockChecks
{
    public static string[] Run()
    {
        if (UnityEditor.EditorApplication.isPlaying)
            throw new System.Exception("Only Edit Mode is allowed.");

        UBlockly.Blockly.Dispose();
        UBlockly.Blockly.Init();

        var results = new System.Collections.Generic.List<string>();
        var workspace = new UBlockly.Workspace();
        try
        {
            UBlockly.Xml.DomToWorkspace(UBlockly.Xml.TextToDom(Sprint2.Programming.ProgramExamples.BasicBlocks), workspace);
            string roundtrip = UBlockly.Xml.DomToText(UBlockly.Xml.WorkspaceToDom(workspace));
            Sprint2.Programming.Model.RobotProgram compiled;
            Sprint2.Programming.Compilation.CompilationError error;
            if (!Sprint2.Programming.Compilation.BlockProgramCompiler.TryCompile(roundtrip, out compiled, out error))
                throw new System.Exception("UBlockly roundtrip: " + error.Message);

            if (compiled.States.Count != 2 || compiled.InitialState.Name != "Начало")
                throw new System.Exception("UBlockly roundtrip lost states.");
        }
        finally
        {
            workspace.Dispose();
        }
        results.Add("Real UBlockly example XML roundtrip compiles.");

        var settings = UBlockly.BlockResMgr.Get();
        foreach (string type in UBlockly.BlockFactory.Instance.GetAllBlockDefinitions().Keys)
        {
            var prefab = settings.LoadBlockViewPrefab(type);
            if (prefab == null)
                throw new System.Exception("Missing block prefab: " + type);
            foreach (var component in prefab.GetComponentsInChildren<UnityEngine.Component>(true))
                if (component == null)
                    throw new System.Exception("Missing script in block prefab: " + type);
        }
        results.Add("Every block definition has a saved prefab with no missing scripts.");

        foreach (string retired in new[] { "unit_start", "unit_forward", "unit_move" })
            if (UBlockly.BlockFactory.Instance.GetAllBlockDefinitions().ContainsKey(retired))
                throw new System.Exception("Retired definition remains: " + retired);
        results.Add("Retired Start and cell/directional movement definitions are absent.");

        var saveType = typeof(Sprint2.Programming.ProgramExamples).Assembly.GetType("Sprint2.Programming.BlockProgramSave");
        var emptyXml = (string)saveType.GetField("Empty").GetRawConstantValue();
        var emptyWorkspace = new UBlockly.Workspace();
        try
        {
            UBlockly.Xml.DomToWorkspace(UBlockly.Xml.TextToDom(emptyXml), emptyWorkspace);
            string xml = UBlockly.Xml.DomToText(UBlockly.Xml.WorkspaceToDom(emptyWorkspace));
            Sprint2.Programming.Model.RobotProgram empty;
            Sprint2.Programming.Compilation.CompilationError error;
            if (!Sprint2.Programming.Compilation.BlockProgramCompiler.TryCompile(xml, out empty, out error)
                || !object.ReferenceEquals(empty.InitialState, empty.DefaultState))
                throw new System.Exception("New empty document failed its UBlockly roundtrip.");
        }
        finally
        {
            emptyWorkspace.Dispose();
        }
        results.Add("New empty document preserves both state markers through UBlockly.");
        return results.ToArray();
    }
}

