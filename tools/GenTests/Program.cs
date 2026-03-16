using GenTests;

if (args.Length < 2)
{
    Console.Error.WriteLine("Usage: GenTests <input-dir> <output-dir>");
    Console.Error.WriteLine("  input-dir:  Directory containing Yoga's generated C++ test files");
    Console.Error.WriteLine("  output-dir: Directory to write C# test files to");
    return 1;
}

var inputDir = args[0];
var outputDir = args[1];

if (!Directory.Exists(inputDir))
{
    Console.Error.WriteLine($"Input directory not found: {inputDir}");
    return 1;
}

Directory.CreateDirectory(outputDir);

var cppFiles = Directory.GetFiles(inputDir, "*.cpp");
Console.WriteLine($"Found {cppFiles.Length} C++ test files in {inputDir}");

int totalTests = 0;
int totalSkipped = 0;
int totalGtestSkip = 0;
int totalFiles = 0;

foreach (var cppFile in cppFiles.OrderBy(f => f))
{
    var fileName = Path.GetFileNameWithoutExtension(cppFile);

    // Strip "YG" prefix for class name, keep "Test" suffix
    var className = fileName.StartsWith("YG") ? fileName[2..] : fileName;

    var content = File.ReadAllText(cppFile);
    var tests = CppTestParser.ParseTests(content);

    if (tests.Count == 0)
    {
        Console.WriteLine($"  SKIP {fileName} (0 translatable tests)");
        continue;
    }

    // Only emit tests that don't have SKIPPED lines
    var cleanTests = tests.Where(t => !t.Body.Contains("// SKIPPED:")).ToList();
    totalSkipped += tests.Count - cleanTests.Count;

    if (cleanTests.Count == 0)
    {
        Console.WriteLine($"  SKIP {fileName} (all {tests.Count} tests had untranslatable lines)");
        continue;
    }

    int gtestSkipCount = cleanTests.Count(t => t.GtestSkip);
    totalGtestSkip += gtestSkipCount;

    var csContent = CppTestParser.GenerateCSharpFile(className, cleanTests);
    var outputFile = Path.Combine(outputDir, className + ".cs");
    File.WriteAllText(outputFile, csContent);

    totalTests += cleanTests.Count;
    totalFiles++;
    var skipInfo = tests.Count - cleanTests.Count > 0 ? $", {tests.Count - cleanTests.Count} untranslatable" : "";
    var gtestInfo = gtestSkipCount > 0 ? $", {gtestSkipCount} GTEST_SKIP" : "";
    Console.WriteLine($"  OK   {fileName} -> {className}.cs ({cleanTests.Count} tests{skipInfo}{gtestInfo})");
}

Console.WriteLine();
Console.WriteLine($"Generated {totalTests} tests in {totalFiles} files");
Console.WriteLine($"  {totalTests - totalGtestSkip} active, {totalGtestSkip} skipped (GTEST_SKIP in upstream)");
if (totalSkipped > 0)
    Console.WriteLine($"  {totalSkipped} tests with untranslatable patterns");

return 0;
