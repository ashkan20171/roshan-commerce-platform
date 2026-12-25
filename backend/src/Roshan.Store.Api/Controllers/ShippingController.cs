using Microsoft.AspNetCore.Mvc;

namespace Roshan.Store.Api.Controllers;

[ApiController, Route("api/shipping")]
public sealed class ShippingController(IConfiguration configuration) : ControllerBase
{
    [HttpPost("quote")]
    public IActionResult Quote(ShippingQuoteRequest request)
    {
        if (request.Subtotal < 0) return BadRequest(new { message = "مبلغ سفارش معتبر نیست." });
        var freeThreshold = configuration.GetValue<decimal>("Shipping:FreeShippingThreshold", 1500000m);
        var standardFee = configuration.GetValue<decimal>("Shipping:StandardFee", 85000m);
        var fee = request.Subtotal >= freeThreshold ? 0m : standardFee;
        return Ok(new { method = "Standard", fee, freeShippingThreshold = freeThreshold,
            estimatedBusinessDays = configuration.GetValue<int>("Shipping:EstimatedBusinessDays", 3),
            message = fee == 0 ? "ارسال این سفارش رایگان است." : "هزینه ارسال برآوردی است و پیش از پرداخت نهایی نمایش داده می‌شود." });
    }
}
public sealed record ShippingQuoteRequest(decimal Subtotal);
