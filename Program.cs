using FindLines;
using System.IO.IsolatedStorage;
using System.Text;
using System.Text.RegularExpressions;

Encoding inEncoding = Encoding.UTF8;
Encoding outEncoding = Encoding.UTF8;

Write write = new Write();



// if launched from GUI/explorer, the cursor will be at 0,0, therefore the program should wait for a keypress before closing
// will also trigger if the user does "cls & findlines" from cmd, but that's unlikely
bool shouldPause = (System.Console.CursorTop == 0 && System.Console.CursorLeft == 0);
bool outputMatchedLines = true;
bool outputMatchedSegments = false;
bool outputAllLines = false;
string segmentOutputSeparator = ", ";
bool showLineNumbers = false;
List<Line> linesOut = [];
bool useRegEx = false;
string sourcefile = "";
bool promptForContains = false;
bool promptForNot = false;

RegexOptions regexOptions = RegexOptions.IgnoreCase;
StringComparison stringComparison = StringComparison.OrdinalIgnoreCase;
bool highlightMatches = false;

bool useNewLine = false;

int linesMatched = 0;
int linesNotMatched = 0;
int segmentsMatched = 0;
int segmentsNotMatched = 0;
List<MatchSegment> MatchedSegments = [];

#pragma warning disable CS0219 // Variable is assigned but its value is never used
ConsoleColor White = ConsoleColor.White;
ConsoleColor Black = ConsoleColor.Black;
ConsoleColor Gray = ConsoleColor.Gray;
ConsoleColor DarkGray = ConsoleColor.DarkGray;
ConsoleColor Red = ConsoleColor.Red;
ConsoleColor Yellow = ConsoleColor.Yellow;
ConsoleColor Cyan = ConsoleColor.Cyan;
ConsoleColor Green = ConsoleColor.Green;
ConsoleColor Magenta = ConsoleColor.Magenta;
ConsoleColor Blue = ConsoleColor.Blue;
#pragma warning restore CS0219 // Variable is assigned but its value is never used

void ShowHelpAndExit()
{
    ShowHelp();
    Console.WriteLine();
    if (shouldPause)
    {
        Console.WriteLine("Press any key to continue...");
        Console.ReadKey();
    }
    Environment.Exit(0);
}

if (args.Length < 1) // User started program with no aruments, show help
{
    ShowHelpAndExit();
}

if (args[0] == "/?" || args[0].StartsWith("/h")) // extra handling of arguments starting with /, arguments starting with - like -help are handled normally
{
    ShowHelpAndExit();
}

