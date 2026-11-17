/****************************************************************************

Copyright 2016 sophieml1989@gmail.com

Licensed under the Apache License, Version 2.0 (the "License");
you may not use this file except in compliance with the License.
You may obtain a copy of the License at

    http://www.apache.org/licenses/LICENSE-2.0

Unless required by applicable law or agreed to in writing, software
distributed under the License is distributed on an "AS IS" BASIS,
WITHOUT WARRANTIES OR CONDITIONS OF ANY KIND, either express or implied.
See the License for the specific language governing permissions and
limitations under the License.

****************************************************************************/


using System.Text;
using UnityEngine;
using UnityEngine.UI;

namespace UBlockly.UGUI
{
    public class FieldLabelView : FieldView
    {
        [SerializeField] protected Text m_TextUI;
        private int originalFontSize;

        protected override void SetComponents()
        {
            if (m_TextUI == null)
                m_TextUI = GetComponentInChildren<Text>();
            if (originalFontSize == 0) originalFontSize = m_TextUI.fontSize;
        }

        protected override void OnBindModel()
        {
            m_TextUI.text = mField.GetValue();
        }

        protected override void OnUnBindModel()
        {
        }

        protected override void RegisterTouchEvent()
        {
            // no touch event on labels
        }

        protected override void OnValueChanged(string newValue)
        {
            if (!string.Equals(m_TextUI.text, newValue))
                m_TextUI.text = newValue;
            UpdateLayout(XY);
        }

        protected override Vector2 CalculateSize()
        {
            var settings = BlockViewSettings.Get();
            string text = (mField != null ? mField.GetValue() : m_TextUI.text) ?? "";
            string[] words = text.Split((char[])null, System.StringSplitOptions.RemoveEmptyEntries);
            float available = settings.LabelWrapWidth - 6;
            m_TextUI.resizeTextForBestFit = false;
            m_TextUI.horizontalOverflow = HorizontalWrapMode.Overflow;
            m_TextUI.verticalOverflow = VerticalWrapMode.Overflow;
            m_TextUI.fontSize = originalFontSize;
            while (m_TextUI.fontSize > 1 && LongestWordWidth(words) > available)
                m_TextUI.fontSize--;

            var wrapped = new StringBuilder();
            string line = "";
            float width = 0;
            foreach (string word in words)
            {
                string next = line.Length == 0 ? word : line + " " + word;
                if (line.Length > 0 && TextWidth(next) > available)
                {
                    wrapped.Append(line).Append('\n');
                    width = Mathf.Max(width, TextWidth(line));
                    line = word;
                }
                else line = next;
            }
            wrapped.Append(line);
            width = Mathf.Ceil(Mathf.Max(width, TextWidth(line))) + 6;
            m_TextUI.text = wrapped.ToString();

            var rect = m_TextUI.rectTransform;
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = new Vector2(2, 0);
            rect.offsetMax = new Vector2(-2, 0);
            var generation = m_TextUI.GetGenerationSettings(Vector2.zero);
            float height = m_TextUI.cachedTextGeneratorForLayout.GetPreferredHeight(m_TextUI.text, generation) / m_TextUI.pixelsPerUnit;
            return new Vector2(width, Mathf.Max(settings.ContentHeight, Mathf.Ceil(height) + 12));
        }

        private float LongestWordWidth(string[] words)
        {
            float width = 0;
            foreach (string word in words) width = Mathf.Max(width, TextWidth(word));
            return width;
        }

        private float TextWidth(string text)
        {
            var generation = m_TextUI.GetGenerationSettings(Vector2.zero);
            return m_TextUI.cachedTextGeneratorForLayout.GetPreferredWidth(text, generation) / m_TextUI.pixelsPerUnit;
        }
    }
}
