using System.Collections.Generic;
using System.Xml;
using UBlockly;

namespace Sprint2.Programming
{
    [MutatorClass(MutatorId = "program_repeat")]
    public sealed class ProgramRepeatMutator : Mutator
    {
        private MemorySafeMutatorObserver observer;
        private string count = "4";

        public override bool NeedEditor => false;

        protected override void OnAttached()
        {
            observer = new MemorySafeMutatorObserver(this);
            mBlock.GetField("MODE").AddObserver(observer);
        }

        protected override void MutateInternal()
        {
            bool condition = mBlock.GetFieldValue("MODE") == "CONDITION";
            var previous = mBlock.GetInput(condition ? "COUNT_ROW" : "CONDITION");
            if (previous != null)
            {
                if (condition) count = mBlock.GetFieldValue("COUNT");
                mBlock.RemoveInput(previous);
            }

            string name = condition ? "CONDITION" : "COUNT_ROW";
            if (mBlock.GetInput(name) != null) return;

            var input = condition
                ? InputFactory.Create(Define.EConnection.InputValue, name, Define.EAlign.Left, new List<string> { "Bool" })
                : new Input(Define.EConnection.DummyInput, name);
            if (condition) input.AppendField(new FieldLabel(null, "условие"));
            else
            {
                input.AppendField(new FieldNumber("COUNT", count, "1", "64", true));
                input.AppendField(new FieldLabel(null, "раз"));
            }

            mBlock.AppendInput(input, mBlock.InputList.IndexOf(mBlock.GetInput("BODY")));
        }

        public override XmlElement ToXml()
        {
            var xml = XmlUtil.CreateDom("mutation");
            xml.SetAttribute("mode", mBlock.GetFieldValue("MODE"));
            xml.SetAttribute("count", mBlock.GetField("COUNT") == null ? count : mBlock.GetFieldValue("COUNT"));
            return xml;
        }

        public override void FromXml(XmlElement xml)
        {
            if (xml.HasAttribute("count")) count = xml.GetAttribute("count");
            if (mBlock.GetField("COUNT") != null) mBlock.SetFieldValue("COUNT", count);
            mBlock.SetFieldValue("MODE", xml.GetAttribute("mode") == "CONDITION" ? "CONDITION" : "COUNT");
            MutateInternal();
        }
    }
}