void ShowHelp()
{
    write.Line("Searches for text strings in a file, with regex support");
    write.Line();
    write.Line(["FINDLINES ", "-file ", "FILE ", "-contains ", "\"TEXT\" [\"TEXT\"] ", "(other arguments)"], [White, Cyan, Blue, Cyan, Blue, DarkGray]);
    write.Line(["FINDLINES ", "-file ", "FILE ", "-not ", "\"TEXT\" [\"TEXT\"] ", "(other arguments)"], [White, Cyan, Blue, Cyan, Blue, DarkGray]);
    write.Line(["FINDLINES ", "-file ", "FILE ", "-contains ", "\"TEXT\" ", "-not ", "\"TEXT\" ", "(other arguments)"], [White, Cyan, Blue, Cyan, Blue, Cyan, Blue, DarkGray]);
    write.Line(["FINDLINES ", "-file -contains ", "(other arguments)", " (Will prompt for -file and -contains)"], [White, Cyan, DarkGray, Gray]);
    write.Line(["FINDLINES ", "FILE \"TEXT\""], [White, Blue]);
    write.Line();
    write.Line( "ALIAS COMMAND VALUES         DESCRIPTION", DarkGray);
    write.Line(["-f   -file ", "FILEPATH          ", "The file to read from"], [Cyan, Blue, Gray]);
    write.Line(["-s   -save ", "FILEPATH          ", "Saves the selected lines to a file, using UTF-8"], [Cyan, Blue, Gray]);
    write.Line(["-r   -regex                  ", "Use regular expressions to parse -contains and -not"], [Cyan, Gray]);
    write.Line(["-e   -encoding ", "CODEPAGE      ", "Read source file using UTF8/Latin1/865..."], [Cyan, Blue, Gray]);
    write.Line(["-cs  -casesensitive          ", "Use strict case matching"], [Cyan, Gray]);
    write.Line(["-c   -contains ", "\"aaa\" +       ", "Select all lines matching at least one of the arguments"], [Cyan, Blue, Gray]);
    write.Line(["-m   -matchall               ", "Lines must match all of the arguments when using -contains"], [Cyan, Gray]);
    write.Line(["-n   -not ", "\"bbb\" +            ", "Shows all lines not matching any of the arguments"], [Cyan, Blue, Gray]);
    write.Line(["-nu  -numbers                ", "Show line numbers"], [Cyan, Gray]);
    write.Line(["-hl  -highlight              ", "Highlight matches in a line with ","yellow"], [Cyan, Gray, Yellow]);
    write.Line(["-nl  -newline                ", "Separates each line found for ease of reading"], [Cyan, Gray]);
    write.Line(["-sp  -split ", "; ", "[", "k", "]            ", "Splits each line by a string. Aliases: tab, space, quote, dash."], [Cyan, Blue, DarkGray, Blue, DarkGray, Gray]);
    write.Line("                              Option k to keep the string before the newline", Gray);
    write.Line(["-o   -output ", "[", "all", "] [", "lines", "] [", "segments", "] [", "\"separator\"", "]  "], [Cyan, DarkGray, Blue, DarkGray, Blue, DarkGray, Blue, DarkGray, Blue, DarkGray, Gray]);
    write.Line(["                             ", "'all'", " shows all lines, dims unmatched lines (these are not output to -save). "],[Gray, Cyan, Gray]);
    write.Line(["                             ", "'lines'", " is the default output, showing the full line that has matches"], [Gray, Cyan, Gray]);
    write.Line(["                             ", "'segment'", " extracts only matched text per line. ","Requires -regex"], [Gray, Cyan, Gray, Magenta]);
    write.Line(["                             ", "'separator'", " sets the string between matches. Separator aliases: tab, enter, quote"], [Gray, Cyan, Gray]);
    write.Line(["-pc  -promptcon              ", "Prompt for -contains values even if some values have been added"], [Cyan, Gray]);
    write.Line(["-pn  -promptnot              ", "Prompt for -not values even if some values have been added"], [Cyan, Gray]);
    write.Line(["-h   -help                   ", "This page"], [Cyan, Gray]);
    write.Line();
    write.Line(["Parameters marked with ", "+", " can take multiple strings"], [Gray, Cyan, Gray, Cyan]);
    write.Line("-contains and -not can be used in combination");
    write.Line("Some arguments will prompt for input if enabled, but missing a value. Use this if strings are hard 'escape' on the command line.");
}

// Build the arguments list

Dictionary<string, Argument> arguments = [];
Dictionary<string, string> aliases = [];
aliases.Add("-f", "-file");
aliases.Add("-fi", "-file");
aliases.Add("-s", "-save");
aliases.Add("-sa", "-save");
aliases.Add("-r", "-regex");
aliases.Add("-re", "-regex");
aliases.Add("-e", "-encoding");
aliases.Add("-en", "-encoding");
aliases.Add("-cs", "-casesensitive");
aliases.Add("-c", "-contains");
aliases.Add("-co", "-contains");
aliases.Add("-m", "-matchall");
aliases.Add("-ma", "-matchall");
aliases.Add("-n", "-not");
aliases.Add("-no", "-not");
aliases.Add("-nu", "-numbers");
aliases.Add("-hl", "-highlight");
aliases.Add("-nl", "-newline");
aliases.Add("-sp", "-split");
aliases.Add("-o", "-output");
aliases.Add("-ou", "-output");
aliases.Add("-pc", "-promptcon");
aliases.Add("-h", "-help");
aliases.Add("-he", "-help");
aliases.Add("-?", "-help");

