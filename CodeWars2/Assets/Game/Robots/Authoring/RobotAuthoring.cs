using UnityEngine;

namespace Sprint2.Robots
{
    public sealed class RobotAuthoring : MonoBehaviour
    {
        public int ProgramSlot;

        public float Speed = 3;
        public float Radius = 0.55f;

        public Sprite Idle;
        public Sprite[] Move;
        public Sprite[] Blink;
        public Sprite[] Impact;
        public Sprite[] Push;
    }
}
