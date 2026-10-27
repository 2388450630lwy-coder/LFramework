using System.Collections;

using System.Collections.Generic;

using UnityEditor;

using UnityEngine;

using UnityEditor.UI;



namespace UIComponents.Editor

{

    [CustomEditor(typeof(UISlider))]

    public class UISliderEditor : SliderEditor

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