bool foundArgumentErrors = false;
for (int i = 0; i < args.Length; i++)
{
    string arg = args[i].ToLower();
    bool matchesArgument = false;
    if (aliases.ContainsValue(arg) || aliases.ContainsKey(arg))    
    {
        matchesArgument = true;
    }
    
    if (matchesArgument == false && arg.StartsWith('-'))
    {
        //write.ErrorMessageAndExit($"Unknown command: {arg}");
        write.WarningMessage($"Unknown command: {arg}");
        foundArgumentErrors = true;
    }
}
if (foundArgumentErrors)
{
    write.WarningMessage("If using a string that starts with -, escape it with backslash: \"\\-...\"");
}

for (int i = 0; i < args.Length; i++)
{
    string arg = args[i].ToLower();
    if (arg.StartsWith("-"))
    {
        if (aliases.TryGetValue(arg, out string? value))
        {
            //Console.WriteLine($"Replace argument {arg} with {value}");
            arg = value;
        }
        
        Argument newArg = new(arg);
        if (arguments.ContainsKey(arg))
        {
            write.ErrorMessageAndExit($"You can't add the argument {arg} twice");
        }
        arguments.Add(arg, newArg);
        for (int a = i + 1; a <= i + 10; a++)
        {
            if (args.Length > a)
            {
                if (args[a].StartsWith("-") == false)  // \- is an escape character for - in case it's not an actual parameter, gets replaced
                {
                    if (args[a].StartsWith(@"\-"))
                    {
                        args[a] = args[a][1..];
                    }
                    newArg.Subargs.Add(args[a]);
                }
                else
                {
                    break;
                }
            }
        }
    }
}

//write.Line("---ARGUMENTS---");
//foreach (Argument arg in arguments.Values)
//{
//    write.Line($"Name: {arg.Name}");
//    foreach (string subarg in arg.Subargs)
//    {
//        write.Line($"   Subarg: {subarg}");
//    }
//}
//write.Line("---------------");

// Process arguments

if (arguments.ContainsKey("-help") || arguments.ContainsKey("-?"))
{
    ShowHelp();
    Environment.Exit(0);
}

if (arguments.ContainsKey("-regex"))
{
    useRegEx = true;
}

if (arguments.ContainsKey("-highlight"))
{
    highlightMatches = true;
}

if (arguments.ContainsKey("-promptcon"))
{
    promptForContains = true;
}

if (arguments.ContainsKey("-promptnot"))
{
    promptForNot = true;
}

if (arguments.ContainsKey("-newline")) // add lines for extra readability
{
    useNewLine = true;
}

if (arguments.ContainsKey("-casesensitive"))
{
    stringComparison = StringComparison.Ordinal;
    regexOptions = RegexOptions.None;
}

if (arguments.ContainsKey("-file") == false) // in case first argument is just the file name
{
    if (args[0].StartsWith("-") == false) // value is not an argument name, assume it's a file variable
    {
        Argument a = new Argument("-file");
        a.Subargs.Add(args[0]);
        arguments.Add("-file", a); // create the missing -file argument
    }
}


if (arguments.ContainsKey("-file"))
{
    Argument source = arguments["-file"];
    if (source.Subargs.Count == 0)
    {
        //write.ErrorMessageAndExit("Missing filename in -file argument, please specify an input file.");
        write.Line();
        write.Words("Enter source file path: ");
        string? fileinput = Console.ReadLine();
        if (fileinput != null && fileinput.Length > 0)
        {
            source.Subargs.Add(fileinput);
        }
        else
        {
            write.ErrorMessageAndExit("File name is blank, exiting");
        }
    }
    sourcefile = source.Subargs[0];
    if (File.Exists(sourcefile))
    {
        // proceed with the script
        //write.Line($"Found file {sourcefile}");
    }
    else
    {
        write.ErrorMessageAndExit($"Source file not found: {sourcefile}");
    }
}
else
{
    write.ErrorMessageAndExit("Missing -file argument, please specify an input file.");
}

bool ContainsMustMatchAll = false;
if (arguments.ContainsKey("-matchall"))
{
    ContainsMustMatchAll = true;
}

// encoding ----------------------------------------------------

