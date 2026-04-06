using Microsoft.EntityFrameworkCore;
using FertilizerSales.API.Data;
using FertilizerSales.API.Models;
using FertilizerSales.API.Dtos;

namespace FertilizerSales.API.Services;

public interface IProductService
{
    Task<ProductDto> CreateProductAsync(CreateProductDto dto);
    Task<ProductDto?> GetProductByIdAsync(int id);
    Task<List<ProductDto>> GetProductsAsync(string? searchKeyword = null, int? unitId = null);
    Task<ProductDto> UpdateProductAsync(int id, UpdateProductDto dto);
    Task<ProductDto> DeleteProductAsync(int id);
    Task<ProductSkuDto> CreateProductSkuAsync(int productId, CreateProductSkuDto dto);
    Task<ProductSkuDto> UpdateProductSkuAsync(int skuId, UpdateProductSkuDto dto);
    Task<ProductSkuDto> DeleteProductSkuAsync(int skuId);
    Task<List<Unit>> GetUnitsAsync();
}

public class ProductService : IProductService
{
    private readonly AppDbContext _context;

    public ProductService(AppDbContext context)
    {
        _context = context;
    }

    public async Task<ProductDto> CreateProductAsync(CreateProductDto dto)
    {
        await using var transaction = await _context.Database.BeginTransactionAsync();
        try
        {
            // 检查产品编码是否已存在
            if (await _context.Products.AnyAsync(p => p.Code == dto.Code))
                throw new Exception("Product code already exists");

            var product = new Product
            {
                Name = dto.Name,
                Code = dto.Code,
                Description = dto.Description,
                UnitId = dto.UnitId
            };

            _context.Products.Add(product);
            await _context.SaveChangesAsync();

            // 创建 SKU
            foreach (var skuDto in dto.Skus)
            {
                if (await _context.ProductSkus.AnyAsync(s => s.SkuCode == skuDto.SkuCode))
                    throw new Exception($"SKU code {skuDto.SkuCode} already exists");

                var sku = new ProductSku
                {
                    ProductId = product.Id,
                    SkuCode = skuDto.SkuCode,
                    Specification = skuDto.Specification,
                    Price = skuDto.Price,
                    Cost = skuDto.Cost
                };
                _context.ProductSkus.Add(sku);
            }

            await _context.SaveChangesAsync();
            await transaction.CommitAsync();

            return await GetProductByIdAsync(product.Id) ?? throw new Exception("Failed to get created product");
        }
        catch
        {
            await transaction.RollbackAsync();
            throw;
        }
    }

    public async Task<ProductDto?> GetProductByIdAsync(int id)
    {
        var product = await _context.Products
            .Include(p => p.Unit)
            .Include(p => p.Skus)
            .FirstOrDefaultAsync(p => p.Id == id);

        if (product == null) return null;

        return await MapToProductDtoAsync(product);
    }

    public async Task<List<ProductDto>> GetProductsAsync(string? searchKeyword = null, int? unitId = null)
    {
        var query = _context.Products
            .Include(p => p.Unit)
            .Include(p => p.Skus)
            .AsQueryable();

        if (!string.IsNullOrEmpty(searchKeyword))
            query = query.Where(p => 
                p.Name.Contains(searchKeyword) || 
                p.Code.Contains(searchKeyword) ||
                p.Description != null && p.Description.Contains(searchKeyword));

        if (unitId.HasValue)
            query = query.Where(p => p.UnitId == unitId.Value);

        var products = await query
            .OrderByDescending(p => p.CreatedAt)
            .ToListAsync();

        var dtos = new List<ProductDto>();
        foreach (var product in products)
        {
            dtos.Add(await MapToProductDtoAsync(product));
        }
        return dtos;
    }

    public async Task<ProductDto> UpdateProductAsync(int id, UpdateProductDto dto)
    {
        var product = await _context.Products.FindAsync(id)
            ?? throw new Exception("Product not found");

        if (dto.Name != null) product.Name = dto.Name;
        if (dto.Description != null) product.Description = dto.Description;
        if (dto.UnitId.HasValue) product.UnitId = dto.UnitId.Value;
        
        product.UpdatedAt = DateTime.UtcNow;

        await _context.SaveChangesAsync();

        return await GetProductByIdAsync(product.Id) ?? throw new Exception("Failed to get updated product");
    }

