using Sprint2.Equipment;
using UnityEngine;

namespace Sprint2.Presentation.Robots
{
    public sealed class RobotEquipmentView : MonoBehaviour
    {
        public SpriteRenderer Module;
        public Sprite Builder;
        public Sprite Pusher;
        public Sprite Painter;
        public Sprite Dash;

        private ModuleKind displayed;

        public void Show(ModuleKind kind, Vector2 velocity = default)
        {
            if (displayed != kind)
            {
                displayed = kind;
                Module.sprite = kind switch
                {
                    ModuleKind.Builder => Builder,
                    ModuleKind.Pusher => Pusher,
                    ModuleKind.Painter => Painter,
                    ModuleKind.Dash => Dash,
                    _ => null
                };
                Module.enabled = Module.sprite != null;
            }

            if (kind == ModuleKind.None) return;
            float heading = velocity.sqrMagnitude > 0.01f
                ? Mathf.Atan2(velocity.y, velocity.x) * Mathf.Rad2Deg
                : transform.eulerAngles.z - 90;
            float artHeading = kind == ModuleKind.Pusher || kind == ModuleKind.Dash ? 0 : 90;
            Module.transform.rotation = Quaternion.Euler(0, 0, heading - artHeading);
        }
    }
}
