using MerajAndisheh.Core.Services;
using Xunit;

namespace MerajAndisheh.Tests;

public class BotUserAgentRulesTests
{
    [Theory]
    [InlineData("Mozilla/5.0 (compatible; Googlebot/2.1; +http://www.google.com/bot.html)")]
    [InlineData("Mozilla/5.0 (compatible; bingbot/2.0)")]
    [InlineData("facebookexternalhit/1.1")]
    [InlineData("curl/8.4.0")]
    [InlineData("python-requests/2.31")]
    [InlineData("Mozilla/5.0 HeadlessChrome/120.0")]
    [InlineData("")]
    [InlineData(null)]
    public void KnownBotsAndEmptyAgents_AreBots(string? userAgent) => Assert.True(BotUserAgentRules.IsBot(userAgent));

    [Theory]
    [InlineData("Mozilla/5.0 (Windows NT 10.0; Win64; x64) AppleWebKit/537.36 (KHTML, like Gecko) Chrome/120.0.0.0 Safari/537.36")]
    [InlineData("Mozilla/5.0 (iPhone; CPU iPhone OS 17_0 like Mac OS X) AppleWebKit/605.1.15 (KHTML, like Gecko) Version/17.0 Mobile/15E148 Safari/604.1")]
    [InlineData("Mozilla/5.0 (Android 14; Mobile; rv:121.0) Gecko/121.0 Firefox/121.0")]
    public void NormalBrowsers_AreNotBots(string userAgent) => Assert.False(BotUserAgentRules.IsBot(userAgent));
}
