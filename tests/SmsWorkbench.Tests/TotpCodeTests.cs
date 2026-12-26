namespace SmsWorkbench.Tests;

public sealed class TotpCodeTests
{
    // RFC 6238 Appendix B: ASCII secret "12345678901234567890"
    private const string RfcSecret = "GEZDGNBVGY3TQOJQGEZDGNBVGY3TQOJQ";

    [Theory]
    [InlineData(59L, "94287082")]
    [InlineData(1111111109L, "07081804")]
    [InlineData(1234567890L, "89005924")]
    [InlineData(2000000000L, "69279037")]
    public void MatchesRfc6238Sha1Vectors(long unixSeconds, string expected)
    {
        var at = DateTimeOffset.FromUnixTimeSeconds(unixSeconds);
        Assert.Equal(expected, TotpCode.Generate(RfcSecret, at, digits: 8));
    }

    [Fact]
    public void SixDigitCodeIsZeroPaddedAndMatchesRfcVector()
    {
        Assert.Equal("287082", TotpCode.Generate(RfcSecret, DateTimeOffset.FromUnixTimeSeconds(59)));
    }

    [Fact]
    public void Base32SecretFromRegistrationIsAccepted()
    {
        // 32-char Base32 secret like accounts.totp_secret (20 random bytes).
        string code = TotpCode.Generate("PYYPNVJB36LMTT43O4D3XHYANAPAQGKJ", DateTimeOffset.FromUnixTimeSeconds(1798290000));
        Assert.Equal(6, code.Length);
        Assert.True(code.All(char.IsDigit));
    }

    [Theory]
    [InlineData(0L, 30)]
    [InlineData(1L, 29)]
    [InlineData(29L, 1)]
    [InlineData(30L, 30)]
    [InlineData(59L, 1)]
    public void SecondsRemainingCountsDownToWindowBoundary(long unixSeconds, int expected)
        => Assert.Equal(expected, TotpCode.SecondsRemaining(DateTimeOffset.FromUnixTimeSeconds(unixSeconds)));
}
