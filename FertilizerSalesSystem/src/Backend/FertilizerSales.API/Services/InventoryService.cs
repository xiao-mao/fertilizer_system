using Microsoft.EntityFrameworkCore;
using FertilizerSales.API.Data;
using FertilizerSales.API.Models;
using FertilizerSales.API.Dtos;

namespace FertilizerSales.API.Services;

public interface IInventoryService
{
    Task<InventoryBatchDto> CreateInboundAsync(CreateInventoryInboundDto dto, int userId);
    Task<InventoryBatchDto?> GetBatchByIdAsync(int id);
    Task<List<InventoryBatchDto>> GetBatchesAsync(int? productSkuId = null, bool? hasStock = null);
    Task<List<InventoryTransaction>> GetTransactionsAsync(int? batchId = null, string? transactionType = null);
}

public class InventoryService : IInventoryService
{
    private readonly AppDbContext _context;

    public InventoryService(AppDbContext context)
    {
        _context = context;
    }

    public async Task<InventoryBatchDto> CreateInboundAsync(CreateInventoryInboundDto dto, int userId)
    {
        await using var transaction = await _context.Database.BeginTransactionAsync();
        try
        {
            // 验证 SKU
            var sku = await _context.ProductSkus
                .Include(s => s.Product)
                .FirstOrDefaultAsync(s => s.Id == dto.ProductSkuId)
                ?? throw new Exception("Product SKU not found");

            // 检查批次号是否已存在
            if (await _context.InventoryBatches.AnyAsync(b => b.BatchNo == dto.BatchNo))
                throw new Exception("Batch number already exists");

            // 创建库存批次
            var batch = new InventoryBatch
            {
                ProductSkuId = dto.ProductSkuId,
                BatchNo = dto.BatchNo,
                ProductionDate = dto.ProductionDate,
                ExpiryDate = dto.ExpiryDate,
                InitialQuantity = dto.Quantity,
                CurrentQuantity = dto.Quantity,
                WarehouseLocation = dto.WarehouseLocation
            };

            _context.InventoryBatches.Add(batch);
            await _context.SaveChangesAsync();

            // 记录入库交易
            var txRecord = new InventoryTransaction
            {
                InventoryBatchId = batch.Id,
                QuantityChange = dto.Quantity,
                TransactionType = "Purchase",
                CreatedBy = userId,
                Remark = dto.Remark ?? $"入库：{sku.Product.Name} - {sku.SkuCode}"
            };
            _context.InventoryTransactions.Add(txRecord);

            // 更新 SKU 成本（可选：加权平均）
            sku.Cost = dto.UnitCost;

            await _context.SaveChangesAsync();
            await transaction.CommitAsync();

            return MapToInventoryBatchDto(batch, sku);
        }
        catch
        {
            await transaction.RollbackAsync();
            throw;
        }
    }

    public async Task<InventoryBatchDto?> GetBatchByIdAsync(int id)
    {
        var batch = await _context.InventoryBatches
            .Include(b => b.ProductSku)
            .ThenInclude(s => s.Product)
            .FirstOrDefaultAsync(b => b.Id == id);

        if (batch == null) return null;

        return MapToInventoryBatchDto(batch, batch.ProductSku);
    }

    public async Task<List<InventoryBatchDto>> GetBatchesAsync(int? productSkuId = null, bool? hasStock = null)
    {
        var query = _context.InventoryBatches
            .Include(b => b.ProductSku)
            .ThenInclude(s => s.Product)
            .AsQueryable();

        if (productSkuId.HasValue)
            query = query.Where(b => b.ProductSkuId == productSkuId.Value);

        if (hasStock.HasValue)
            query = query.Where(b => hasStock.Value ? b.CurrentQuantity > 0 : b.CurrentQuantity <= 0);

        var batches = await query
            .OrderByDescending(b => b.CreatedAt)
            .ToListAsync();

        return batches.Select(b => MapToInventoryBatchDto(b, b.ProductSku)).ToList();
    }

    public async Task<List<InventoryTransaction>> GetTransactionsAsync(int? batchId = null, string? transactionType = null)
    {
        var query = _context.InventoryTransactions
            .Include(t => t.InventoryBatch)
            .ThenInclude(b => b.ProductSku)
            .ThenInclude(s => s.Product)
            .Include(t => t.Order)
            .AsQueryable();

        if (batchId.HasValue)
            query = query.Where(t => t.InventoryBatchId == batchId.Value);

        if (!string.IsNullOrEmpty(transactionType))
            query = query.Where(t => t.TransactionType == transactionType);

        return await query
            .OrderByDescending(t => t.CreatedAt)
            .ToListAsync();
    }

    private InventoryBatchDto MapToInventoryBatchDto(InventoryBatch batch, ProductSku sku)
    {
        return new InventoryBatchDto
        {
            Id = batch.Id,
            ProductSkuId = batch.ProductSkuId,
            ProductSkuCode = sku.SkuCode,
            BatchNo = batch.BatchNo,
            ProductionDate = batch.ProductionDate,
            ExpiryDate = batch.ExpiryDate,
            InitialQuantity = batch.InitialQuantity,
            CurrentQuantity = batch.CurrentQuantity,
            WarehouseLocation = batch.WarehouseLocation
        };
    }
}
