using Microsoft.AspNetCore.Mvc;
using FertilizerSales.API.Dtos;
using FertilizerSales.API.Services;

namespace FertilizerSales.API.Controllers;

[ApiController]
[Route("api/[controller]")]
public class InventoryController : ControllerBase
{
    private readonly IInventoryService _inventoryService;

    public InventoryController(IInventoryService inventoryService)
    {
        _inventoryService = inventoryService;
    }

    [HttpGet("batches")]
    public async Task<ActionResult<List<InventoryBatchDto>>> GetBatches(
        [FromQuery] int? productSkuId,
        [FromQuery] bool? hasStock)
    {
        var batches = await _inventoryService.GetBatchesAsync(productSkuId, hasStock);
        return Ok(batches);
    }

    [HttpGet("batches/{id}")]
    public async Task<ActionResult<InventoryBatchDto>> GetBatch(int id)
    {
        var batch = await _inventoryService.GetBatchByIdAsync(id);
        if (batch == null)
            return NotFound();
        return Ok(batch);
    }

    [HttpPost("inbound")]
    public async Task<ActionResult<InventoryBatchDto>> CreateInbound([FromBody] CreateInventoryInboundDto dto)
    {
        try
        {
            // TODO: Get userId from authentication context
            var batch = await _inventoryService.CreateInboundAsync(dto, 1);
            return CreatedAtAction(nameof(GetBatch), new { id = batch.Id }, batch);
        }
        catch (Exception ex)
        {
            return BadRequest(new { message = ex.Message });
        }
    }

    [HttpGet("transactions")]
    public async Task<ActionResult<List<InventoryTransaction>>> GetTransactions(
        [FromQuery] int? batchId,
        [FromQuery] string? transactionType)
    {
        var transactions = await _inventoryService.GetTransactionsAsync(batchId, transactionType);
        return Ok(transactions);
    }
}
