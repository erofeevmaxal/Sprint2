namespace Sprint2.Programming
{
    public static class ProgramExamples
    {
        public const string PushEnemy = @"<xml>
  <block type=""unit_start"" x=""30"" y=""-30"" deletable=""false""><next>
    <block type=""unit_create""><field name=""NAME"">соседи</field><field name=""TYPE"">EntityList</field>
      <value name=""VALUE""><block type=""unit_nearby""><value name=""RADIUS""><block type=""unit_int""><field name=""VALUE"">1</field></block></value></block></value>
      <next><block type=""unit_foreach""><field name=""NAME"">entity</field>
        <value name=""LIST""><block type=""unit_get""><field name=""NAME"">соседи</field></block></value>
        <statement name=""BODY""><block type=""unit_if""><value name=""CONDITION""><block type=""unit_compare""><field name=""OP"">EQ</field>
          <value name=""A""><block type=""unit_entity_type""><value name=""ENTITY""><block type=""unit_get""><field name=""NAME"">entity</field></block></value></block></value>
          <value name=""B""><block type=""unit_relation""><field name=""VALUE"">1</field></block></value>
        </block></value><statement name=""BODY""><block type=""unit_turn_to""><value name=""POSITION""><block type=""unit_entity_position""><value name=""ENTITY""><block type=""unit_get""><field name=""NAME"">entity</field></block></value></block></value>
          <next><block type=""unit_forward"" /></next>
        </block></statement></block></statement>
      </block></next>
    </block>
  </next></block>
</xml>";
    }
}