if (arguments.ContainsKey("-encoding"))
{
    Argument arg = arguments["-encoding"];
    if (arg.Subargs.Count < 1)
    {
        write.Line();
        write.Line("Valid encodings: UFT8, Latin1, ASCII, Default or DOS codepage number like 865.", Cyan);
        write.Words("Enter encoding name or codepage number: ");
        string? subarg = Console.ReadLine();

        if (subarg != null && subarg.Length > 0)
        {
            arg.Subargs.Add(subarg);
        }
        else
        {
            arg.Subargs.Add("utf8");
            write.WarningMessage("Defaulting to encoding UTF-8");
        }
    }
    inEncoding = GetEncoding(arg.Subargs[0]);
}


// load file -----------------------------------------------------
string[] linesArray = [];
try
{
    linesArray = File.ReadAllLines(sourcefile, inEncoding);
}
catch (Exception ex)
{
    write.ErrorMessageAndExit($"Error loading source file {sourcefile}\r\n{ex.Message}");
}

if (linesArray.Length < 1)
{
    write.ErrorMessageAndExit("No lines in source file, exiting");
}

for (int lineNumber = 0; lineNumber < linesArray.Length; lineNumber++)
{
    linesOut.Add(new Line(linesArray[lineNumber], lineNumber+1, true));
}


if (arguments.ContainsKey("-numbers"))
{
    showLineNumbers = true;
    string newlineOption = "";
    if (arguments.ContainsKey("-split") || useNewLine)
    {
        newlineOption = Environment.NewLine; // extra readability, add break after [nnn]. Since we're already adding newlines due to split or -newline
    }
}

// in case first argument is just the file name and the second is the string to match. This will only work with a single subargument for -contains
if (arguments.ContainsKey("-contains") == false && arguments.ContainsKey("-not") == false)
{
    if (args.Length <= 1)
    {
        Argument a = new Argument("-contains");
        a.Subargs.Add("");
        arguments.Add("-contains", a);
    }
    else if (args[1].StartsWith("-") == false) // will not happen if the second argument is -not or some other order of arguments
    {
        Argument a = new Argument("-contains");
        if (args.Length > 1)
        {
            a.Subargs.Add(args[1]);
        }
        else
        {
            a.Subargs.Add("");
        }
        arguments.Add("-contains", a); // create the missing -contains argument
    }
}

bool useContains = (arguments.ContainsKey("-contains"));
if (useContains || promptForContains)
{
    if (useContains == false)
    {
        arguments.Add("-contains", new("-contains"));
    }
    Argument arg = arguments["-contains"];
    if (arg.Subargs.Count < 1 || promptForContains)
    {
        PrompForContains(write, Cyan, arg);

        if (arg.Subargs.Count == 0)
        {
            write.WarningMessage("Empty -contains will select all lines");
            arg.Subargs.Add("");
        }
    }

    List<string> keepLines = [];

    int lineNumber = 1; // 1-based index for user facing numbering
    
    foreach (Line ln in linesOut)
    {
        string line = ln.Text;
        List<MatchSegment> possibleMatcheSegments = [];
        int matchedSegmentCount = 0;
        bool keep = false;
        int matchCount = 0; // count the number of different matches per line, if the result is >1 in normal mode, or equal to the segment count in -matchall mode, keep the line.
        foreach (string findthis in arg.Subargs)
        {
            if (useRegEx)
            {
                Regex regex;
                try
                {
                    regex = new Regex(findthis, regexOptions);
                }
                catch (Exception ex)
                {
                    write.ErrorMessageAndExit($"Regex error: {ex.Message}");
                    break;
                }
                var matches = regex.Matches(line);
                if (matches.Count > 0)
                {
                    matchCount += matches.Count; // total count of matches, can be multiple per segment per line if there are repeats
                    matchedSegmentCount++; // count if a segment is matched once, even if there are repetitions, used if ContainsMustMatch all is enabled
                    foreach (Match seg in matches)
                    {
                        MatchSegment ms = new MatchSegment(line.Substring(seg.Index, seg.Length), seg.Index, seg.Length, true)
                        {
                            lineNumber = lineNumber
                        };
                        possibleMatcheSegments.Add(ms);
                    }
                }
            }
            else // not using regex
            {
                if (line.Contains(findthis, stringComparison))
                {
                    matchCount += CountOccurences(line, findthis, stringComparison);
                    matchedSegmentCount++;
                    //matches++;
                }
            }
        }

        // decide if there are sufficient matches to keep the line
        //if (matchCount > 0)
        //{
        //    write.WarningMessage($"Lines {lineNumber} Matches: {matchCount}");
        //}

        if ((ContainsMustMatchAll == false && matchCount > 0) || (ContainsMustMatchAll && matchedSegmentCount == arg.Subargs.Count))
        {
            keep = true;
        }
        if (keep)
        {
            linesMatched++; // line is fully matched

            MatchedSegments.AddRange(possibleMatcheSegments);
        }
        ln.Enabled = keep;
        segmentsMatched += matchCount; // counts individual matches even when the line itself isn't successfully matched
        lineNumber++;
    }
}

