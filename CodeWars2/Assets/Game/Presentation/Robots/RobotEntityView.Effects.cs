using Sprint2.Affiliation;
using Sprint2.Robots.Shooting;
using Sprint2.WorldObjects.Combat;
using UnityEngine;

namespace Sprint2.Presentation.Robots
{
    public sealed partial class RobotEntityView
    {
        public MeshRenderer Effects;

        private MaterialPropertyBlock effectProperties;
        private static readonly int Shield = Shader.PropertyToID("_Shield");
        private static readonly int Heal = Shader.PropertyToID("_Heal");
        private static readonly int Stun = Shader.PropertyToID("_Stun");
        private static readonly int Tint = Shader.PropertyToID("_Tint");

        private void UpdateEffects(in RobotAttack attack, in CombatHealth health, AffiliationColor team, float diameter)
        {
            if (Effects == null) return;
            double now = Composition.RobotSimulationGroup.Now(world);
            float shield = attack.ShieldUntil > now ? attack.ShieldRadius : 0;
            float heal = Mathf.Clamp01(1 - (float)(now - health.HealedAt) / 0.82f);
            float stun = Mathf.Clamp01((float)(attack.StunnedUntil - now) * 6);
            Effects.enabled = shield + heal + stun > 0;
            if (!Effects.enabled) return;

            float radius = Mathf.Max(diameter * 0.96f, shield * 1.08f);
            float size = radius * 2 / transform.lossyScale.x;
            Effects.transform.localScale = new Vector3(size, size, 1);
            Effects.transform.rotation = Quaternion.identity;
            effectProperties ??= new MaterialPropertyBlock();
            effectProperties.SetColor(Tint, team == AffiliationColor.Blue ?
                new Color(0.14f, 0.7f, 1) : new Color(1, 0.23f, 0.29f));
            effectProperties.SetFloat(Shield, shield / radius);
            effectProperties.SetFloat(Heal, heal);
            effectProperties.SetFloat(Stun, stun);
            Effects.SetPropertyBlock(effectProperties);
        }
    }
}
