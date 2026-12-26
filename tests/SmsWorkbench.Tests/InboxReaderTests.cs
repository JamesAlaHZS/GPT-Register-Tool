namespace SmsWorkbench.Tests;

public sealed class InboxReaderTests
{
    [Fact]
    public void LatestCodeMessagePicksNewestMessageWithBodyFallback()
    {
        var items = new List<MailItem>
        {
            new() { Subject = "newsletter", Body = "no digits here", VerificationCode = "" },
            new() { Subject = "你的临时 ChatGPT 登录代码", Body = "输入此临时验证码以继续：\n\n630244\n\n...", VerificationCode = "" },
            new() { Subject = "older", Body = "555170", VerificationCode = "" },
        };
        MailItem? picked = InboxReader.LatestCodeMessage(items);
        Assert.NotNull(picked);
        Assert.Equal("630244", picked!.VerificationCode);
        Assert.Equal("你的临时 ChatGPT 登录代码", picked.Subject);
    }

    [Fact]
    public void LatestCodeMessageReturnsNullWhenNoMessageHasCode()
    {
        var items = new List<MailItem> { new() { Subject = "hello", Body = "nothing" } };
        Assert.Null(InboxReader.LatestCodeMessage(items));
        Assert.Null(InboxReader.LatestCodeMessage(null));
    }
}
