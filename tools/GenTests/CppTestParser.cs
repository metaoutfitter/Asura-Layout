using System.Text;
using System.Text.RegularExpressions;

namespace GenTests;

public class CppTestParser
{
    // Features we cannot translate - skip tests containing these
    private static readonly string[] SkipPatterns =
    [
        "YGNodeSetBaselineFunc",
        "YGNodeSetDirtiedFunc",
        "YGNodeSetIsReferenceBaseline",
        "YGNodeSetNodeType",
    ];

    // Enum mappings: YG prefix value -> C# enum
    private static readonly Dictionary<string, string> EnumMap = new()
    {
        // FlexDirection
        ["YGFlexDirectionColumn"] = "FlexDirection.Column",
        ["YGFlexDirectionColumnReverse"] = "FlexDirection.ColumnReverse",
        ["YGFlexDirectionRow"] = "FlexDirection.Row",
        ["YGFlexDirectionRowReverse"] = "FlexDirection.RowReverse",

        // Align
        ["YGAlignAuto"] = "Align.Auto",
        ["YGAlignFlexStart"] = "Align.FlexStart",
        ["YGAlignCenter"] = "Align.Center",
        ["YGAlignFlexEnd"] = "Align.FlexEnd",
        ["YGAlignStretch"] = "Align.Stretch",
        ["YGAlignBaseline"] = "Align.Baseline",
        ["YGAlignSpaceBetween"] = "Align.SpaceBetween",
        ["YGAlignSpaceAround"] = "Align.SpaceAround",
        ["YGAlignSpaceEvenly"] = "Align.SpaceEvenly",

        // Justify
        ["YGJustifyFlexStart"] = "Justify.FlexStart",
        ["YGJustifyCenter"] = "Justify.Center",
        ["YGJustifyFlexEnd"] = "Justify.FlexEnd",
        ["YGJustifySpaceBetween"] = "Justify.SpaceBetween",
        ["YGJustifySpaceAround"] = "Justify.SpaceAround",
        ["YGJustifySpaceEvenly"] = "Justify.SpaceEvenly",

        // Wrap
        ["YGWrapNoWrap"] = "Wrap.NoWrap",
        ["YGWrapWrap"] = "Wrap.Wrap",
        ["YGWrapWrapReverse"] = "Wrap.WrapReverse",

        // Overflow
        ["YGOverflowVisible"] = "Overflow.Visible",
        ["YGOverflowHidden"] = "Overflow.Hidden",
        ["YGOverflowScroll"] = "Overflow.Scroll",

        // Display
        ["YGDisplayFlex"] = "Display.Flex",
        ["YGDisplayNone"] = "Display.None",
        ["YGDisplayContents"] = "Display.Contents",

        // PositionType
        ["YGPositionTypeStatic"] = "PositionType.Static",
        ["YGPositionTypeRelative"] = "PositionType.Relative",
        ["YGPositionTypeAbsolute"] = "PositionType.Absolute",

        // Direction
        ["YGDirectionInherit"] = "Direction.Inherit",
        ["YGDirectionLTR"] = "Direction.LTR",
        ["YGDirectionRTL"] = "Direction.RTL",

        // BoxSizing
        ["YGBoxSizingBorderBox"] = "BoxSizing.BorderBox",
        ["YGBoxSizingContentBox"] = "BoxSizing.ContentBox",

        // Edge
        ["YGEdgeLeft"] = "Edge.Left",
        ["YGEdgeTop"] = "Edge.Top",
        ["YGEdgeRight"] = "Edge.Right",
        ["YGEdgeBottom"] = "Edge.Bottom",
        ["YGEdgeStart"] = "Edge.Start",
        ["YGEdgeEnd"] = "Edge.End",
        ["YGEdgeHorizontal"] = "Edge.Horizontal",
        ["YGEdgeVertical"] = "Edge.Vertical",
        ["YGEdgeAll"] = "Edge.All",

        // Gutter
        ["YGGutterColumn"] = "Gutter.Column",
        ["YGGutterRow"] = "Gutter.Row",
        ["YGGutterAll"] = "Gutter.All",

        // ExperimentalFeature
        ["YGExperimentalFeatureWebFlexBasis"] = "ExperimentalFeature.WebFlexBasis",
        ["YGExperimentalFeatureAbsolutePercentageAgainstPaddingEdge"] = "ExperimentalFeature.AbsolutePercentageAgainstPaddingEdge",
        ["YGExperimentalFeatureFixFlexBasisFitContent"] = "ExperimentalFeature.FixFlexBasisFitContent",
    };

