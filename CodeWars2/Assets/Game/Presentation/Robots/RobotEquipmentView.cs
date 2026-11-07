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

        public void Show(ModuleKind kind)
        {
            if (displayed == kind) return;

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

            if (!Module.enabled) return;
            float localAngle = kind is ModuleKind.Pusher or ModuleKind.Dash ? -90f : 180f;
            Module.transform.localRotation = Quaternion.Euler(0, 0, localAngle);
        }
    }
}
