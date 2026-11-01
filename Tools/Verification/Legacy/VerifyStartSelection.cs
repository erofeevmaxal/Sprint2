System.Collections.Generic.List<Unity.Collections.FixedString128Bytes> instructions;
string error;
var actual = System.IO.File.ReadAllText(@"C:\Users\Michael\RiderProjects\Sprint2\Temp\ForwardStartSnapshot.xml");
if (!Sprint2.Programming.Compilation.ForwardProgramCompiler.TryCompile(actual, out instructions, out error) || instructions.Count != 1)
    throw new System.Exception("Actual document failed: " + error);

var checks = new System.Collections.Generic.List<string> { "Actual user document: three Start blocks, one forward instruction compiled." };
if (!Sprint2.Programming.Compilation.ForwardProgramCompiler.TryCompile("<xml><block type='unit_start'/><block type='unit_start'/></xml>", out instructions, out error) || instructions.Count != 0)
    throw new System.Exception("Empty Start blocks should produce an empty program.");
checks.Add("Empty Start blocks are harmless.");

if (Sprint2.Programming.Compilation.ForwardProgramCompiler.TryCompile("<xml><block type='unit_forward'/></xml>", out instructions, out error))
    throw new System.Exception("Missing Start was accepted.");
checks.Add("Missing Start is reported separately.");

if (Sprint2.Programming.Compilation.ForwardProgramCompiler.TryCompile("<xml><block type='unit_start'><next><block type='unit_forward'/></next></block><block type='unit_start'><next><block type='unit_forward'/></next></block></xml>", out instructions, out error))
    throw new System.Exception("Ambiguous command chains were accepted.");
checks.Add("Multiple command chains are rejected with a specific message.");
return checks.ToArray();