    // Track YGNodeSetContext text per node variable, used when translating YGNodeSetMeasureFunc
    [ThreadStatic]
    private static Dictionary<string, string>? _contextMap;

    /// <summary>
    /// Parse a C++ test file and return a list of (testName, csharpBody, gtestSkip) tuples.
    /// </summary>
    public static List<(string Name, string Body, bool GtestSkip)> ParseTests(string cppContent)
    {
        var results = new List<(string, string, bool)>();

        // Split into individual TEST blocks
        var testPattern = new Regex(
            @"TEST\s*\(\s*\w+\s*,\s*(\w+)\s*\)\s*\{",
            RegexOptions.Compiled);

        var matches = testPattern.Matches(cppContent);

        for (int i = 0; i < matches.Count; i++)
        {
            var match = matches[i];
            var testName = match.Groups[1].Value;
            int braceStart = match.Index + match.Length - 1;

            // Find matching closing brace
            int bodyEnd = FindMatchingBrace(cppContent, braceStart);
            if (bodyEnd < 0) continue;

            var body = cppContent.Substring(braceStart + 1, bodyEnd - braceStart - 1);

            // Check if we should skip this test
            if (ShouldSkip(body)) continue;

            bool hasGtestSkip = body.Contains("GTEST_SKIP()");

            // Reset context map for each test
            _contextMap = new Dictionary<string, string>();
            var csBody = TranslateBody(body);
            if (csBody != null)
            {
                results.Add((testName, csBody, hasGtestSkip));
            }
        }

        return results;
    }

    private static bool ShouldSkip(string body)
    {
        foreach (var pattern in SkipPatterns)
        {
            if (body.Contains(pattern))
                return true;
        }
        return false;
    }

    private static int FindMatchingBrace(string text, int openPos)
    {
        int depth = 1;
        for (int i = openPos + 1; i < text.Length; i++)
        {
            if (text[i] == '{') depth++;
            else if (text[i] == '}')
            {
                depth--;
                if (depth == 0) return i;
            }
        }
        return -1;
    }

    private static string? TranslateBody(string body)
    {
        var sb = new StringBuilder();
        var lines = body.Split('\n')
            .Select(l => l.Trim())
            .Where(l => !string.IsNullOrWhiteSpace(l))
            .ToList();

        try
        {
            foreach (var line in lines)
            {
                var translated = TranslateLine(line);
                if (translated != null)
                {
                    sb.AppendLine("    " + translated);
                }
                // null means we skip the line (e.g., variable declarations handled implicitly, or free calls)
            }
        }
        catch
        {
            return null; // Skip tests we can't translate
        }

        return sb.ToString();
    }

