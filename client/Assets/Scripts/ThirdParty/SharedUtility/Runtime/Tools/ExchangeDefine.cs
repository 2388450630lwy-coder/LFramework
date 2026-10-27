using System;
using System.Text;
using System.IO;
using System.Net;
using UnityEngine;
using UnityEngine.Networking;

namespace SharedUtility
{
    public class ExchangeDefine
    {
        public class CSFuncResult
        {
            public bool IsOK = true;
            public string ErrStr;
            public string RetStr;
        
            public void SetError(string err)
            {
                IsOK = false;
                ErrStr = err;
            }
        
            public void SetError(Exception e, string extra="")
            {
                string msg;
                if (extra.Length > 0)
                {
                    msg = string.Format("{0} {1}", CommonUtility.GetExceptionDesc(e), extra);
                }
                else
                {
                    msg = CommonUtility.GetExceptionDesc(e);
                }
                SetError(msg);
            }
        }
        
        public class StringPair
        {
            public string firstStr;
            public string secondStr;
            public string thirdStr;

            public StringPair()
            {
                
            }
            public StringPair(StringPair rhs)
            {
                firstStr = rhs.firstStr;
                secondStr = rhs.secondStr;
                thirdStr = rhs.thirdStr;
            }

            public StringPair(string s1, string s2)
            {
                firstStr = s1;
                secondStr = s2;
            }
            
            public StringPair(string s1, string s2, string s3)
            {
                firstStr = s1;
                secondStr = s2;
                thirdStr = s3;
            }
        }
        
        public class FileTransform
        {
            public FileTransform(string downPath, string copyPath, int blockCount, int downCount, bool finished, bool isZip, string md5, int size, string relativePath)
            {
                this.downPath = downPath;
                this.copyPath = copyPath;
                this.blockCount = blockCount;
                this.downCount = downCount;
                this.finished = finished;
                this.isZip = isZip;
                this.size = size;
                this.md5 = md5;
                this.relativePath = relativePath;
                this.moving = false;
            }
            
            public string downPath;
            public string copyPath;
            public string relativePath;
            public int blockCount;
            public int size;
            public int downCount;
            public bool finished;
            public bool moving;
            public bool isZip;
            public string md5;
        }
    }
}
