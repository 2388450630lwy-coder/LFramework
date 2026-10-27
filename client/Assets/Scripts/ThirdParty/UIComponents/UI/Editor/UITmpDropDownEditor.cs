using System.Collections;

using System.Collections.Generic;

using UnityEditor;

using UnityEngine;

using TMPro.EditorUtilities;



namespace UIComponents.Editor

{

    [CustomEditor(typeof(UITmpDropDown))]

    public class UITmpDropDownEditor : DropdownEditor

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