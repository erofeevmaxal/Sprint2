using System.Xml;
using UBlockly;

namespace Sprint2.Programming
{
    [MutatorClass(MutatorId = "program_turn")]
    public sealed class ProgramTurnMutator : Mutator
    {
        private string relativeAngle = "90";
        private string direction = "90";

        public override bool NeedEditor => false;

        protected override void OnAttached()
        {
            mBlock.GetField("MODE").AddObserver(new MemorySafeMutatorObserver(this));
            MutateInternal();
        }

        protected override void MutateInternal()
        {
            bool absolute = mBlock.GetFieldValue("MODE") == "ABSOLUTE";
            var previous = mBlock.GetInput("ANGLE_ROW");
            if (previous != null)
            {
                var previousField = mBlock.GetField("DEGREES");
                if (absolute == (previousField is FieldAngle)) return;
                if (absolute) relativeAngle = previousField.GetValue();
                else direction = previousField.GetValue();
                mBlock.RemoveInput(previous);
            }

            var input = new Input(Define.EConnection.DummyInput, "ANGLE_ROW");
            Field field = absolute ? new FieldAngle("DEGREES") : new FieldNumber("DEGREES");
            input.AppendField(field);
            mBlock.AppendInput(input);
            field.SetValue(absolute ? direction : relativeAngle);
        }

        public override XmlElement ToXml()
        {
            string mode = mBlock.GetFieldValue("MODE");
            var xml = XmlUtil.CreateDom("mutation");
            xml.SetAttribute("mode", mode);
            xml.SetAttribute("other", mode == "ABSOLUTE" ? relativeAngle : direction);
            return xml;
        }

        public override void FromXml(XmlElement xml)
        {
            bool absolute = xml.GetAttribute("mode") == "ABSOLUTE";
            mBlock.SetFieldValue("MODE", absolute ? "ABSOLUTE" : "RELATIVE");
            if (!xml.HasAttribute("other")) return;

            if (absolute) relativeAngle = xml.GetAttribute("other");
            else direction = xml.GetAttribute("other");
        }
    }
}
