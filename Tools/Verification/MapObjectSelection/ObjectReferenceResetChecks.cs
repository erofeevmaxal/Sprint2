using System;
using System.Linq;
using System.Reflection;
using System.Xml.Linq;
using Sprint2.Programming;
using UnityEditor;

public static class ObjectReferenceResetChecks
{
    public static string Run()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode) throw new Exception("Edit Mode only.");
        var type = typeof(ProgrammingMenu).Assembly.GetType("Sprint2.Programming.MapSelectionReferences");
        var clear = type.GetMethod("ClearObjectReferences", BindingFlags.Static | BindingFlags.NonPublic);
        string xml = "<xml><variables><variable id='v'>target</variable></variables>"
            + "<block type='unit_state' id='state'><field name='NAME'>Main</field><next>"
            + "<block type='unit_navigate_to_object' id='move'><value name='ENTITY'>"
            + "<block type='unit_map_object' id='upgrade'><field name='OBJECT'>307|Upgrade</field></block></value>"
            + "<next><block type='unit_map_area' id='zone'><field name='AREA'>12|Zone</field></block></next>"
            + "</block></next></block>"
            + "<block type='unit_map_point' id='point'><field name='POINT'>1.5;-2|Point</field></block>"
            + "<block type='unit_map_area' id='rectangle'><field name='AREA'>1;2;3;4|Area</field></block>"
            + "<block type='unit_map_object' id='empty'><field name='OBJECT'>Выбрать на карте</field></block></xml>";
        string result = (string)clear.Invoke(null, new object[] { xml });
        var before = XElement.Parse(xml);
        var after = XElement.Parse(result);
        foreach (var id in new[] { "upgrade", "zone" })
        {
            var block = after.Descendants("block").Single(value => (string)value.Attribute("id") == id);
            if (block.Element("field").Value != "Выбрать на карте")
                throw new Exception($"Stale {id} reference remains.");
        }
        foreach (var id in new[] { "point", "rectangle", "empty" })
        {
            var oldBlock = before.Descendants("block").Single(value => (string)value.Attribute("id") == id);
            var newBlock = after.Descendants("block").Single(value => (string)value.Attribute("id") == id);
            if (!XNode.DeepEquals(oldBlock, newBlock)) throw new Exception($"Reset changed {id}.");
        }
        if (before.Descendants("block").Count() != after.Descendants("block").Count()
            || !XNode.DeepEquals(before.Element("variables"), after.Element("variables"))
            || after.Descendants("field").Single(value => (string)value.Attribute("name") == "NAME").Value != "Main")
            throw new Exception("Reset changed program structure or variables.");
        if ((string)clear.Invoke(null, new object[] { result }) != result)
            throw new Exception("Repeated reset changed the program.");
        return "PASS: object and zone references reset; blocks, variables, map points and rectangle areas survive; repeated reset is stable. No Play Mode.";
    }
}
