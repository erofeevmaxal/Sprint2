using Sprint2.Programming.Model;
using Sprint2.Programming.Model.Expressions;
using Unity.Mathematics;

namespace Sprint2.Match
{
    internal static class RedBotProgram
    {
        internal static string Create(float2 waypoint, float2 target) => $@"
<xml>
  <block type='unit_state' id='advance'>
    <field name='NAME'>Advance</field>
    <field name='INITIAL'>TRUE</field>
    <field name='DEFAULT'>FALSE</field>
    <next>
      <block type='unit_navigate_to_object' id='move'>
        <value name='ENTITY'>{Point("waypoint", waypoint)}</value>
      </block>
    </next>
  </block>
  <block type='unit_state' id='attack'>
    <field name='NAME'>Attack</field>
    <field name='INITIAL'>FALSE</field>
    <field name='DEFAULT'>TRUE</field>
    <next>
      <block type='unit_turn_to' id='aim'>
        <value name='POSITION'>{Point("target", target)}</value>
        <next><block type='unit_shoot' id='shoot'/></next>
      </block>
    </next>
  </block>
</xml>";

        private static string Point(string id, float2 position)
        {
            var reference = new MapReference(MapReferenceKind.Point, minimum: new PositionValue(position.x, position.y));
            return $"<block type='{MapReference.PointBlock}' id='{id}'><field name='POINT'>{reference.Encode()}</field></block>";
        }
    }
}
