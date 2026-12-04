namespace FindLines
{
    class Argument
    {
        internal string Name;
        internal List<string> Subargs = [];

        public Argument(string name)
        {
            this.Name = name;
        }
    }
}
