using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;


namespace UIComponentsShaderController
{
    [DisallowMultipleComponent]
    public class ShaderController : MonoBehaviour
    {
        private Graphic graphic;
        private Material instanceMat;

        private void Awake()
        {
            OnInit();
        }


        private void Start()
        {
            OnInit();
        }


        private void OnInit()
        {
            graphic = gameObject.GetComponent<Graphic>();
            if(instanceMat == null && graphic != null && graphic.material != null)
            {
                instanceMat = Material.Instantiate<Material>(graphic.material);
                graphic.material = instanceMat;
            }
        }


        private void Update()
        {
            if (instanceMat == null)
                return;

            OnUpdateShader(instanceMat);

        }



        protected virtual void OnUpdateShader(Material instanceMat)
        {
         
        }


        private void Reset()
        {
#if UNITY_EDITOR
            graphic = gameObject.GetComponent<Graphic>();
            if (graphic == null || graphic.material == null)
            {
                Debug.LogError("当前脚本只能挂载到有自定义材质的UI对象上");
                Object.DestroyImmediate(this);
            }
#endif
        }
    }

}
