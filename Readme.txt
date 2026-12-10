FindLines
by Andreas Aakvik Gogstad, 2026
https://github.com/snjo/FindLines

Searches for text strings in a file, with regex support

FINDLINES -file FILE -contains "TEXT" ["TEXT"] (other arguments)
FINDLINES -file FILE -not "TEXT" ["TEXT"] (other arguments)
FINDLINES -file FILE -contains "TEXT" -not "TEXT" (other arguments)
FINDLINES FILE "TEXT"

-file FILEPATH          The file to read from
-save FILEPATH          Saves the selected lines to a file, using UTF-8
-regex                  Use regular expressions to parse -contains and -not
-encoding CODEPAGE      Read source file using UTF8/Latin1/865...
-casesensitive          Use strict case matching
-contains "aaa" +       Select all lines matching at least one of the arguments
-matchall               Lines must match all of the arguments when using -contains
-not "aaa" +            Shows all lines not matching any of the arguments
-numbers                Show line numbers
-newline                Separates each line found for ease of reading
-split ; [k]            Splits each line by a string. Aliases: tab, space, quote, dash. Option k to keep the string before the newline
-help                   This page

Parameters marked with + can take multiple strings
-contains and -not can be used in combination
Some arguments will prompt for input if enabled but missing a value. Use this if strings are hard 'escape' on the command line.
