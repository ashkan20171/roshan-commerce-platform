using Roshan.Store.Api.Services;
using Xunit;

namespace Roshan.Store.Api.Tests;

public sealed class AiAgentRouterTests
{
    private readonly AiAgentRouter _router = new();

    [Theory]
    [InlineData("وضعیت سفارش من چیست؟", "orders")]
    [InlineData("کد رهگیری مرسوله را می‌خواهم", "orders")]
    [InlineData("برای خرید محصول مراقبت پوست پیشنهاد بده", "shopping")]
    [InlineData("قیمت این محصول چقدر است؟", "shopping")]
    [InlineData("قوانین مرجوعی چیست؟", "support")]
    public void Route_SelectsExpectedReadOnlyAgent(string message, string expected)
    {
        var route = _router.Route(message);
        Assert.Equal(expected, route.Name);
        Assert.DoesNotContain("payment.capture", route.AllowedTools);
        Assert.DoesNotContain("refund.execute", route.AllowedTools);
        Assert.DoesNotContain("order.cancel", route.AllowedTools);
    }
}
