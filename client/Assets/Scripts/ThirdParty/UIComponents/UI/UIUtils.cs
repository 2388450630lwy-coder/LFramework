using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace UIComponents
{
    public class UIUtils
    {
        public static string TextInitStr4 = new string(' ', 4);
        public static string TextInitStr8 = new string(' ', 8);
        public static string TextInitStr16 = new string(' ', 16);
        public static string TextInitStr32 = new string(' ', 32);
        public static string TextInitStr64 = new string(' ', 64);
        public static string TextInitStr128 = new string(' ', 128);
        public static string TextInitStr256 = new string(' ', 256);
        public static string TextInitStr512 = new string(' ', 512);

        public static string GetInitString(int length)
        {
            if (length < 5)
            {
                return TextInitStr4;
            }
            else if (length < 9)
            {
                return TextInitStr8;
            }
            else if (length < 17)
            {
                return TextInitStr16;
            }
            else if (length < 33)
            {
                return TextInitStr32;
            }
            else if (length < 65)
            {
                return TextInitStr64;
            }
            else if (length < 129)
            {
                return TextInitStr128;
            }
            else if (length < 257)
            {
                return TextInitStr256;
            }
            else
            {
                return TextInitStr512;
            }
        }
    }

}
