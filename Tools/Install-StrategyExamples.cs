// Run through Unity CLI eval_file. Saves examples without replacing autosaves.
UBlockly.Blockly.Init();
var compiler = typeof(Sprint2.Programming.ProgramExamples).Assembly
    .GetType("Sprint2.Programming.BlockProgramCompiler")
    .GetMethod("Compile", System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.Static);

System.Xml.Linq.XElement Step(int x, int y)
{
    return System.Xml.Linq.XElement.Parse($@"<block type='unit_move'><value name='DIRECTION'>
        <block type='unit_position'>
        <value name='X'><block type='unit_int'><field name='VALUE'>{x}</field></block></value>
        <value name='Y'><block type='unit_int'><field name='VALUE'>{y}</field></block></value>
        </block></value></block>");
}
System.Xml.Linq.XElement Wait() => new System.Xml.Linq.XElement("block", new System.Xml.Linq.XAttribute("type", "unit_wait"));
void Append(System.Xml.Linq.XElement parent, System.Xml.Linq.XElement block)
{
    while (parent.Element("next") != null) parent = parent.Element("next").Element("block");
    parent.Add(new System.Xml.Linq.XElement("next", block));
}
System.Xml.Linq.XElement Guard()
{
    var source = System.Xml.Linq.XElement.Parse(Sprint2.Programming.ProgramExamples.PushEnemy);
    var body = source.Element("block").Element("next").Element("block");
    body.Remove();
    Append(body, Wait());
    return new System.Xml.Linq.XElement("block", new System.Xml.Linq.XAttribute("type", "unit_repeat"),
        new System.Xml.Linq.XElement("field", new System.Xml.Linq.XAttribute("name", "COUNT"), 64),
        new System.Xml.Linq.XElement("statement", new System.Xml.Linq.XAttribute("name", "BODY"), body));
}
string Program(string route, bool guard = false)
{
    var root = System.Xml.Linq.XElement.Parse("<block type='unit_start' x='30' y='-30' deletable='false' />");
    foreach (char action in route)
    {
        var block = action == 'E' ? Step(1, 0) : action == 'W' ? Step(-1, 0) :
            action == 'N' ? Step(0, 1) : action == 'S' ? Step(0, -1) : Wait();
        Append(root, block);
    }
    if (guard) Append(root, Guard());
    return new System.Xml.Linq.XElement("xml", root).ToString(System.Xml.Linq.SaveOptions.DisableFormatting);
}

var examples = new System.Collections.Generic.Dictionary<string, string[]>
{
    { "Синие - быстрый рейд", new[] { Program("NEEENNWS"), Program("EEENWS"), Program("N", true) } },
    { "Оранжевые - перехват", new[] { Program("SWWWSSEN"), Program("....WWWSEN"), Program("S", true) } },
    { "Синие - учебный захват", new[] { Program(""), Program("EEENWS"), Program("") } },
    { "Оранжевые - наблюдение", new[] { Program(""), Program(""), Program("") } }
};
var directory = System.IO.Path.GetFullPath(System.IO.Path.Combine(UnityEngine.Application.dataPath, "../../Docs/StrategyExamples"));
System.IO.Directory.CreateDirectory(directory);
var results = new System.Collections.Generic.List<object>();
foreach (var example in examples)
{
    var counts = new System.Collections.Generic.List<int>();
    foreach (var xml in example.Value)
    {
        var code = (string)compiler.Invoke(null, new object[] { xml });
        if (!Sprint2.Programming.ProgramCodec.TryDecode(code, out var instructions))
            throw new System.Exception("Example did not compile");
        counts.Add(instructions.Length);
    }
    var json = Newtonsoft.Json.JsonConvert.SerializeObject(new { version = 2, programs = example.Value }, Newtonsoft.Json.Formatting.Indented);
    System.IO.File.WriteAllText(System.IO.Path.Combine(directory, example.Key + ".json"), json);
    Sprint2.Programming.ProgramStorage.Save(example.Key, json);
    results.Add(new { name = example.Key, instructions = counts });
}
return results;