int CountOccurences(string line, string find, StringComparison stringComparison)
{
    if (find == string.Empty) return 0;
    // https://stackoverflow.com/questions/541954/how-to-count-occurrences-of-a-char-string-within-a-string
    // count how many times a needle is found within a haystack by weighing the difference after the needles have been removed
    int originalLength = line.Length;
    string shorter = line.Replace(find, "", stringComparison);
    int diff = originalLength - shorter.Length;

    int count = diff / find.Length;
    return count;
}

bool useNot = arguments.ContainsKey("-not");
if (useNot || promptForNot)
{
    if (useNot == false)
    {
        arguments.Add("-not", new("-not"));
    }
    Argument arg = arguments["-not"];
    if (arg.Subargs.Count < 1 || promptForNot)
    {
        write.Line();
        write.Line("Configuring -not, you will be prompted for additional inputs until you enter an empty value.", Cyan);
        bool keepPrompting = true;
        while (keepPrompting)
        {
            write.Words("Enter -not value (Press enter to skip): ");
            string? subarg = Console.ReadLine();

            if (subarg == null || subarg == string.Empty)
            {
                keepPrompting = false;
            }
            else
            {
                arg.Subargs.Add(subarg);
            }
        }

        if (arg.Subargs.Count == 0)
        {
            write.WarningMessage("Empty -not entered, disabling the function.");
        }
    }

    if (arg.Subargs.Count > 0)
    {
        List<string> keepLines = [];

        foreach (Line ln in linesOut)
        {
            string line = ln.Text;
            bool keep = true;
            int matches = 0;
            foreach (string findthis in arg.Subargs)
            {
                if (useRegEx)
                {
                    Regex regex;
                    try
                    {
                        regex = new Regex(findthis, regexOptions);
                    }
                    catch (Exception ex)
                    {
                        write.ErrorMessageAndExit($"Regex error: {ex.Message}");
                        break;
                    }

                    if (regex.IsMatch(line))
                    {
                        matches++;

                    }
                }
                else // not using regex
                {
                    if (line.Contains(findthis, stringComparison))
                    {
                        matches += CountOccurences(line, findthis, stringComparison);
                    }
                }
                if (matches > 0) linesNotMatched++;
                segmentsNotMatched += matches;
            }

            if (matches > 0)
            {
                keep = false;
            }
            if (ln.Enabled)
            {
                ln.Enabled = keep;
            }
        }
    }
}

if (useNewLine) // add lines for extra readability
{
    write.Line();
    for (int i = 0; i < linesOut.Count; i++)
    {
        linesOut[i].Text = linesOut[i].Text + Environment.NewLine; // adds newlines, but doesn't create extra entries in the list
    }
}