    private static string? TranslateLine(string line)
    {
        // Remove trailing semicolons for matching, but we'll add them back
        var trimmed = line.TrimEnd(';').Trim();

        // Skip comments and includes
        if (line.StartsWith("//") || line.StartsWith("#") || line.StartsWith("/*") || line.StartsWith("*"))
            return null;

        // GTEST_SKIP() - skip this line (test still gets generated)
        if (trimmed == "GTEST_SKIP()" || trimmed.StartsWith("GTEST_SKIP()"))
            return null;

        // YGConfigNew
        if (Regex.IsMatch(trimmed, @"(const\s+)?YGConfigRef\s+(\w+)\s*=\s*YGConfigNew\(\)"))
        {
            var m = Regex.Match(trimmed, @"(const\s+)?YGConfigRef\s+(\w+)\s*=\s*YGConfigNew\(\)");
            return $"using var {m.Groups[2].Value} = new AsuraConfig();";
        }

        // YGNodeNewWithConfig
        if (Regex.IsMatch(trimmed, @"(const\s+)?YGNodeRef\s+(\w+)\s*=\s*YGNodeNewWithConfig\((\w+)\)"))
        {
            var m = Regex.Match(trimmed, @"(const\s+)?YGNodeRef\s+(\w+)\s*=\s*YGNodeNewWithConfig\((\w+)\)");
            return $"var {m.Groups[2].Value} = AsuraNode.Create({m.Groups[3].Value});";
        }

        // YGConfigSetExperimentalFeatureEnabled(config, feature, true/false)
        {
            var m = Regex.Match(trimmed, @"YGConfigSetExperimentalFeatureEnabled\((\w+),\s*(YG\w+),\s*(true|false)\)");
            if (m.Success)
            {
                var config = m.Groups[1].Value;
                var feature = MapEnum(m.Groups[2].Value);
                var enabled = m.Groups[3].Value;
                return $"{config}.SetExperimentalFeatureEnabled({feature}, {enabled});";
            }
        }

        // YGNodeSetContext(node, (void*)"text") - store for later use with measure func
        {
            var m = Regex.Match(trimmed, @"YGNodeSetContext\((\w+),\s*\(void\*\)\s*""((?:[^""\\]|\\.)*)""");
            if (m.Success)
            {
                var node = m.Groups[1].Value;
                var text = m.Groups[2].Value;
                _contextMap ??= new Dictionary<string, string>();
                _contextMap[node] = text;
                return null; // Don't emit anything; will be used when SetMeasureFunc is called
            }
        }

        // YGNodeSetMeasureFunc(node, &facebook::yoga::test::IntrinsicSizeMeasure)
        {
            var m = Regex.Match(trimmed, @"YGNodeSetMeasureFunc\((\w+),\s*&facebook::yoga::test::IntrinsicSizeMeasure\)");
            if (m.Success)
            {
                var node = m.Groups[1].Value;
                _contextMap ??= new Dictionary<string, string>();
                if (_contextMap.TryGetValue(node, out var text))
                {
                    // Escape the text for C# string literal
                    var escaped = text.Replace("\\", "\\\\").Replace("\"", "\\\"");
                    return $"{node}.SetMeasureFunc(MeasureFunctions.CreateIntrinsicSizeMeasure(\"{escaped}\"));";
                }
                else
                {
                    // No context set, use empty string
                    return $"{node}.SetMeasureFunc(MeasureFunctions.CreateIntrinsicSizeMeasure(\"\"));";
                }
            }
        }

        // Size keyword setters: YGNodeStyleSet{Prop}{FitContent|MaxContent|Stretch}(node)
        // These cover Width, Height, MinWidth, MinHeight, MaxWidth, MaxHeight, FlexBasis
        {
            var m = Regex.Match(trimmed, @"YGNodeStyleSet(\w+)(FitContent|MaxContent|Stretch)\((\w+)\)");
            if (m.Success)
            {
                var prop = m.Groups[1].Value;
                var keyword = m.Groups[2].Value;
                var node = m.Groups[3].Value;
                var csProp = MapSizeKeywordProp(prop);
                if (csProp != null)
                {
                    return $"{node}.{csProp} = LayoutValue.{keyword};";
                }
            }
        }

        // YGNodeStyleSetFlexDirection(node, YGFlexDirectionColumn)
        if (TryMatchStyleSetEnum(trimmed, "FlexDirection", "FlexDirection", out var result)) return result;
        if (TryMatchStyleSetEnum(trimmed, "JustifyContent", "JustifyContent", out result)) return result;
        if (TryMatchStyleSetEnum(trimmed, "AlignItems", "AlignItems", out result)) return result;
        if (TryMatchStyleSetEnum(trimmed, "AlignSelf", "AlignSelf", out result)) return result;
        if (TryMatchStyleSetEnum(trimmed, "AlignContent", "AlignContent", out result)) return result;
        if (TryMatchStyleSetEnum(trimmed, "FlexWrap", "FlexWrap", out result)) return result;
        if (TryMatchStyleSetEnum(trimmed, "Overflow", "Overflow", out result)) return result;
        if (TryMatchStyleSetEnum(trimmed, "Display", "Display", out result)) return result;
        if (TryMatchStyleSetEnum(trimmed, "PositionType", "PositionType", out result)) return result;
        if (TryMatchStyleSetEnum(trimmed, "BoxSizing", "BoxSizing", out result)) return result;

        // YGNodeStyleSetDirection(node, YGDirectionRTL) -> node.Direction = Direction.RTL
        if (TryMatchStyleSetEnum(trimmed, "Direction", "Direction", out result)) return result;

        // Simple float property setters
        if (TryMatchStyleSetFloat(trimmed, "Width", "Width", out result)) return result;
        if (TryMatchStyleSetFloat(trimmed, "Height", "Height", out result)) return result;
        if (TryMatchStyleSetFloat(trimmed, "MinWidth", "MinWidth", out result)) return result;
        if (TryMatchStyleSetFloat(trimmed, "MinHeight", "MinHeight", out result)) return result;
        if (TryMatchStyleSetFloat(trimmed, "MaxWidth", "MaxWidth", out result)) return result;
        if (TryMatchStyleSetFloat(trimmed, "MaxHeight", "MaxHeight", out result)) return result;
        if (TryMatchStyleSetFloat(trimmed, "FlexGrow", "FlexGrow", out result)) return result;
        if (TryMatchStyleSetFloat(trimmed, "FlexShrink", "FlexShrink", out result)) return result;
        if (TryMatchStyleSetFloat(trimmed, "FlexBasis", "FlexBasis", out result)) return result;
        if (TryMatchStyleSetFloat(trimmed, "AspectRatio", "AspectRatio", out result)) return result;

        // Percent setters: YGNodeStyleSetWidthPercent(node, 50) -> node.Width = LayoutValue.Percent(50)
        if (TryMatchStyleSetPercent(trimmed, "Width", "Width", out result)) return result;
        if (TryMatchStyleSetPercent(trimmed, "Height", "Height", out result)) return result;
        if (TryMatchStyleSetPercent(trimmed, "MinWidth", "MinWidth", out result)) return result;
        if (TryMatchStyleSetPercent(trimmed, "MinHeight", "MinHeight", out result)) return result;
        if (TryMatchStyleSetPercent(trimmed, "MaxWidth", "MaxWidth", out result)) return result;
        if (TryMatchStyleSetPercent(trimmed, "MaxHeight", "MaxHeight", out result)) return result;
        if (TryMatchStyleSetPercent(trimmed, "FlexBasis", "FlexBasis", out result)) return result;

        // Auto setters: YGNodeStyleSetWidthAuto(node) -> node.Width = LayoutValue.Auto
        if (TryMatchStyleSetAuto(trimmed, "Width", "Width", out result)) return result;
        if (TryMatchStyleSetAuto(trimmed, "Height", "Height", out result)) return result;
        if (TryMatchStyleSetAuto(trimmed, "FlexBasis", "FlexBasis", out result)) return result;

        // Edge-based setters: YGNodeStyleSetMargin(node, YGEdgeLeft, 10)
        if (TryMatchEdgeSetter(trimmed, "Margin", "SetMargin", out result)) return result;
        if (TryMatchEdgeSetter(trimmed, "Padding", "SetPadding", out result)) return result;
        if (TryMatchEdgeSetter(trimmed, "Border", "SetBorder", out result)) return result;
        if (TryMatchEdgeSetter(trimmed, "Position", "SetPosition", out result)) return result;

        // Edge percent setters: YGNodeStyleSetMarginPercent(node, YGEdgeLeft, 10)
        if (TryMatchEdgePercentSetter(trimmed, "Margin", "SetMargin", out result)) return result;
        if (TryMatchEdgePercentSetter(trimmed, "Padding", "SetPadding", out result)) return result;
        if (TryMatchEdgePercentSetter(trimmed, "Position", "SetPosition", out result)) return result;

        // Edge auto setters: YGNodeStyleSetMarginAuto(node, YGEdgeLeft)
        if (TryMatchEdgeAutoSetter(trimmed, "Margin", "SetMargin", out result)) return result;
        if (TryMatchEdgeAutoSetter(trimmed, "Position", "SetPosition", out result)) return result;

        // Gap: YGNodeStyleSetGap(node, YGGutterAll, 10)
        {
            var m = Regex.Match(trimmed, @"YGNodeStyleSetGap\((\w+),\s*(YG\w+),\s*(.+)\)");
            if (m.Success)
            {
                var node = m.Groups[1].Value;
                var gutter = MapEnum(m.Groups[2].Value);
                var val = m.Groups[3].Value;
                if (gutter == "Gutter.All")
                    return $"{node}.Gap = {FormatFloat(val)};";
                else if (gutter == "Gutter.Row")
                    return $"{node}.RowGap = {FormatFloat(val)};";
                else if (gutter == "Gutter.Column")
                    return $"{node}.ColumnGap = {FormatFloat(val)};";
                else
                    return $"{node}.Internal.Style.SetGap({gutter}, StyleLength.Points({FormatFloat(val)}));";
            }
        }

        // Gap percent: YGNodeStyleSetGapPercent(node, YGGutterAll, 10)
        {
            var m = Regex.Match(trimmed, @"YGNodeStyleSetGapPercent\((\w+),\s*(YG\w+),\s*(.+)\)");
            if (m.Success)
            {
                var node = m.Groups[1].Value;
                var gutter = MapEnum(m.Groups[2].Value);
                var val = m.Groups[3].Value;
                return $"{node}.Internal.Style.SetGap({gutter}, StyleLength.Percent({FormatFloat(val)}));";
            }
        }

        // YGNodeInsertChild(parent, child, index)
        {
            var m = Regex.Match(trimmed, @"YGNodeInsertChild\((\w+),\s*(\w+),\s*(\w+)\)");
            if (m.Success)
            {
                var parent = m.Groups[1].Value;
                var child = m.Groups[2].Value;
                var index = m.Groups[3].Value;
                return $"{parent}.Add({child});";
            }
        }

        // YGNodeCalculateLayout(root, YGUndefined, YGUndefined, YGDirectionLTR)
        {
            var m = Regex.Match(trimmed, @"YGNodeCalculateLayout\((\w+),\s*(.+?),\s*(.+?),\s*(YG\w+)\)");
            if (m.Success)
            {
                var node = m.Groups[1].Value;
                var w = m.Groups[2].Value.Trim();
                var h = m.Groups[3].Value.Trim();
                var dir = MapEnum(m.Groups[4].Value);

                bool wUndef = w == "YGUndefined";
                bool hUndef = h == "YGUndefined";
                bool dirLTR = dir == "Direction.LTR";

                if (wUndef && hUndef && dirLTR)
                    return $"{node}.CalculateLayout();";
                else if (wUndef && hUndef)
                    return $"{node}.CalculateLayout(float.NaN, float.NaN, {dir});";
                else
                    return $"{node}.CalculateLayout({(wUndef ? "float.NaN" : FormatFloat(w))}, {(hUndef ? "float.NaN" : FormatFloat(h))}, {dir});";
            }
        }

        // ASSERT_FLOAT_EQ(expected, YGNodeLayoutGetLeft(node))
        {
            var m = Regex.Match(trimmed, @"ASSERT_FLOAT_EQ\((.+?),\s*YGNodeLayoutGet(\w+)\((\w+)\)\)");
            if (m.Success)
            {
                var expected = m.Groups[1].Value.Trim();
                var prop = m.Groups[2].Value;
                var node = m.Groups[3].Value;
                return $"Assert.Equal({FormatFloat(expected)}f, {node}.Layout.{prop});";
            }
        }

        // ASSERT_TRUE(YGNodeLayoutGetHadOverflow(node))
        {
            var m = Regex.Match(trimmed, @"ASSERT_TRUE\(YGNodeLayoutGetHadOverflow\((\w+)\)\)");
            if (m.Success)
            {
                // Skip had-overflow assertions as they're not in our LayoutResult
                return null;
            }
        }
        {
            var m = Regex.Match(trimmed, @"ASSERT_FALSE\(YGNodeLayoutGetHadOverflow\((\w+)\)\)");
            if (m.Success)
            {
                return null;
            }
        }

        // YGNodeFreeRecursive(root) -> root.Dispose()
        {
            var m = Regex.Match(trimmed, @"YGNodeFreeRecursive\((\w+)\)");
            if (m.Success)
            {
                return $"{m.Groups[1].Value}.Dispose();";
            }
        }

        // YGConfigFree(config) -> handled by using
        if (trimmed.StartsWith("YGConfigFree("))
            return null;

        // YGConfigSetPointScaleFactor(config, value)
        {
            var m = Regex.Match(trimmed, @"YGConfigSetPointScaleFactor\((\w+),\s*(.+)\)");
            if (m.Success)
            {
                return $"{m.Groups[1].Value}.PointScaleFactor = {FormatFloat(m.Groups[2].Value)};";
            }
        }

        // YGConfigSetUseWebDefaults(config, true)
        {
            var m = Regex.Match(trimmed, @"YGConfigSetUseWebDefaults\((\w+),\s*(true|false)\)");
            if (m.Success)
            {
                return $"{m.Groups[1].Value}.UseWebDefaults = {m.Groups[2].Value};";
            }
        }

        // Skip unknown lines rather than failing
        return $"// SKIPPED: {line}";
    }

