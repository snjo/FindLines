namespace FindLines
{
    public class MatchSegment(string text, int start, int length, bool isMatch)
    {
        public string Text = text;
        public int Start = start;
        public int Length = length;
        public bool IsMatch = isMatch;
        public int lineNumber;
    }
}
