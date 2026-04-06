using Microsoft.AspNetCore.Mvc;
using FertilizerSales.API.Dtos;
using FertilizerSales.API.Services;

namespace FertilizerSales.API.Controllers;

[ApiController]
[Route("api/[controller]")]
public class OrdersController : ControllerBase
{
    private readonly IOrderService _orderService;

    public OrdersController(IOrderService orderService)
    {
        _orderService = orderService;
    }

    [HttpGet]
    public async Task<ActionResult<List<OrderDto>>> GetOrders(
        [FromQuery] int? customerId,
        [FromQuery] int? salesPersonId,
        [FromQuery] string? status)
    {
        var orders = await _orderService.GetOrdersAsync(customerId, salesPersonId, status);
        return Ok(orders);
    }

    [HttpGet("{id}")]
    public async Task<ActionResult<OrderDto>> GetOrder(int id)
    {
        var order = await _orderService.GetOrderByIdAsync(id);
        if (order == null)
            return NotFound();
        return Ok(order);
    }

    [HttpPost]
    public async Task<ActionResult<OrderDto>> CreateOrder([FromBody] CreateOrderDto dto)
    {
        try
        {
            // TODO: Get userId from authentication context
            var order = await _orderService.CreateOrderAsync(dto, 1);
            return CreatedAtAction(nameof(GetOrder), new { id = order.Id }, order);
        }
        catch (Exception ex)
        {
            return BadRequest(new { message = ex.Message });
        }
    }

    [HttpPost("{id}/confirm")]
    public async Task<ActionResult<OrderDto>> ConfirmOrder(int id)
    {
        try
        {
            var order = await _orderService.ConfirmOrderAsync(id);
            return Ok(order);
        }
        catch (Exception ex)
        {
            return BadRequest(new { message = ex.Message });
        }
    }

    [HttpPost("{id}/deliver")]
    public async Task<ActionResult<OrderDto>> DeliverOrder(int id, [FromBody] List<int> batchIds)
    {
        try
        {
            var order = await _orderService.DeliverOrderAsync(id, batchIds);
            return Ok(order);
        }
        catch (Exception ex)
        {
            return BadRequest(new { message = ex.Message });
        }
    }

    [HttpPost("{orderId}/payments/{paymentId}")]
    public async Task<ActionResult<OrderDto>> ApplyPayment(int orderId, int paymentId, [FromBody] decimal amount)
    {
        try
        {
            var order = await _orderService.ApplyPaymentToOrderAsync(orderId, paymentId, amount);
            return Ok(order);
        }
        catch (Exception ex)
        {
            return BadRequest(new { message = ex.Message });
        }
    }
}