    /// <summary>
    /// Map a C++ property name used in size keyword setters to the C# property name.
    /// e.g., "Width" -> "Width", "MinWidth" -> "MinWidth", "FlexBasis" -> "FlexBasis"
    /// </summary>
    private static string? MapSizeKeywordProp(string cppProp)
    {
        return cppProp switch
        {
            "Width" => "Width",
            "Height" => "Height",
            "MinWidth" => "MinWidth",
            "MinHeight" => "MinHeight",
            "MaxWidth" => "MaxWidth",
            "MaxHeight" => "MaxHeight",
            "FlexBasis" => "FlexBasis",
            _ => null,
        };
    }

    private static bool TryMatchStyleSetEnum(string line, string cppProp, string csProp, out string? result)
    {
        var m = Regex.Match(line, $@"YGNodeStyleSet{cppProp}\((\w+),\s*(YG\w+)\)");
        if (m.Success)
        {
            var node = m.Groups[1].Value;
            var enumVal = MapEnum(m.Groups[2].Value);
            result = $"{node}.{csProp} = {enumVal};";
            return true;
        }
        result = null;
        return false;
    }

    private static bool TryMatchStyleSetFloat(string line, string cppProp, string csProp, out string? result)
    {
        var m = Regex.Match(line, $@"YGNodeStyleSet{cppProp}\((\w+),\s*(.+)\)");
        if (m.Success)
        {
            var node = m.Groups[1].Value;
            var val = m.Groups[2].Value.Trim();
            result = $"{node}.{csProp} = {FormatFloat(val)};";
            return true;
        }
        result = null;
        return false;
    }

