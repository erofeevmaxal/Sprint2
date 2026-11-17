namespace Sprint2.Programming
{
    public static partial class ProgramExamples
    {
        public const string PaintFigureBlocks = @"<xml>
  <block type=""unit_state"" id=""figure-17"" x=""30"" y=""-30"">
    <field name=""NAME"">Подготовка</field>
    <field name=""INITIAL"">TRUE</field>
    <field name=""DEFAULT"">FALSE</field>
    <next>
      <block type=""unit_navigate_to_object"" id=""figure-2"">
        <value name=""ENTITY"">
          <block type=""unit_nearest_connected_point"" id=""figure-1"" />
        </value>
        <next>
          <block type=""unit_take_paint"" id=""figure-4"">
            <mutation inputs=""AMOUNT"" />
            <value name=""AMOUNT"">
              <block type=""unit_int"" id=""figure-3"">
                <field name=""VALUE"">20</field>
              </block>
            </value>
            <next>
              <block type=""unit_create"" id=""figure-10"">
                <field name=""NAME"">фигура</field>
                <value name=""VALUE"">
                  <block type=""unit_nearest_matching"" id=""figure-9"">
                    <value name=""PREDICATE"">
                      <block type=""unit_compare"" id=""figure-8"">
                        <field name=""OP"">EQ</field>
                        <value name=""A"">
                          <block type=""unit_entity_type"" id=""figure-6"">
                            <value name=""ENTITY"">
                              <block type=""unit_candidate"" id=""figure-5"" />
                            </value>
                          </block>
                        </value>
                        <value name=""B"">
                          <block type=""unit_kind_value"" id=""figure-7"">
                            <field name=""KIND"">Wall</field>
                          </block>
                        </value>
                      </block>
                    </value>
                  </block>
                </value>
                <next>
                  <block type=""unit_navigate_to_object"" id=""figure-13"">
                    <mutation inputs=""DISTANCE"" />
                    <value name=""ENTITY"">
                      <block type=""unit_get"" id=""figure-11"">
                        <field name=""NAME"">фигура</field>
                      </block>
                    </value>
                    <value name=""DISTANCE"">
                      <block type=""unit_int"" id=""figure-12"">
                        <field name=""VALUE"">3</field>
                      </block>
                    </value>
                    <next>
                      <block type=""unit_start_shooting"" id=""figure-15"">
                        <mutation inputs=""TARGET"" />
                        <value name=""TARGET"">
                          <block type=""unit_get"" id=""figure-14"">
                            <field name=""NAME"">фигура</field>
                          </block>
                        </value>
                        <next>
                          <block type=""unit_change_state"" id=""figure-16"">
                            <field name=""STATE"">Покраска</field>
                          </block>
                        </next>
                      </block>
                    </next>
                  </block>
                </next>
              </block>
            </next>
          </block>
        </next>
      </block>
    </next>
  </block>
  <block type=""unit_state"" id=""figure-26"" x=""30"" y=""-650"">
    <field name=""NAME"">Покраска</field>
    <field name=""INITIAL"">FALSE</field>
    <field name=""DEFAULT"">FALSE</field>
    <next>
      <block type=""unit_wait"" id=""figure-23"">
        <mutation inputs=""PREDICATE"" />
        <value name=""PREDICATE"">
          <block type=""unit_compare"" id=""figure-22"">
            <field name=""OP"">EQ</field>
            <value name=""A"">
              <block type=""unit_entity_team"" id=""figure-19"">
                <value name=""ENTITY"">
                  <block type=""unit_get"" id=""figure-18"">
                    <field name=""NAME"">фигура</field>
                  </block>
                </value>
              </block>
            </value>
            <value name=""B"">
              <block type=""unit_entity_team"" id=""figure-21"">
                <value name=""ENTITY"">
                  <block type=""unit_self"" id=""figure-20"" />
                </value>
              </block>
            </value>
          </block>
        </value>
        <next>
          <block type=""unit_stop_shooting"" id=""figure-24"">
            <next>
              <block type=""unit_change_state"" id=""figure-25"">
                <field name=""STATE"">Готово</field>
              </block>
            </next>
          </block>
        </next>
        <field name=""MODE"">CONDITION</field>
      </block>
    </next>
  </block>
  <block type=""unit_state"" id=""figure-28"" x=""30"" y=""-950"">
    <field name=""NAME"">Готово</field>
    <field name=""INITIAL"">FALSE</field>
    <field name=""DEFAULT"">TRUE</field>
    <next>
      <block type=""unit_wait"" id=""figure-27"">
        <field name=""MODE"">TIME</field>
        <value name=""SECONDS_VALUE"">
          <block type=""unit_int"" id=""figure-27-seconds"">
            <field name=""VALUE"">1</field>
          </block>
        </value>
      </block>
    </next>
  </block>
</xml>";
    }
}
