namespace Sprint2.Programming
{
    public static class ProgramExamples
    {
        public const string BasicBlocks = @"<xml>
  <block type=""unit_start"" x=""30"" y=""-30"" deletable=""false""><next>
    <block type=""unit_repeat""><field name=""COUNT"">3</field>
      <statement name=""BODY""><block type=""unit_wait"" /></statement>
    </block>
  </next></block>
</xml>";
    }
}
