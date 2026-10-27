#if !ODIN_INSPECTOR
using System;
using UnityEngine;

namespace Sirenix.OdinInspector
{
    [AttributeUsage(AttributeTargets.All, AllowMultiple = true, Inherited = true)]
    public class LabelTextAttribute : Attribute
    {
        public LabelTextAttribute(string text)
        {
        }
    }

    [AttributeUsage(AttributeTargets.All, AllowMultiple = true, Inherited = true)]
    public class ReadOnlyAttribute : PropertyAttribute
    {
    }

    [AttributeUsage(AttributeTargets.All, AllowMultiple = true, Inherited = true)]
    public class OnValueChangedAttribute : Attribute
    {
        public OnValueChangedAttribute(string methodName)
        {
        }
    }

    [AttributeUsage(AttributeTargets.All, AllowMultiple = true, Inherited = true)]
    public class TableListAttribute : Attribute
    {
    }

    [AttributeUsage(AttributeTargets.All, AllowMultiple = true, Inherited = true)]
    public class ValueDropdownAttribute : Attribute
    {
        public ValueDropdownAttribute(string methodName)
        {
        }
    }

    [AttributeUsage(AttributeTargets.All, AllowMultiple = true, Inherited = true)]
    public class PropertySpaceAttribute : Attribute
    {
        public PropertySpaceAttribute(float spaceBefore = 0f, float spaceAfter = 0f)
        {
        }

        public PropertySpaceAttribute(float spaceBefore)
        {
        }
    }

    [AttributeUsage(AttributeTargets.All, AllowMultiple = true, Inherited = true)]
    public class InlineButtonAttribute : Attribute
    {
        public InlineButtonAttribute(string action, string label)
        {
        }
    }

    [AttributeUsage(AttributeTargets.All, AllowMultiple = true, Inherited = true)]
    public class VerticalGroupAttribute : PropertyAttribute
    {
        public VerticalGroupAttribute(string groupName)
        {
        }

        public float PaddingTop;
    }

    [AttributeUsage(AttributeTargets.All, AllowMultiple = true, Inherited = true)]
    public class HorizontalGroupAttribute : PropertyAttribute
    {
        public HorizontalGroupAttribute(string groupName)
        {
        }

        public float width;

        public float marginLeft;

        public float PaddingTop;
    }

    [AttributeUsage(AttributeTargets.All, AllowMultiple = true, Inherited = true)]
    public class ShowIfAttribute : Attribute
    {
        public ShowIfAttribute(string condition)
        {
        }
    }

    [AttributeUsage(AttributeTargets.All, AllowMultiple = true, Inherited = true)]
    public class HideLabelAttribute : Attribute
    {
    }

    [AttributeUsage(AttributeTargets.All, AllowMultiple = true, Inherited = true)]
    public class LabelWidthAttribute : Attribute
    {
        public LabelWidthAttribute(float width)
        {
        }
    }

    [AttributeUsage(AttributeTargets.All, AllowMultiple = true, Inherited = true)]
    public class EnumToggleButtonsAttribute : Attribute
    {
    }

    public enum ButtonSizes
    {
        Small,
        Medium,
        Large,
    }

    [AttributeUsage(AttributeTargets.All, AllowMultiple = true, Inherited = true)]
    public class ButtonAttribute : Attribute
    {
        public ButtonAttribute()
        {
        }

        public ButtonAttribute(ButtonSizes size)
        {
        }
    }

    [AttributeUsage(AttributeTargets.All, AllowMultiple = true, Inherited = true)]
    public class GUIColorAttribute : Attribute
    {
        public GUIColorAttribute(float r, float g, float b)
        {
        }

        public GUIColorAttribute(float r, float g, float b, float a)
        {
        }
    }
}
#endif
