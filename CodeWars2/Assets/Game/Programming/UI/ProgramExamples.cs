namespace Sprint2.Programming
{
    public static partial class ProgramExamples
    {
        public const string BasicBlocks = @"<xml>
  <block type=""unit_state"" id=""state-start"" x=""30"" y=""-30"">
    <field name=""NAME"">Начало</field>
    <field name=""INITIAL"">TRUE</field>
    <field name=""DEFAULT"">FALSE</field>
    <next>
      <block type=""unit_navigate_to_object"" id=""start-move"">
        <next>
          <block type=""unit_change_state"" id=""start-transition"">
            <field name=""STATE"">Патруль</field>
          </block>
        </next>
        <value name=""ENTITY"">
          <block type=""unit_request_point"" id=""start-move-point"" />
        </value>
      </block>
    </next>
  </block>
  <block type=""unit_state"" id=""state-patrol"" x=""30"" y=""-250"">
    <field name=""NAME"">Патруль</field>
    <field name=""INITIAL"">FALSE</field>
    <field name=""DEFAULT"">TRUE</field>
    <next>
      <block type=""unit_repeat"" id=""patrol-repeat"">
        <field name=""COUNT"">4</field>
        <statement name=""BODY"">
          <block type=""unit_navigate_to_object"" id=""patrol-move"">
            <next>
              <block type=""unit_if"" id=""patrol-if"">
                <value name=""CONDITION"">
                  <block type=""unit_bool"" id=""patrol-condition"">
                    <field name=""VALUE"">TRUE</field>
                  </block>
                </value>
                <statement name=""BODY"">
                  <block type=""unit_turn"" id=""patrol-right"">
                    <field name=""DEGREES"">90</field>
                  </block>
                </statement>
                <statement name=""ELSE"">
                  <block type=""unit_turn"" id=""patrol-left"">
                    <field name=""DEGREES"">-90</field>
                  </block>
                </statement>
              </block>
            </next>
            <value name=""ENTITY"">
              <block type=""unit_request_point"" id=""patrol-move-point"" />
            </value>
          </block>
        </statement>
      </block>
    </next>
  </block>
</xml>";
    }
}
