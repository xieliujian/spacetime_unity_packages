using System;
using System.Collections;
using System.Collections.Generic;
using System.Text;
using UnityEngine;
using UnityEngine.UI;

#region LR Modified

namespace TMPro
{
    public static class TMP_RichTextHelper
    {

        public static int GetAnimeImageName(string inputStr,out string startName,out string endName) 
        {
            string baseString = "anim=\"";
            int indexStart = inputStr.IndexOf(baseString) + baseString.Length;
            int indexEnd = inputStr.IndexOf("\"", indexStart);

            if (indexStart < 0 || indexEnd < 0)
            {
                startName = string.Empty;
                endName = string.Empty;
                return 0;
            }

            string nameList = inputStr.Substring(indexStart, indexEnd - indexStart);

            string[] strList = nameList.Split(',');

            if (strList == null || strList.Length < 3)
            {
                startName = string.Empty;
                endName = string.Empty;

                return 0;
            }

            startName = strList[0];
            endName = strList[1];

            int rare = 5;

            try
            {
                rare = int.Parse(strList[2]);
            }
            catch
            {
                
            }

            return rare;
        }
    }
}
#endregion