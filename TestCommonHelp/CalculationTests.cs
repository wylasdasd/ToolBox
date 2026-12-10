using System.Numerics;
using AIRouter.Tools.Ai;
using AIRouter.Tools.Coding;
using CommonHelp;

namespace TestCommonHelp;

public class CalculationTests
{
    [Fact]
    public void RadixHelp_ConvertFrom_ProducesAllProgrammerBases()
    {
        var result = RadixHelp.ConvertFrom("1010", 2);

        Assert.True(result.IsSuccess);
        Assert.Equal("10", result.Value!.ValuesByRadix[10]);
        Assert.Equal("A", result.Value.ValuesByRadix[16]);
        Assert.Equal("12", result.Value.ValuesByRadix[8]);
    }

    [Fact]
    public void RadixHelp_ParseFormat_RoundTripForWideValues()
    {
        var value = BigInteger.Parse("123456789012345678901234567890");

        Assert.Equal(value, RadixHelp.Parse(RadixHelp.Format(value, 64), 64));
        Assert.Equal(value, RadixHelp.Parse(RadixHelp.Format(value, 128), 128));
        Assert.Equal("0", RadixHelp.Format(BigInteger.Zero, 16));
    }

    [Fact]
    public void RadixHelp_RejectsInvalidDigitsAndNegativeValues()
    {
        Assert.False(RadixHelp.ConvertFrom("2", 2).IsSuccess);
        Assert.False(RadixHelp.ConvertFrom("-1", 10).IsSuccess);
        Assert.Throws<ArgumentOutOfRangeException>(() => RadixHelp.GetDigitAlphabet(1));
    }

    [Fact]
    public void BitwiseHelp_Compute_HandlesBasicOperationsAt8Bits()
    {
        Assert.Equal(48, BitwiseHelp.Compute("AND", 0xF0, 0x3C, 0, 8, false, 0, false).Value!.Result);
        Assert.Equal(252, BitwiseHelp.Compute("OR", 0xF0, 0x3C, 0, 8, false, 0, false).Value!.Result);
        Assert.Equal(204, BitwiseHelp.Compute("XOR", 0xF0, 0x3C, 0, 8, false, 0, false).Value!.Result);
        Assert.Equal(240, BitwiseHelp.Compute("NOT", 0x0F, 0, 0, 8, false, 0, false).Value!.Result);
        Assert.Equal(0x80, BitwiseHelp.Compute("SHL", 1, 0, 7, 8, false, 0, false).Value!.Result);
        Assert.True(BitwiseHelp.IsShiftOp("SHR_A"));
        Assert.Equal(-1L, BitwiseHelp.GetMask(64));
    }

    [Fact]
    public void BitwiseHelp_Formatting_IsMaskedAndPadded()
    {
        Assert.Equal("F", BitwiseHelp.FormatHex(0x0F, 8));
        Assert.StartsWith("0000", BitwiseHelp.FormatBinary(1, 8), StringComparison.Ordinal);
        Assert.Equal(-1L, BitwiseHelp.NormalizeResult(0xFF, 8, true));
    }

    [Fact]
    public void ColorConvertHelp_FromHex_ParsesRgbAndRgba()
    {
        var red = ColorConvertHelp.FromHex(ColorConvertHelp.NormalizeHexDigits("#ff0000"));
        Assert.True(red.IsSuccess);
        Assert.Equal(255, red.Value!.R);
        Assert.Equal(0, red.Value.G);
        Assert.Equal(0, red.Value.B);
        Assert.Equal(255, red.Value.A);
        Assert.Equal("#FF0000", red.Value.HexDisplay);
        Assert.Equal(100, red.Value.S);
        Assert.Equal(50, red.Value.L);

        var semi = ColorConvertHelp.FromHex("FF000080");
        Assert.True(semi.IsSuccess);
        Assert.Equal(128, semi.Value!.A);
        Assert.Equal("#FF000080", semi.Value.HexDisplay);
        Assert.False(ColorConvertHelp.FromHex("FFF").IsSuccess);
    }

    [Fact]
    public void TimestampConvertHelp_ParseUnix_AndTokenDetection()
    {
        var bySeconds = TimestampConvertHelp.ParseUnix("1700000000", null);
        var byMillis = TimestampConvertHelp.ParseUnix(null, "1700000000000");

        Assert.True(bySeconds.IsSuccess);
        Assert.True(byMillis.IsSuccess);
        Assert.Equal(bySeconds.Value!.ToUnixTimeSeconds(), byMillis.Value!.ToUnixTimeSeconds());
        Assert.False(TimestampConvertHelp.ParseUnix("", null).IsSuccess);
        Assert.True(TimestampConvertHelp.TryParseUnixToken("1700000000000", out var parsed));
        Assert.Equal(bySeconds.Value, parsed);
    }

    [Fact]
    public void ScheduleTimingHelp_IntervalAndInvalidCron()
    {
        var now = DateTimeOffset.UtcNow;
        var next = ScheduleTimingHelp.ComputeNextInterval(now, 60);

        Assert.Equal(now.AddSeconds(60), next);
        Assert.Null(ScheduleTimingHelp.TryComputeNextCron(now, "not a cron", "Local"));
        Assert.Equal(
            now.AddSeconds(30),
            ScheduleTimingHelp.TryComputeInitialNextRun(ScheduleKind.Interval, 30, null, null, now));
    }

    [Fact]
    public void IpCalculatorHelp_CalculatesSubnetRanges()
    {
        var lan = IpCalculatorHelp.Calculate("192.168.1.10/24");
        Assert.True(lan.IsSuccess);
        Assert.Equal("192.168.1.0", lan.Value!.NetworkAddress);
        Assert.Equal("192.168.1.255", lan.Value.BroadcastAddress);
        Assert.Equal("254", lan.Value.HostCount);
        Assert.Equal("/24", lan.Value.Cidr);

        var single = IpCalculatorHelp.Calculate("10.0.0.1");
        Assert.True(single.IsSuccess);
        Assert.Equal("1（单主机）", single.Value!.HostCount);
        Assert.False(IpCalculatorHelp.Calculate("1.2.3.4/33").IsSuccess);
    }

    [Fact]
    public void VectorSimilarity_CosineAndTopK()
    {
        float[] a = [1, 0, 0];
        float[] b = [0, 1, 0];

        Assert.Equal(0f, VectorSimilarity.CosineSimilarity(a, b));
        Assert.Equal(1f, VectorSimilarity.CosineSimilarity(a, a));

        float[][] vectors = [[1, 0], [0.9f, 0.1f], [0, 1]];
        var top = VectorSimilarity.TopKIndices(vectors, [1, 0], 2);

        Assert.Equal([0, 1], top);
    }

    [Fact]
    public void ContextTokenEstimate_CountsTextAndImages()
    {
        Assert.Equal(0, ContextTokenEstimate.EstimateText(""));
        Assert.True(ContextTokenEstimate.EstimateText("这是一段中文文本") > 0);
        Assert.Equal(ContextTokenEstimate.TokensPerImage * 2, ContextTokenEstimate.EstimateImages(2));
    }
}
