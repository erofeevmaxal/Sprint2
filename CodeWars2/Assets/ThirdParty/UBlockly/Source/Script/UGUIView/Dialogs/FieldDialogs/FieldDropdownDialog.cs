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

using UnityEngine;
using UnityEngine.UI;

namespace UBlockly.UGUI
{
    public class FieldDropdownDialog : FieldDialog
    {
        [SerializeField] private GameObject m_ItemPrefab;
        [SerializeField] private RectTransform m_Panel;

        protected override void OnInit()
        {
            var field = (FieldDropdown)mField;
            var options = field.GetOptions();
            m_Panel.sizeDelta = new Vector2(280, Mathf.Clamp(options.Length * 38 + 16, 54, 320));
            for (int i = 0; i < options.Length; i++)
            {
                int index = i;
                var item = Instantiate(m_ItemPrefab, m_ItemPrefab.transform.parent, false);
                item.SetActive(true);
                item.GetComponentInChildren<Text>().text = options[i].Text;
                item.GetComponent<Button>().onClick.AddListener(() =>
                {
                    field.OnItemSelected(index);
                    Close();
                });
            }
        }
    }
}
