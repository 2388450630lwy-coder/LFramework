using System.Collections;

using System.Collections.Generic;

using TMPro.EditorUtilities;

using UnityEditor;

using UnityEngine;



namespace UIComponents.Editor

{

    [CustomEditor(typeof(UITmpInputField))]

    public class UITmpInputEditor : TMP_InputFieldEditor

    {

        protected override void OnEnable()

        {

            base.OnEnable();

        }



        public override void OnInspectorGUI()

        {

            base.OnInspectorGUI();

        }

    }

}