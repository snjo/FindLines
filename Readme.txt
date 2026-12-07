Searches for a text string in a file, with regex support

FINDLINES -source FILE -contains "TEXT" ["TEXT"] (other arguments)
FINDLINES -source FILE -not "TEXT" ["TEXT"] (other arguments)
FINDLINES -source FILE -contains "TEXT" -not "TEXT" (other arguments)
FINDLINES FILE "TEXT"

-source FILEPATH        The file to read from
-regex                  Use regular expressions to parse -contains and -not
-encoding CODEPAGE      Read source file using UTF8/Latin1/865...
-casesensitive          Use strict case matching
-contains "aaa" +       Select all matching one of the arguments
-matchall               Must match all of the arguments when using -contains
-not "aaa" +            Shows all lines not matching any of the arguments
-numbers                Show line numbers
-help                   This page

Parameters marked with + can take multiple strings
-contains and -not can be used in combination