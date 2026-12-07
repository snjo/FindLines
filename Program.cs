using FindLines;
using System.Text;
using System.Text.RegularExpressions;

Encoding inEncoding = Encoding.UTF8;
Encoding outEncoding = Encoding.UTF8;

bool useRegEx = false;
string sourcefile = "";

RegexOptions regexOptions = RegexOptions.IgnoreCase;
StringComparison stringComparison = StringComparison.OrdinalIgnoreCase;
Write write = new Write();

ConsoleColor White = ConsoleColor.White;
//ConsoleColor Black = ConsoleColor.Black;
ConsoleColor Gray = ConsoleColor.Gray;
ConsoleColor DarkGray = ConsoleColor.DarkGray;
//ConsoleColor Red = ConsoleColor.Red;
//ConsoleColor Yellow = ConsoleColor.Yellow;
ConsoleColor Cyan = ConsoleColor.Cyan;
//ConsoleColor Green = ConsoleColor.Green;
//ConsoleColor Magenta = ConsoleColor.Magenta;
ConsoleColor Blue = ConsoleColor.Blue;

if (args.Length < 1) // in case the user is starting the program by double clicking, show help text and pause for key press instead of exiting immediately
{
    ShowHelp();
    Environment.Exit(0);
}

if (args[0] == "/?" || args[0].StartsWith("/h")) // extra handling of arguments starting with /, arguments starting with - like -help are handled normally
{
    ShowHelp();
    Environment.Exit(0);
}



void ShowHelp()
{
    write.Line("Searches for a text string in a file, with regex support");
    write.Line();
    write.Line(["FINDLINES ","-source ","FILE ","-contains ","\"TEXT\" [\"TEXT\"] ","(other arguments)"], [White,Cyan,Blue,Cyan,Blue,DarkGray]);
    write.Line(["FINDLINES ","-source ","FILE ","-not ","\"TEXT\" [\"TEXT\"] ","(other arguments)"],[White, Cyan, Blue, Cyan, Blue, DarkGray]);
    write.Line(["FINDLINES ", "-source ", "FILE ", "-contains ", "\"TEXT\" ","-not ","\"TEXT\" ", "(other arguments)"], [White, Cyan, Blue, Cyan, Blue, Cyan, Blue, DarkGray]);
    write.Line(["FINDLINES ","FILE \"TEXT\""], [White, Blue]);
    write.Line();
    write.Line(["-source ", "FILEPATH        ", "The file to read from"], [Cyan, Blue, Gray]);
    write.Line(["-regex                  ", "Use regular expressions to parse -contains and -not"], [Cyan, Gray]);
    write.Line(["-encoding ", "CODEPAGE      ", "Read source file using UTF8/Latin1/865..."], [Cyan, Blue, Gray]);
    write.Line(["-casesensitive          ", "Use strict case matching"], [Cyan, Gray]);
    write.Line(["-contains ","\"aaa\" +       ", "Select all matching one of the arguments"], [Cyan, Blue, Gray]);
    write.Line(["-matchall               ", "Must match all of the arguments when using -contains"], [Cyan, Gray]);
    write.Line(["-not ","\"aaa\" +            ", "Shows all lines not matching any of the arguments"], [Cyan, Blue, Gray]);
    write.Line(["-numbers                ", "Show line numbers"], [Cyan, Gray]);
    write.Line(["-newline                ", "Separates each line found for ease of reading"], [Cyan, Gray]);
    write.Line(["-split ",",                ", "Splits each line by the char or text. Aliases: comma, tab, space, quote, dash"], [Cyan, Blue, Gray]);
    write.Line(["-help                   ", "This page"], [Cyan, Gray]);
    write.Line();
    write.Line(["Parameters marked with ", "+", " can take multiple strings"], [Gray, Cyan, Gray, Cyan]);
    write.Line("-contains and -not can be used in combination");
}

// Build the arguments list

Dictionary<string, Argument> arguments = [];

