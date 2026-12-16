using System;
using System.Collections.Generic;
using System.Text;

namespace FindLines
{
    public class Line (string text, int lineNumber, bool enabled)
    {
        public string Text = text;
        public int LineNumber = lineNumber;
        public bool Enabled = enabled;
        public string NumberedText
        {
            get
            { return $"[{LineNumber}] {Text}"; }
        }
    }
}
