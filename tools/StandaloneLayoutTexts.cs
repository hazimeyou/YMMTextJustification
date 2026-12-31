// The standalone layout probes compile the algorithm without the YMM plugin API.
// Keep their original diagnostics. StateTests exercises the actual plugin resources.
namespace YMMTextJustification;

public static class Texts
{
    public static string ModeNormal => "通常配置";
    public static string ModeLongestLine => "最長行に合わせる";
    public static string ModeFixedWidth => "指定幅に合わせる";
    public static string ModeFirstLine => "先頭行に合わせる";
    public static string ModeAnchor => "基準文字に合わせる";
    public static string MatchKindExact => "完全一致";
    public static string MatchKindContains => "指定文字列を含む";
    public static string MatchKindStartsWith => "指定文字列で始まる";
    public static string WrapBasisNone => "折り返さない";
    public static string WrapBasisLongestLine => "最長行";
    public static string WrapBasisShortestLine => "最短行";
    public static string WrapBasisFixedWidth => "指定幅";
    public static string InvalidWrapWidth => "折り返し幅または余白が無効です。";
    public static string MissingMarkerSettings => "Anchor mode requires marker settings";
    public static string InvalidModeOrSpacing => "Invalid mode or spacing limit";
    public static string InvalidFixedWidth => "Invalid fixed width";
    public static string InvalidClusters => "Invalid measured clusters";
    public static string SplitTextElement => "Cluster splits a text element";
    public static string LineWidthOverflow => "Measured line width exceeds the supported numeric range";
}
