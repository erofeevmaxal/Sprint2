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
    public class FieldNumberDialog : FieldDialog
    {
        [SerializeField] private InputField m_Input;

        protected override void OnInit()
        {
            m_Input.contentType = ((FieldNumber)mField).IntOnly
                ? InputField.ContentType.IntegerNumber : InputField.ContentType.DecimalNumber;
            m_Input.text = mField.GetValue();
            AddCloseEvent(() => mField.SetValue(mField.CallValidator(m_Input.text)));
            m_Input.onEndEdit.AddListener(_ => Close(!m_Input.wasCanceled));
            m_Input.ActivateInputField();
        }
    }
}
