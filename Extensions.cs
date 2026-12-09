using System;
using System.Collections.Generic;
using System.Text;

namespace FindLines
{
    public static class Extensions
    {
        public static IEnumerable<int> AllIndexesOf(this string str, string searchstring, StringComparison stringComparison)
        {
            int minIndex = str.IndexOf(searchstring, stringComparison);
            while (minIndex != -1)
            {
                yield return minIndex;
                minIndex = str.IndexOf(searchstring, minIndex + searchstring.Length, stringComparison);
            }
        }
    }
}
