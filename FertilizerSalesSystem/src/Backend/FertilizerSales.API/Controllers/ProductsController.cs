using Microsoft.AspNetCore.Mvc;
using FertilizerSales.API.Dtos;
using FertilizerSales.API.Services;

namespace FertilizerSales.API.Controllers;

[ApiController]
[Route("api/[controller]")]
public class ProductsController : ControllerBase
{
    private readonly IProductService _productService;

    public ProductsController(IProductService productService)
    {
        _productService = productService;
    }

    [HttpGet]
    public async Task<ActionResult<List<ProductDto>>> GetProducts(
        [FromQuery] string? searchKeyword,
        [FromQuery] int? unitId)
    {
        var products = await _productService.GetProductsAsync(searchKeyword, unitId);
        return Ok(products);
    }

    [HttpGet("{id}")]
    public async Task<ActionResult<ProductDto>> GetProduct(int id)
    {
        var product = await _productService.GetProductByIdAsync(id);
        if (product == null)
            return NotFound();
        return Ok(product);
    }

    [HttpPost]
    public async Task<ActionResult<ProductDto>> CreateProduct([FromBody] CreateProductDto dto)
    {
        try
        {
            var product = await _productService.CreateProductAsync(dto);
            return CreatedAtAction(nameof(GetProduct), new { id = product.Id }, product);
        }
        catch (Exception ex)
        {
            return BadRequest(new { message = ex.Message });
        }
    }

    [HttpPut("{id}")]
    public async Task<ActionResult<ProductDto>> UpdateProduct(int id, [FromBody] UpdateProductDto dto)
    {
        try
        {
            var product = await _productService.UpdateProductAsync(id, dto);
            return Ok(product);
        }
        catch (Exception ex)
        {
            return BadRequest(new { message = ex.Message });
        }
    }

    [HttpDelete("{id}")]
    public async Task<ActionResult<ProductDto>> DeleteProduct(int id)
    {
        try
        {
            var product = await _productService.DeleteProductAsync(id);
            return Ok(product);
        }
        catch (Exception ex)
        {
            return BadRequest(new { message = ex.Message });
        }
    }

    [HttpPost("{productId}/skus")]
    public async Task<ActionResult<ProductSkuDto>> CreateProductSku(int productId, [FromBody] CreateProductSkuDto dto)
    {
        try
        {
            var sku = await _productService.CreateProductSkuAsync(productId, dto);
            return CreatedAtAction(nameof(GetProduct), new { id = productId }, sku);
        }
        catch (Exception ex)
        {
            return BadRequest(new { message = ex.Message });
        }
    }

    [HttpPut("skus/{skuId}")]
    public async Task<ActionResult<ProductSkuDto>> UpdateProductSku(int skuId, [FromBody] UpdateProductSkuDto dto)
    {
        try
        {
            var sku = await _productService.UpdateProductSkuAsync(skuId, dto);
            return Ok(sku);
        }
        catch (Exception ex)
        {
            return BadRequest(new { message = ex.Message });
        }
    }

    [HttpDelete("skus/{skuId}")]
    public async Task<ActionResult<ProductSkuDto>> DeleteProductSku(int skuId)
    {
        try
        {
            var sku = await _productService.DeleteProductSkuAsync(skuId);
            return Ok(sku);
        }
        catch (Exception ex)
        {
            return BadRequest(new { message = ex.Message });
        }
    }

    [HttpGet("units")]
    public async Task<ActionResult<List<Unit>>> GetUnits()
    {
        var units = await _productService.GetUnitsAsync();
        return Ok(units);
    }
}