    private static bool TryMatchStyleSetPercent(string line, string cppProp, string csProp, out string? result)
    {
        var m = Regex.Match(line, $@"YGNodeStyleSet{cppProp}Percent\((\w+),\s*(.+)\)");
        if (m.Success)
        {
            var node = m.Groups[1].Value;
            var val = m.Groups[2].Value.Trim();
            result = $"{node}.{csProp} = LayoutValue.Percent({FormatFloat(val)});";
            return true;
        }
        result = null;
        return false;
    }

    private static bool TryMatchStyleSetAuto(string line, string cppProp, string csProp, out string? result)
    {
        var m = Regex.Match(line, $@"YGNodeStyleSet{cppProp}Auto\((\w+)\)");
        if (m.Success)
        {
            var node = m.Groups[1].Value;
            result = $"{node}.{csProp} = LayoutValue.Auto;";
            return true;
        }
        result = null;
        return false;
    }

    private static bool TryMatchEdgeSetter(string line, string cppProp, string csMethod, out string? result)
    {
        var m = Regex.Match(line, $@"YGNodeStyleSet{cppProp}\((\w+),\s*(YG\w+),\s*(.+)\)");
        if (m.Success)
        {
            var node = m.Groups[1].Value;
            var edge = MapEnum(m.Groups[2].Value);
            var val = m.Groups[3].Value.Trim();
            result = $"{node}.Internal.Style.{csMethod}({edge}, StyleLength.Points({FormatFloat(val)}));";
            return true;
        }
        result = null;
        return false;
    }