if (arguments.ContainsKey("-split")) // split by a string, add newlines after split symbol
{
    Argument arg = arguments["-split"];
    if (arg.Subargs.Count < 1)
    {
        write.Line();
        write.Line("Enter text to use for splitting, or a valid alias: ");
        string? subarg = Console.ReadLine();
        if (subarg != null && subarg.Length > 0)
        {
            arg.Subargs.Add(subarg);
        }
        else
        {
            write.WarningMessage("User cancelled, disabling -split");
        }
    }
    if (arg.Subargs.Count > 0)
    {
        bool keepSplitterText = false;

        if (arg.Subargs.Count > 1 && arg.Subargs[1].ToLower() == "k")
        {
            keepSplitterText = true;
        }
        for (int i = 0; i < linesOut.Count; i++)
        {
            string splitter = arg.Subargs[0];
            splitter = ConvertCharacterNames(splitter);
            if (keepSplitterText)
            {
                linesOut[i].Text = linesOut[i].Text.Replace(splitter, splitter + Environment.NewLine);
            }
            else
            {
                linesOut[i].Text = linesOut[i].Text.Replace(splitter, Environment.NewLine);
            }
        }
    }
}

List<MatchSegment> AssembleHighlight(string line, List<MatchSegment> matches)
{
    List<MatchSegment> Unmatched = [];
    List<MatchSegment> AllSegments = [];
    matches = matches.OrderBy(x => x.Start).ToList();

    int position = 0;
    foreach (MatchSegment segment in matches) // fill in unmatched segments in the list, but marked as false for ismatched
    {
        if (position < segment.Start)
        {
            int length = segment.Start - position;
            Unmatched.Add(new MatchSegment(line.Substring(position, length), position, length, false));
        }
        position = segment.Start + segment.Length;
    }
    if (position < line.Length)
    {
        Unmatched.Add(new MatchSegment(line[position..], position, line.Length - position, false));
    }
    AllSegments.AddRange(matches);
    AllSegments.AddRange(Unmatched);

    AllSegments = AllSegments.OrderBy(x => x.Start).ToList();
    return AllSegments;
}

bool GetConfirmation(string text, ConsoleColor color)
{
    bool validInput = false;
    while (validInput == false)
    {
        write.Words(text, color);
        ConsoleKey result = Console.ReadKey().Key;
        write.Line();
        if (result == ConsoleKey.Y)
        {
            validInput = true;
            return true;
        }
        else if (result == ConsoleKey.N)
        {
            validInput = true;
        }
    }
    return false;
}

if (arguments.ContainsKey("-output"))
{
    outputMatchedLines = false;
    Argument arg = arguments["-output"];
    if (arg.Subargs.Count < 1)
    {
        outputMatchedLines = GetConfirmation("Output all matched lines? (Y/N): ", White);
        if (useRegEx)
        {
            outputMatchedSegments = GetConfirmation("Output matched segments? (Y/N): ", White);
        }
        outputAllLines = GetConfirmation("Output all lines and dim disabled? (Y/N): ", White);
        if (outputAllLines)
        {
            outputMatchedLines = true;
        }
        if (outputMatchedSegments)
        {
            write.Words("Input separator between segments: ");
            string? separator = Console.ReadLine();
            if (separator != null)
            {
                segmentOutputSeparator = separator;
            }
        }
    }
    else
    {
        foreach (string subarg in arg.Subargs)
        {
            if (subarg.Equals("line", StringComparison.OrdinalIgnoreCase)) outputMatchedLines = true;
            else if (subarg.Equals("lines", StringComparison.OrdinalIgnoreCase)) outputMatchedLines = true;
            else if (subarg.Equals("segment", StringComparison.OrdinalIgnoreCase)) outputMatchedSegments = true;
            else if (subarg.Equals("segments", StringComparison.OrdinalIgnoreCase)) outputMatchedSegments = true;
            else if (subarg.Equals("all", StringComparison.OrdinalIgnoreCase))
            {
                outputMatchedLines = true;
                outputAllLines = true;
            }
            else segmentOutputSeparator = subarg;
        }
    }
}
else
{
    outputMatchedLines = true;
}


// Output selected lines to console --------------------------------

List<string> savedSegmentLines = [];

