using System.Collections;

using System.Collections.Generic;

using UnityEditor;

using UnityEngine;

using UnityEditor.UI;



namespace UIComponents.Editor

{

    [CustomEditor(typeof(UIToggle))]

    public class UIToggleEditor : ToggleEditor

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