    private static bool TryMatchEdgePercentSetter(string line, string cppProp, string csMethod, out string? result)
    {
        var m = Regex.Match(line, $@"YGNodeStyleSet{cppProp}Percent\((\w+),\s*(YG\w+),\s*(.+)\)");
        if (m.Success)
        {
            var node = m.Groups[1].Value;
            var edge = MapEnum(m.Groups[2].Value);
            var val = m.Groups[3].Value.Trim();
            result = $"{node}.Internal.Style.{csMethod}({edge}, StyleLength.Percent({FormatFloat(val)}));";
            return true;
        }
        result = null;
        return false;
    }

    private static bool TryMatchEdgeAutoSetter(string line, string cppProp, string csMethod, out string? result)
    {
        var m = Regex.Match(line, $@"YGNodeStyleSet{cppProp}Auto\((\w+),\s*(YG\w+)\)");
        if (m.Success)
        {
            var node = m.Groups[1].Value;
            var edge = MapEnum(m.Groups[2].Value);
            result = $"{node}.Internal.Style.{csMethod}({edge}, StyleLength.Auto());";
            return true;
        }
        result = null;
        return false;
    }

    private static string MapEnum(string ygEnum)
    {
        if (EnumMap.TryGetValue(ygEnum, out var mapped))
            return mapped;

        // Fallback: try to infer from naming pattern
        // e.g., YGFlexDirectionColumn -> strip YG, find enum type
        throw new NotSupportedException($"Unknown enum value: {ygEnum}");
    }

