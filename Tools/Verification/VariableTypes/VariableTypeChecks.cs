using System;
using Sprint2.Programming;
using Sprint2.Programming.Compilation;
using Sprint2.Programming.Model.Commands;
using UnityEditor;

public static class VariableTypeChecks
{
    public static string Run()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode)
            throw new InvalidOperationException("Run in Edit Mode.");

        const string mapObject = "<block type='unit_map_object'><field name='OBJECT'>313</field></block>";
        const string number = "<block type='unit_int'><field name='VALUE'>7</field></block>";
        const string chase = "<block type='unit_chase' id='chase'><value name='ENTITY'>"
            + "<block type='unit_get' id='read'><field name='NAME'>target</field></block></value></block>";
        const string wrongAssignment = "<block type='unit_set' id='assign'><field name='NAME'>target</field>"
            + "<value name='VALUE'>" + number + "</value></block>";

        string valid = Document(mapObject, chase);
        Require(BlockProgramCompiler.TryCompile(valid, out var program, out var error), error?.Message);
        Require(program.InitialState.Body.Commands[0] is VariableCommand { DeclaredType: "Object" },
            "The map object must override the saved Int type.");

        string invalid = Document(number, chase);
        Require(!BlockProgramCompiler.TryCompile(invalid, out _, out error) && error.SourceBlockId == "read",
            "A numeric variable in an object input must report the variable block.");
        Require(!BlockProgramCompiler.TryCompile(Document(mapObject, wrongAssignment), out _, out error)
            && error.SourceBlockId == "assign", "An incompatible assignment must report the assignment block.");

        var validation = new ProgramValidation();
        validation.Update(new[] { valid, invalid }, 2);
        Require(validation.Errors[0] == null && validation.Errors[1]?.SourceBlockId == "read"
            && validation.Warning(0) != null, "An error in the other robot must block readiness.");
        validation.Update(new[] { valid, valid }, 2);
        Require(validation.Warning(0) == null, "Correcting the other robot must clear the warning.");

        return "PASS: map object type inference, incompatible inputs and assignments, readiness across both robots.";
    }

    private static string Document(string initializer, string next) =>
        "<xml><block type='unit_state' id='state'><field name='NAME'>Main</field>"
        + "<field name='INITIAL'>TRUE</field><field name='DEFAULT'>TRUE</field>"
        + "<next><block type='unit_create' id='create'><field name='NAME'>target</field>"
        + "<field name='TYPE'>Int</field><value name='VALUE'>" + initializer + "</value>"
        + "<next>" + next + "</next></block></next></block></xml>";

    private static void Require(bool condition, string message)
    {
        if (!condition) throw new InvalidOperationException(message);
    }
}