for (int i = 0; i < args.Length; i++)
{
    string arg = args[i];
    if (arg.StartsWith("-"))
    {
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
                        //Console.WriteLine($"Escaped \\- to - in line {args[a]}");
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

if (arguments.ContainsKey("-casesensitive"))
{
    stringComparison = StringComparison.Ordinal;
    regexOptions = RegexOptions.None;
}

if (arguments.ContainsKey("-source") == false) // in case first argument is just the file name
{
    if (args[0].StartsWith("-") == false)
    {
        Argument a = new Argument("-source");
        a.Subargs.Add(args[0]);
        arguments.Add("-source",a);
    }
}

if (arguments.ContainsKey("-source"))
{
    Argument source = arguments["-source"];
    if (source.Subargs.Count == 0)
    {
        write.ErrorMessageAndExit("Missing filename in -source argument, please specify an input file.");
    }
    sourcefile = source.Subargs[0];
    if (File.Exists(sourcefile))
    {
        //write.Line($"Found file {sourcefile}");
    }
    else
    {
        write.ErrorMessageAndExit($"Source file not found: {sourcefile}");
    }
}
else
{
    write.ErrorMessageAndExit("Missing -source argument, please specify an input file.");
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
        write.ErrorMessageAndExit("Too few arguments in -encoding");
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

//Console.WriteLine($"Loaded {linesArray.Length} lines from source file {sourcefile}");
if (linesArray.Length < 1)
{
    write.ErrorMessageAndExit("No lines in source file, exiting");
}

List<string> linesOut = linesArray.ToList();

if (arguments.ContainsKey("-contains") == false && arguments.ContainsKey("-not") == false) // in case first argument is just the file name
{
    if (args[1].StartsWith("-") == false)
    {
        Argument a = new Argument("-contains");
        a.Subargs.Add(args[1]);
        arguments.Add("-contains", a);
    }
}

if (arguments.ContainsKey("-contains"))
{
    Argument arg = arguments["-contains"];
    if (arg.Subargs.Count < 1)
    {
        write.ErrorMessageAndExit("Too few arguments in -contains");
    }

    List<string> keepLines = [];

    foreach (string line in linesOut)
    {
        bool keep = false;
        int matches = 0;
        foreach (string text in arg.Subargs)
        {
            
            if (useRegEx)
            {
                Regex regex = new Regex(text, regexOptions);
                if (regex.IsMatch(line))
                {
                    matches++;
                }
            }
            else
            {
                if (line.Contains(text, stringComparison))
                {
                    matches++;
                }
            }
        }
        if ((ContainsMustMatchAll == false && matches > 0) || (ContainsMustMatchAll && matches == arg.Subargs.Count))
        {
            keep = true;
        }
        if (keep)
        {
            keepLines.Add(line);
        }
        linesOut = keepLines;
    }
}




if (arguments.ContainsKey("-not"))
{
    Argument arg = arguments["-not"];
    if (arg.Subargs.Count < 1)
    {
        write.ErrorMessageAndExit("Too few arguments in -not");
    }

    List<string> keepLines = [];

    foreach (string line in linesOut)
    {
        bool keep = true;
        int matches = 0;
        foreach (string text in arg.Subargs)
        {
            if (useRegEx)
            {
                Regex regex = new Regex(text, regexOptions);
                if (regex.IsMatch(line))
                {
                    matches++;
                }
            }
            else
            {
                if (line.Contains(text, stringComparison))
                {
                    matches++;
                }
            }
        }
        
        //if ((ContainsMustMatchAll == false && matches > 0) || (ContainsMustMatchAll && matches == arg.Subargs.Count))
        if (matches > 0)
        {
            keep = false;
        }
        if (keep)
        {
            keepLines.Add(line);
        }
        linesOut = keepLines;
    }
}

if (arguments.ContainsKey("-newline"))
{
    for (int i = 0; i < linesOut.Count; i++)
    {
        linesOut[i] = linesOut[i] + Environment.NewLine;
    }
}

if (arguments.ContainsKey("-numbers"))
{
    string newlineOption = "";
    if (arguments.ContainsKey("-split") || arguments.ContainsKey("-newline")) 
    { 
        newlineOption = Environment.NewLine;
    }
    for (int i = 0; i < linesOut.Count; i++)
    {
        linesOut[i] = $"[{i + 1}] " + newlineOption + linesOut[i];
    }
}



if (arguments.ContainsKey("-split"))
{
    Argument arg = arguments["-split"];
    if (arg.Subargs.Count < 1)
    {
        write.ErrorMessageAndExit("Missing arguments in -split, expecting 'comma', 'tab', or character like ';' ");
    }
    for (int i = 0; i < linesOut.Count; i++)
    {
        string splitter = arg.Subargs[0];
        splitter = ConvertCharacterNames(splitter);
        linesOut[i] = linesOut[i].Replace(splitter, Environment.NewLine);
    }

}

    foreach (string line in linesOut)
{
    Console.WriteLine(line);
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