    private static string FormatFloat(string value)
    {
        value = value.Trim();
        if (value == "YGUndefined") return "float.NaN";

        // Handle trailing f suffix from C++
        if (value.EndsWith("f")) value = value[..^1];

        // If it's a plain integer, keep it as is (implicit conversion handles it)
        if (int.TryParse(value, out _)) return value;

        // If it's a decimal number, add f suffix for C# float literal
        if (float.TryParse(value, System.Globalization.NumberStyles.Float,
            System.Globalization.CultureInfo.InvariantCulture, out _))
            return value + "f";

        return value;
    }

    /// <summary>
    /// Convert a C++ test name to a C# method name.
    /// e.g., flex_direction_column -> Flex_direction_column
    /// </summary>
    public static string ToCSharpMethodName(string cppName)
    {
        if (string.IsNullOrEmpty(cppName)) return cppName;
        return char.ToUpper(cppName[0]) + cppName[1..];
    }

    /// <summary>
    /// Generate a complete C# test file from parsed tests.
    /// </summary>
    public static string GenerateCSharpFile(string className, List<(string Name, string Body, bool GtestSkip)> tests)
    {
        var sb = new StringBuilder();
        sb.AppendLine("// Auto-generated by GenTests tool - do not edit manually");
        sb.AppendLine("using Xunit;");
        sb.AppendLine("using Asura.Layout;");
        sb.AppendLine("using Asura.Layout.Core.Enums;");
        sb.AppendLine("using Asura.Layout.Core.Style;");
        sb.AppendLine();
        sb.AppendLine($"namespace Asura.Layout.Tests.Generated;");
        sb.AppendLine();
        sb.AppendLine($"public class {className}");
        sb.AppendLine("{");

        for (int i = 0; i < tests.Count; i++)
        {
            var (name, body, gtestSkip) = tests[i];
            if (gtestSkip)
                sb.AppendLine("    [Fact(Skip = \"GTEST_SKIP in upstream\")]");
            else
                sb.AppendLine("    [Fact]");
            sb.AppendLine($"    public void {ToCSharpMethodName(name)}()");
            sb.AppendLine("    {");
            // Body already has 4-space indentation, add 4 more
            foreach (var bodyLine in body.Split('\n'))
            {
                var trimmedLine = bodyLine.TrimEnd();
                if (!string.IsNullOrWhiteSpace(trimmedLine))
                    sb.AppendLine("    " + trimmedLine);
            }
            sb.AppendLine("    }");

            if (i < tests.Count - 1)
                sb.AppendLine();
        }

        sb.AppendLine("}");
        return sb.ToString();
    }
}