    public async Task<ProductDto> DeleteProductAsync(int id)
    {
        var product = await _context.Products
            .Include(p => p.Skus)
            .ThenInclude(s => s.Batches)
            .FirstOrDefaultAsync(p => p.Id == id)
            ?? throw new Exception("Product not found");

        // 检查是否有库存批次
        var hasStock = product.Skus.Any(s => s.Batches.Any(b => b.CurrentQuantity > 0));
        if (hasStock)
            throw new Exception("Cannot delete product with existing stock");

        // 检查是否被订单使用
        var hasOrders = await _context.OrderItems
            .AnyAsync(oi => oi.ProductSku.ProductId == id);
        
        if (hasOrders)
            throw new Exception("Cannot delete product that has been used in orders");

        _context.Products.Remove(product);
        await _context.SaveChangesAsync();

        return MapToProductDto(product, new List<Unit>(), new List<ProductSku>());
    }

    public async Task<ProductSkuDto> CreateProductSkuAsync(int productId, CreateProductSkuDto dto)
    {
        var product = await _context.Products.FindAsync(productId)
            ?? throw new Exception("Product not found");

        if (await _context.ProductSkus.AnyAsync(s => s.SkuCode == dto.SkuCode))
            throw new Exception("SKU code already exists");

        var sku = new ProductSku
        {
            ProductId = productId,
            SkuCode = dto.SkuCode,
            Specification = dto.Specification,
            Price = dto.Price,
            Cost = dto.Cost
        };

        _context.ProductSkus.Add(sku);
        await _context.SaveChangesAsync();

        return await MapToProductSkuDtoAsync(sku.Id);
    }

    public async Task<ProductSkuDto> UpdateProductSkuAsync(int skuId, UpdateProductSkuDto dto)
    {
        var sku = await _context.ProductSkus.FindAsync(skuId)
            ?? throw new Exception("Product SKU not found");

        if (dto.Specification != null) sku.Specification = dto.Specification;
        if (dto.Price.HasValue) sku.Price = dto.Price.Value;
        if (dto.Cost.HasValue) sku.Cost = dto.Cost.Value;

        await _context.SaveChangesAsync();

        return await MapToProductSkuDtoAsync(sku.Id);
    }

    public async Task<ProductSkuDto> DeleteProductSkuAsync(int skuId)
    {
        var sku = await _context.ProductSkus
            .Include(s => s.Batches)
            .FirstOrDefaultAsync(s => s.Id == skuId)
            ?? throw new Exception("Product SKU not found");

        // 检查是否有库存
        var hasStock = sku.Batches.Any(b => b.CurrentQuantity > 0);
        if (hasStock)
            throw new Exception("Cannot delete SKU with existing stock");

        // 检查是否被订单使用
        var hasOrders = await _context.OrderItems.AnyAsync(oi => oi.ProductSkuId == skuId);
        if (hasOrders)
            throw new Exception("Cannot delete SKU that has been used in orders");

        _context.ProductSkus.Remove(sku);
        await _context.SaveChangesAsync();

        return await MapToProductSkuDtoAsync(skuId);
    }

    public async Task<List<Unit>> GetUnitsAsync()
    {
        return await _context.Units.OrderBy(u => u.Name).ToListAsync();
    }

    private async Task<ProductDto> MapToProductDtoAsync(Product product)
    {
        var units = await _context.Units.ToListAsync();
        var skus = await _context.ProductSkus
            .Where(s => s.ProductId == product.Id)
            .ToListAsync();

        return MapToProductDto(product, units, skus);
    }

    private ProductDto MapToProductDto(Product product, List<Unit> units, List<ProductSku> skus)
    {
        var unit = units.FirstOrDefault(u => u.Id == product.UnitId);
        
        return new ProductDto
        {
            Id = product.Id,
            Name = product.Name,
            Code = product.Code,
            Description = product.Description,
            UnitId = product.UnitId,
            UnitName = unit?.Name ?? string.Empty,
            Skus = skus.Select(s => new ProductSkuDto
            {
                Id = s.Id,
                ProductId = s.ProductId,
                ProductName = product.Name,
                SkuCode = s.SkuCode,
                Specification = s.Specification,
                Price = s.Price,
                Cost = s.Cost,
                TotalStock = 0 // Will be calculated separately
            }).ToList()
        };
    }

    private async Task<ProductSkuDto> MapToProductSkuDtoAsync(int skuId)
    {
        var sku = await _context.ProductSkus
            .Include(s => s.Product)
            .FirstOrDefaultAsync(s => s.Id == skuId)
            ?? throw new Exception("SKU not found");

        // 计算总库存
        var totalStock = await _context.InventoryBatches
            .Where(b => b.ProductSkuId == skuId)
            .SumAsync(b => b.CurrentQuantity);

        return new ProductSkuDto
        {
            Id = sku.Id,
            ProductId = sku.ProductId,
            ProductName = sku.Product.Name,
            SkuCode = sku.SkuCode,
            Specification = sku.Specification,
            Price = sku.Price,
            Cost = sku.Cost,
            TotalStock = totalStock
        };
    }
}
