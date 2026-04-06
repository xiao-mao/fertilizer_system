namespace FertilizerSales.API.Dtos;

public class ProductDto
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string Code { get; set; } = string.Empty;
    public string? Description { get; set; }
    public int UnitId { get; set; }
    public string UnitName { get; set; } = string.Empty;
    public List<ProductSkuDto> Skus { get; set; } = new();
}

public class ProductSkuDto
{
    public int Id { get; set; }
    public int ProductId { get; set; }
    public string ProductName { get; set; } = string.Empty;
    public string SkuCode { get; set; } = string.Empty;
    public string Specification { get; set; } = string.Empty;
    public decimal Price { get; set; }
    public decimal Cost { get; set; }
    public int TotalStock { get; set; }
}

public class InventoryBatchDto
{
    public int Id { get; set; }
    public int ProductSkuId { get; set; }
    public string ProductSkuCode { get; set; } = string.Empty;
    public string BatchNo { get; set; } = string.Empty;
    public DateTime ProductionDate { get; set; }
    public DateTime? ExpiryDate { get; set; }
    public int InitialQuantity { get; set; }
    public int CurrentQuantity { get; set; }
    public string WarehouseLocation { get; set; } = string.Empty;
}

public class CustomerDto
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string ContactPerson { get; set; } = string.Empty;
    public string Phone { get; set; } = string.Empty;
    public string? Address { get; set; }
    public decimal CreditLimit { get; set; }
    public decimal OutstandingBalance { get; set; }
    public bool IsActive { get; set; }
    public decimal AvailableCredit => CreditLimit - OutstandingBalance;
}

public class SalesPersonDto
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string Phone { get; set; } = string.Empty;
    public string? Region { get; set; }
    public bool IsActive { get; set; }
}

public class OrderDto
{
    public int Id { get; set; }
    public string OrderNo { get; set; } = string.Empty;
    public int CustomerId { get; set; }
    public string CustomerName { get; set; } = string.Empty;
    public int? SalesPersonId { get; set; }
    public string? SalesPersonName { get; set; }
    public DateTime OrderDate { get; set; }
    public decimal TotalAmount { get; set; }
    public decimal PaidAmount { get; set; }
    public decimal OutstandingAmount { get; set; }
    public string PaymentStatus { get; set; } = string.Empty;
    public string OrderStatus { get; set; } = string.Empty;
    public bool IsCreditSale { get; set; }
    public DateTime? DueDate { get; set; }
    public string? Remark { get; set; }
    public List<OrderItemDto> Items { get; set; } = new();
}

public class OrderItemDto
{
    public int Id { get; set; }
    public int ProductSkuId { get; set; }
    public string ProductSkuCode { get; set; } = string.Empty;
    public string ProductName { get; set; } = string.Empty;
    public string Specification { get; set; } = string.Empty;
    public int Quantity { get; set; }
    public decimal UnitPrice { get; set; }
    public decimal Subtotal { get; set; }
    public int? InventoryBatchId { get; set; }
    public string? BatchNo { get; set; }
}

public class PaymentDto
{
    public int Id { get; set; }
    public string PaymentNo { get; set; } = string.Empty;
    public int CustomerId { get; set; }
    public string CustomerName { get; set; } = string.Empty;
    public decimal Amount { get; set; }
    public DateTime PaymentDate { get; set; }
    public string PaymentMethod { get; set; } = string.Empty;
    public string? ReferenceNo { get; set; }
    public string? Remark { get; set; }
    public List<OrderPaymentDto> OrderPayments { get; set; } = new();
}

public class OrderPaymentDto
{
    public int OrderId { get; set; }
    public string OrderNo { get; set; } = string.Empty;
    public decimal Amount { get; set; }
}

public class CreateOrderDto
{
    public int CustomerId { get; set; }
    public int? SalesPersonId { get; set; }
    public bool IsCreditSale { get; set; }
    public DateTime? DueDate { get; set; }
    public string? Remark { get; set; }
    public List<CreateOrderItemDto> Items { get; set; } = new();
}

public class CreateOrderItemDto
{
    public int ProductSkuId { get; set; }
    public int Quantity { get; set; }
    public decimal UnitPrice { get; set; }
}

public class CreatePaymentDto
{
    public int CustomerId { get; set; }
    public decimal Amount { get; set; }
    public DateTime PaymentDate { get; set; }
    public string PaymentMethod { get; set; } = "Cash";
    public string? ReferenceNo { get; set; }
    public string? Remark { get; set; }
    public List<PaymentAllocationDto> Allocations { get; set; } = new(); // 支持分配到多个订单
}

public class PaymentAllocationDto
{
    public int OrderId { get; set; }
    public decimal Amount { get; set; }
}

public class CreateCustomerDto
{
    public string Name { get; set; } = string.Empty;
    public string ContactPerson { get; set; } = string.Empty;
    public string Phone { get; set; } = string.Empty;
    public string? Address { get; set; }
    public decimal CreditLimit { get; set; }
}

public class UpdateCustomerDto
{
    public string? Name { get; set; }
    public string? ContactPerson { get; set; }
    public string? Phone { get; set; }
    public string? Address { get; set; }
    public decimal? CreditLimit { get; set; }
    public bool IsActive { get; set; } = true;
}

public class CreateProductDto
{
    public string Name { get; set; } = string.Empty;
    public string Code { get; set; } = string.Empty;
    public string? Description { get; set; }
    public int UnitId { get; set; }
    public List<CreateProductSkuDto> Skus { get; set; } = new();
}

public class CreateProductSkuDto
{
    public string SkuCode { get; set; } = string.Empty;
    public string Specification { get; set; } = string.Empty;
    public decimal Price { get; set; }
    public decimal Cost { get; set; }
}

public class UpdateProductDto
{
    public string? Name { get; set; }
    public string? Description { get; set; }
    public int? UnitId { get; set; }
}

public class UpdateProductSkuDto
{
    public string? Specification { get; set; }
    public decimal? Price { get; set; }
    public decimal? Cost { get; set; }
}

public class CreateInventoryInboundDto
{
    public int ProductSkuId { get; set; }
    public string BatchNo { get; set; } = string.Empty;
    public DateTime ProductionDate { get; set; }
    public DateTime? ExpiryDate { get; set; }
    public int Quantity { get; set; }
    public string WarehouseLocation { get; set; } = string.Empty;
    public decimal UnitCost { get; set; } // 入库成本
    public string? Remark { get; set; }
}

public class LoginDto
{
    public string Username { get; set; } = string.Empty;
    public string Password { get; set; } = string.Empty;
}

public class UserDto
{
    public int Id { get; set; }
    public string Username { get; set; } = string.Empty;
    public string Role { get; set; } = string.Empty;
    public int? SalesPersonId { get; set; }
}