if (outputMatchedSegments)
{
    if (useRegEx == false)
    {
        write.WarningMessage("Output 'segments' enabled, but -regex is not enabled. Can't list segments. Enable -regex and try again");
    }
    int lastLine = 0;
    if (segmentOutputSeparator.Equals("tab", StringComparison.OrdinalIgnoreCase))
    {
        segmentOutputSeparator = "\t";
    }
    if (segmentOutputSeparator.Equals("enter", StringComparison.OrdinalIgnoreCase))
    {
        segmentOutputSeparator = Environment.NewLine;
    }
    if (segmentOutputSeparator.Equals("quote", StringComparison.OrdinalIgnoreCase))
    {
        segmentOutputSeparator = "\"";
    }
    if (segmentOutputSeparator.Equals("dash", StringComparison.OrdinalIgnoreCase))
    {
        segmentOutputSeparator = "-";
    }

    string savedLine = "";
    for (int i = 0; i < MatchedSegments.Count; i++)
    {
        MatchSegment segment = MatchedSegments[i];
        if (segment.IsMatch == false) continue;
        if (linesOut[segment.lineNumber-1].Enabled == false) continue; // segment is in the list, but has been disabled by -not later
        
        if (segment.lineNumber > lastLine)
        {
            lastLine = segment.lineNumber;
            write.Line();
            savedSegmentLines.Add(savedLine); // new line starting, save the previous
            savedLine = "";
            if (showLineNumbers)
            {
                string numberText = $"[{segment.lineNumber}] ";
                write.Words(numberText, DarkGray);
                if (useNewLine)
                {
                    write.Line();
                }
                savedLine += numberText;
            }
        }

        write.Words(segment.Text, White);
        savedLine += segment.Text;

        if (i < MatchedSegments.Count - 1) // only try if it's not the last segment overall
        {
            if (MatchedSegments[i + 1].lineNumber == segment.lineNumber) // only output separator if the next segment is on the same line
            {
                write.Words(segmentOutputSeparator, DarkGray);
                savedLine += segmentOutputSeparator;
            }
        }
    }
    if (savedLine != "") // add the last line
    {
        savedSegmentLines.Add(savedLine);
    }
    write.Line();
}

if (outputMatchedLines)
{
    foreach (Line ln in linesOut)
    {
        if (ln.Enabled == false && outputAllLines == false) continue;
        if (showLineNumbers)
        {
            write.Words($"[{ln.LineNumber}] ", DarkGray);
            if (useNewLine)
            {
                write.Line();
            }
        }
        string line = ln.Text;
        if (highlightMatches && arguments.ContainsKey("-contains"))
        {
            Argument arg = arguments["-contains"];
            List<MatchSegment> matchSegments = [];
            if (useRegEx)
            {
                foreach (string segment in arg.Subargs)
                {

                    Regex regex;
                    try
                    {
                        regex = new Regex(segment, regexOptions);
                    }
                    catch (Exception ex)
                    {
                        write.ErrorMessageAndExit($"Regex error: {ex.Message}");
                        break;
                    }
                    var matches = regex.Matches(line);
                    foreach (Match match in matches)
                    {
                        matchSegments.Add(new MatchSegment(match.ToString(), match.Index, match.Length, true));
                    }

                }

            }
            else
            {
                foreach (string segment in arg.Subargs)
                {
                    List<int> indexes = line.AllIndexesOf(segment, stringComparison).ToList();
                    foreach (int index in indexes)
                    {
                        matchSegments.Add(new MatchSegment(line.Substring(index, segment.Length), index, segment.Length, true));
                    }
                }

            }

            if (ln.Enabled)
            {
                List<MatchSegment> allSegments = AssembleHighlight(line, matchSegments);
                foreach (MatchSegment segment in allSegments)
                {
                    write.Words(segment.Text, segment.IsMatch ? Yellow : Gray);
                }
            }
            else
            {
                write.Words(line, DarkGray);
            }
            Console.WriteLine();
        }
        else
        {
            if (ln.Enabled)
            {
                write.Line(line, Gray);
            }
            else if (ln.Enabled == false && outputAllLines)
            {
                write.Line(line, DarkGray);
            }
        }
    }
}

