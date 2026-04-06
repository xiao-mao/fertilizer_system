using Microsoft.AspNetCore.Mvc;
using FertilizerSales.API.Dtos;
using FertilizerSales.API.Services;

namespace FertilizerSales.API.Controllers;

[ApiController]
[Route("api/[controller]")]
public class PaymentsController : ControllerBase
{
    private readonly IPaymentService _paymentService;

    public PaymentsController(IPaymentService paymentService)
    {
        _paymentService = paymentService;
    }

    [HttpGet]
    public async Task<ActionResult<List<PaymentDto>>> GetPayments([FromQuery] int? customerId)
    {
        var payments = await _paymentService.GetPaymentsAsync(customerId);
        return Ok(payments);
    }

    [HttpGet("{id}")]
    public async Task<ActionResult<PaymentDto>> GetPayment(int id)
    {
        var payment = await _paymentService.GetPaymentByIdAsync(id);
        if (payment == null)
            return NotFound();
        return Ok(payment);
    }

    [HttpPost]
    public async Task<ActionResult<PaymentDto>> CreatePayment([FromBody] CreatePaymentDto dto)
    {
        try
        {
            // TODO: Get userId from authentication context
            var payment = await _paymentService.CreatePaymentAsync(dto, 1);
            return CreatedAtAction(nameof(GetPayment), new { id = payment.Id }, payment);
        }
        catch (Exception ex)
        {
            return BadRequest(new { message = ex.Message });
        }
    }

    [HttpPost("{id}/allocate")]
    public async Task<ActionResult<PaymentDto>> AllocatePayment(int id, [FromBody] List<PaymentAllocationDto> allocations)
    {
        try
        {
            var payment = await _paymentService.AllocatePaymentAsync(id, allocations);
            return Ok(payment);
        }
        catch (Exception ex)
        {
            return BadRequest(new { message = ex.Message });
        }
    }
}
