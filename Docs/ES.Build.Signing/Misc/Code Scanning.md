Sometimes you need to check all the active branches to see if they contain a certain change.

- Clone [os.config - Repos (visualstudio.com)](https://microsoft.visualstudio.com/DefaultCollection/EngSys/_git/os.config)
- Build [GetFileFromVSTS]([GetFileFromVSTS.bp - Repos (azure.com)](https://dev.azure.com/microsoft/OSGTools/_git/OSGTools?path=%2Fsrc%2FMicrosoft%2FInternal%2FWindows%2FTools%2FSourceControl%2FGetFileFromVSTS%2FExe%2FGetFileFromVSTS.bp&_a=contents&version=GBmaster))
- Create a console app that reads the build configuration files in os.config looking for active builds and call GetFileFromVSTS to download the code files you are interested in.
- Search for the strings in the files you care about. You can then create a spreadsheet with this data for easy viewing and filtering.

Example code
``` C#
// See https://aka.ms/new-console-template for more information
using GetSourceFile5000;
using System.Diagnostics;

string osConfigDirectory = @"d:\os.config";
string[] branches = Directory.GetDirectories($"{osConfigDirectory}\\branches", "*", SearchOption.TopDirectoryOnly);
List<string> directoryNames = branches.Select(d => Path.GetFileName(d)).ToList();

string outputDirectory = "z:\\ToolsPath";
Directory.CreateDirectory(outputDirectory);

string badList = Path.Combine(outputDirectory, "_badBranch.txt");
List<string> badBranches = new();
if (File.Exists(badList))
{
    badBranches.AddRange(File.ReadAllLines(badList));
}
else
{
    File.WriteAllText(badList, string.Empty);
}

string resultsPath = Path.Combine(outputDirectory, "_results.csv");
if (File.Exists(resultsPath))
{
    File.Delete(resultsPath);
}

List<ToolsPathData> toolPathDataCollection = new();
const string filePath = "tools/ToolPaths.json";
const string queryString = "SIGNCERTINSTALLERDIR";

foreach (string directoryName in directoryNames)
{
    if (badBranches.Contains(directoryName))
    {
        Console.WriteLine($"[SKIP] BadBranch {directoryName}");
        continue;
    }

    string outputLocation = $"{outputDirectory}\\{directoryName}.json";

    ToolsPathData toolsPathData = new()
    {
        BranchName = directoryName,
        FilePath = filePath,
        QueryString = queryString,
    };

    if (File.Exists(outputLocation))
    {
        string contents = File.ReadAllText(outputLocation);
        if (contents.Contains(queryString))
        {
            toolsPathData.ContainsQueryString = true;
            Console.WriteLine($"[TRUE] {directoryName}");
        }
        else
        {
            toolsPathData.ContainsQueryString = false;
            Console.WriteLine($"[FALSE] {directoryName}");
        }

        Console.WriteLine($"[SKIP] ALREADY PROCESSED {directoryName}");
        toolPathDataCollection.Add(toolsPathData);
        continue;
    }

    string basicJsonPath = Path.Combine(osConfigDirectory, "branches", directoryName, "basic.json");
    string basicJsonContents = File.ReadAllText(basicJsonPath);
    if (!basicJsonContents.Contains("active"))
    {
        Console.WriteLine($"[SKIP] Inactive {directoryName}");
        continue;
    }

    Console.WriteLine($"[QUERY] {directoryName}");
    Process process = Process.Start(
        @"Z:\Drive\Work\GetSourceFile5000\GetSourceFile5000\external\VpackManagement\GetFileFromVSTS.exe",
        $@"/RepositoryName:os.2020 /FilePath:{filePath} /BranchName:official/{directoryName} /OutputPath:{outputLocation}");

    process.WaitForExit();
    if (process.ExitCode != 0)
    {
        Console.WriteLine($"[SKIP] ExitCode {process.ExitCode} {directoryName}");
        File.AppendAllLines(badList, new List<string> { directoryName });
        continue;
    }

    DateTime timeout = DateTime.Now.AddMinutes(1);
    while (!File.Exists(outputLocation))
    {
        Thread.Sleep(100);
    }

    if (File.Exists(outputLocation))
    {
        string contents = File.ReadAllText(outputLocation);
        if (contents.Contains(queryString))
        {
            toolsPathData.ContainsQueryString = true;
            Console.WriteLine($"[TRUE] {directoryName}");
        }
        else
        {
            toolsPathData.ContainsQueryString = false;
            Console.WriteLine($"[FALSE] {directoryName}");
        }

        Console.WriteLine($"[SKIP] ALREADY PROCESSED {directoryName}");
        toolPathDataCollection.Add(toolsPathData);
        continue;
    }
    else
    {
        Console.WriteLine($"[NOFILE] {directoryName}");
    }
}

toolPathDataCollection.ToCSV<ToolsPathData>(resultsPath);

Console.WriteLine("DONE");
Console.ReadLine();

namespace GetSourceFile5000
{
    using System;
    using System.Data;
    using System.Reflection;
    using System.Text;

    public static class Extensions
    {
        /// <summary>
        /// Save the collection to a CSV file to help with debugging and testing
        /// </summary>
        /// <param name="collection">The collection to serialize to CSV</param>
        /// <param name="path">Path to save the CSV output file to</param>
        public static void ToCSV<T>(this IEnumerable<T> collection, string path)
        {
            ArgumentNullException.ThrowIfNull(collection);
            ArgumentNullException.ThrowIfNull(path);

            using DataTable table = new();

            PropertyInfo[] props = typeof(T).GetProperties();
            foreach (var p in props)
            {
                table.Columns.Add(p.Name, typeof(string));
            }

            foreach (var w in collection)
            {
                DataRow row = table.NewRow();

                foreach (var p in props)
                {
                    // TODO: There is a bug I think where we have a SHA1 or Newline or quote or something...
                    // Some of the SHA1s in the dataset are something like "0 values. Investigate when time.
                    row.SetField<string>(p.Name, p.GetValue(w)?.ToString());
                }

                table.Rows.Add(row);
            }

            table.ToCSVFile(path);
        }

// Store the data to go into the CSV in an object. These will be your column names.

    internal class ToolsPathData
    {
        public string FilePath { get; set; }
        public string BranchName { get; set; }
        public string QueryString { get; set; }
        public bool ContainsQueryString { get; set; }
    }

// Put this in extensions method static class

        /// <summary>
        /// Write DataTable to CSV file
        /// </summary>
        /// <param name="dataTable">The DataTable</param>
        /// <param name="destinationPath">The path to save the file to</param>
        public static void ToCSVFile(this DataTable dataTable, string destinationPath)
        {
            ArgumentNullException.ThrowIfNull(dataTable);

            StringBuilder builder = new();

            for (int i = 0; i < dataTable.Columns.Count; i++)
            {
                if (dataTable.Columns[i].ColumnName.Contains(','))
                {
                    throw new InvalidDataException($"DataTable ColumnName '{dataTable.Columns[i].ColumnName}' is not allowed to have commas");
                }

                builder.Append(dataTable.Columns[i]);
                if (i < dataTable.Columns.Count - 1)
                {
                    builder.Append(',');
                }
            }

            builder.Append(Environment.NewLine);

            foreach (DataRow row in dataTable.Rows)
            {
                for (int i = 0; i < dataTable.Columns.Count; i++)
                {
                    if (!Convert.IsDBNull(row[i]))
                    {
                        string? value = row[i].ToString();
                        if (value != null && value.Contains(","))
                        {
                            builder.AppendFormat("\"{0}\"", value);
                        }
                        else
                        {
                            builder.Append(row[i].ToString());
                        }
                    }
                    if (i < dataTable.Columns.Count - 1)
                    {
                        builder.Append(',');
                    }
                }
                builder.Append(Environment.NewLine);
            }

            Console.WriteLine($"Write DataTable to CSV: {destinationPath}");
            File.WriteAllText(destinationPath, builder.ToString());
        }
    }
}
```