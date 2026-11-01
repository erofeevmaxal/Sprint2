int compilerCases = 0;
int movementCases = 0;
int animationCases = 0;

void CheckProgram(string xml, bool expectedSuccess, int expectedInstructions)
{
    bool success = Sprint2.Programming.Compilation.ForwardProgramCompiler.TryCompile(xml, out var instructions, out var error);
    if (success != expectedSuccess || (success && instructions.Count != expectedInstructions))
        throw new System.Exception("Compiler regression: " + error);
    compilerCases++;
}

CheckProgram(System.IO.File.ReadAllText(@"C:\Users\Michael\RiderProjects\Sprint2\Temp\ForwardStartSnapshot.xml"), true, 1);
CheckProgram(Sprint2.Programming.ProgramExamples.BasicBlocks, true, 3);
CheckProgram("<xml><block type='unit_start'/><block type='unit_start'/></xml>", true, 0);
CheckProgram("<xml><block type='unit_forward'/></xml>", false, 0);
CheckProgram("<xml><block type='unit_start'><next><block type='unit_forward'/></next></block><block type='unit_start'><next><block type='unit_forward'/></next></block></xml>", false, 0);
CheckProgram("<xml xmlns='urn:blockly'><block type='unit_start'><next><block type='unit_forward'/></next></block></xml>", true, 1);
CheckProgram("<xml><block type='unit_start'><next><block type='unit_turn'/></next></block></xml>", false, 0);
CheckProgram("<xml><block type='unit_start'><next><block type='unit_turn' disabled='true'><next><block type='unit_forward'/></next></block></next></block></xml>", true, 1);

var methodFlags = System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.NonPublic;
var nextPositionMethod = typeof(Sprint2.Robots.RobotMovementSystem).GetMethod("GetNextPosition", methodFlags);

void CheckPosition(Unity.Mathematics.float2 target, float deltaTime, Unity.Mathematics.float2 expected)
{
    var position = (Unity.Mathematics.float2)nextPositionMethod.Invoke(null,
        new object[] { new Unity.Mathematics.float2(0,0), target, 3f, deltaTime });
    if (Unity.Mathematics.math.distancesq(position, expected) > 0.00000001f)
        throw new System.Exception("Movement regression: " + position);
    movementCases++;
}

CheckPosition(new Unity.Mathematics.float2(1,0), 0.1f, new Unity.Mathematics.float2(0.3f,0));
CheckPosition(new Unity.Mathematics.float2(-1,0), 0.1f, new Unity.Mathematics.float2(-0.3f,0));
CheckPosition(new Unity.Mathematics.float2(1,0), 1f, new Unity.Mathematics.float2(1,0));
CheckPosition(new Unity.Mathematics.float2(0,0), 1f, new Unity.Mathematics.float2(0,0));

var frameMethod = typeof(Sprint2.Presentation.Robots.RobotSpriteSystem).GetMethod("GetFrameIndex", methodFlags);
var clips = new Sprint2.Robots.RobotSpriteLayout
{
    MoveStart=1, MoveCount=16, BlinkStart=17, BlinkCount=12, ImpactStart=29, ImpactCount=21
};

void CheckFrame(Sprint2.Robots.RobotMotion motion, int expected)
{
    int frame = (int)frameMethod.Invoke(null, new object[] { motion, clips });
    if (frame != expected) throw new System.Exception("Animation regression: " + frame);
    animationCases++;
}

CheckFrame(new Sprint2.Robots.RobotMotion { ImpactElapsedTime=-1, AnimationElapsedTime=0 },17);
CheckFrame(new Sprint2.Robots.RobotMotion { ImpactElapsedTime=-1, AnimationElapsedTime=1 },0);
CheckFrame(new Sprint2.Robots.RobotMotion { ImpactElapsedTime=-1, AnimationElapsedTime=0, IsMoving=true },1);
CheckFrame(new Sprint2.Robots.RobotMotion { ImpactElapsedTime=-1, AnimationElapsedTime=1, IsMoving=true },9);
CheckFrame(new Sprint2.Robots.RobotMotion { ImpactElapsedTime=0, IsMoving=true },29);
CheckFrame(new Sprint2.Robots.RobotMotion { ImpactElapsedTime=0.69f },49);

return new { compilerCases, movementCases, animationCases, playing = UnityEditor.EditorApplication.isPlaying };
