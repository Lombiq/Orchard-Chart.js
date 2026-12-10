using System;
using System.Text.Json.Serialization;

namespace Lombiq.ChartJs.Models;

public class DataLabelAlignmentConfiguration
{
    [JsonIgnore]
    public DataLabelAlignment Align { get; set; }

    [JsonInclude]
    [JsonPropertyName("align")]
    internal string AlignText
    {
        get => GetAlignment(Align);
        set => Align = SetAlignment(value);
    }

    [JsonIgnore]
    public DataLabelAlignment Anchor { get; set; }

    [JsonInclude]
    [JsonPropertyName("anchor")]
    internal string AnchorText
    {
        get => GetAlignment(Anchor);
        set => Anchor = SetAlignment(value);
    }

    [JsonPropertyName("offset")]
    public double Offset { get; set; }

    [JsonPropertyName("font")]
    public FontStyle? Font { get; set; }

    private static string GetAlignment(DataLabelAlignment value) =>
        value switch
        {
            DataLabelAlignment.Center => "center",
            DataLabelAlignment.Start => "start",
            DataLabelAlignment.End => "end",
            _ => throw new ArgumentOutOfRangeException(nameof(value), value, message: null),
        };

    private static DataLabelAlignment SetAlignment(string value) =>
        value switch
        {
            "center" => DataLabelAlignment.Center,
            "start" => DataLabelAlignment.Start,
            "end" => DataLabelAlignment.End,
            _ => throw new ArgumentOutOfRangeException(nameof(value), value, message: null),
        };

    public class FontStyle
    {
        [JsonPropertyName("size")]
        public double Size { get; set; }

        [JsonIgnore]
        public bool IsBold { get; set; }

        [JsonInclude]
        [JsonPropertyName("weight")]
        internal string Weight
        {
            get => IsBold ? "bold" : "normal";
            set => IsBold = value.EqualsOrdinalIgnoreCase("bold");
        }
    }
}