if (arguments.ContainsKey("-count"))
{
    write.Line();
    write.Line(["Lines matched -contains: ", $"{linesMatched}"], [Gray, White]);
    write.Line([$"Total matches -contains: ", $"{segmentsMatched}"], [Gray, White]);
    write.Line([$"Lines matched -not (after -contains filtering): ", $"{linesNotMatched}"], [Gray, White]);
    write.Line([$"Total matches -not (after -contains filtering): ", $"{segmentsNotMatched}"], [Gray, White]);
    write.Line([$"Selected ", $"{linesOut.Where(x => x.Enabled).Count()}", " lines of out of the original ", $"{linesArray.Length}"], [Gray, Cyan, Gray, White]);
    write.Line();
}

// Save output to file ---------------------------------------------
if (arguments.ContainsKey("-save"))
{
    Argument arg = arguments["-save"];
    if (arg.Subargs.Count < 1)
    {
        write.Line();
        write.Words("Enter target file path: ");
        string? fileinput = Console.ReadLine();
        if (fileinput != null && fileinput.Length > 0)
        {
            arg.Subargs.Add(fileinput);
        }
    }
    if (arg.Subargs.Count > 0)
    {
        string file = arg.Subargs[0];
        file = Path.GetFullPath(file);
        try
        {
            if (outputMatchedSegments && !outputMatchedLines)
            {
                File.WriteAllLines(file, savedSegmentLines);
            }
            else
            {
                if (showLineNumbers)
                {
                    File.WriteAllLines(file, linesOut.Where(x => x.Enabled).Select(x => x.NumberedText));
                }
                else
                {
                    File.WriteAllLines(file, linesOut.Where(x => x.Enabled).Select(x => x.Text));
                }
            }

            write.Line();
            write.Line($"Output saved to: {file}");
        }
        catch (Exception ex)
        {
            write.WarningMessage($"Error saving to file {file}:");
            write.WarningMessage(ex.Message);
        }
    }
    else
    {
        write.WarningMessage("-save enabled, but no filename was specified, output is not saved");
    }
}



Encoding GetEncoding(string encodingName)
{
    switch (encodingName.ToLowerInvariant())
    {
        case "":
            return Encoding.UTF8;
        case "default":
            return Encoding.Default;
        case "utf-8":
        case "utf8":
            return Encoding.UTF8;
        case "utf-8-bom":
        case "utf8bom":
            return Encoding.UTF8;
        case "latin1":
            return Encoding.Latin1;
        case "ascii":
            return Encoding.ASCII;
        default:
            try
            {
                if (int.TryParse(encodingName, out int value))
                {
                    return GetEncodingDOS(value);
                }
                else
                {
                    return Encoding.GetEncoding(encodingName);
                }
            }
            catch
            {
                write.WarningMessage($"Error parsing encoding {encodingName}, defaulting to UTF-8");
                return Encoding.UTF8; // should be unreachable
            }
    }
}

static Encoding GetEncodingDOS(int codepage)
{
    Encoding encoding;
    Encoding.RegisterProvider(CodePagesEncodingProvider.Instance);
    try
    {
        encoding = Encoding.GetEncoding(codepage);
    }
    catch
    {
        encoding = Encoding.UTF8;
    }
    return encoding;
}

static string ConvertCharacterNames(string name)
{
    switch (name)
    {
        case "comma": name = ","; break;
        case "tab": name = "\t"; break;
        case "space": name = " "; break;
        case "quote": name = "\""; break;
        case "dash": name = "-"; break;
        default:
            break;
    }
    return name;
}

static void PrompForContains(Write write, ConsoleColor Cyan, Argument arg)
{
    write.Line();
    write.Line("Configuring -contains, you will be prompted for additional inputs until you enter an empty value.", Cyan);
    bool keepPrompting = true;
    while (keepPrompting)
    {
        write.Words("Enter -contains value (Press enter to skip): ");
        string? subarg = Console.ReadLine();

        if (subarg == null || subarg == string.Empty)
        {
            keepPrompting = false;
        }
        else
        {
            arg.Subargs.Add(subarg);
        }
    }
}

//if (shouldPause)
//{
//    write.Line("Press any key to continue...");
//    Console.ReadKey();
//}