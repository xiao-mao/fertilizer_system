namespace FertilizerSales.API.Models;

public class Product
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string Code { get; set; } = string.Empty;
    public string? Description { get; set; }
    public int UnitId { get; set; }
    public Unit Unit { get; set; } = null!;
    public List<ProductSku> Skus { get; set; } = new();
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime? UpdatedAt { get; set; }
}

public class Unit
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string Symbol { get; set; } = string.Empty;
    public List<Product> Products { get; set; } = new();
}

public class ProductSku
{
    public int Id { get; set; }
    public int ProductId { get; set; }
    public Product Product { get; set; } = null!;
    public string SkuCode { get; set; } = string.Empty;
    public string Specification { get; set; } = string.Empty; // 规格，如：50kg/袋
    public decimal Price { get; set; }
    public decimal Cost { get; set; }
    public List<InventoryBatch> Batches { get; set; } = new();
    public List<OrderItem> OrderItems { get; set; } = new();
}

public class InventoryBatch
{
    public int Id { get; set; }
    public int ProductSkuId { get; set; }
    public ProductSku ProductSku { get; set; } = null!;
    public string BatchNo { get; set; } = string.Empty;
    public DateTime ProductionDate { get; set; }
    public DateTime? ExpiryDate { get; set; }
    public int InitialQuantity { get; set; }
    public int CurrentQuantity { get; set; }
    public string WarehouseLocation { get; set; } = string.Empty;
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public List<InventoryTransaction> Transactions { get; set; } = new();
}

public class InventoryTransaction
{
    public int Id { get; set; }
    public int InventoryBatchId { get; set; }
    public InventoryBatch InventoryBatch { get; set; } = null!;
    public int QuantityChange { get; set; } // 正数表示入库，负数表示出库
    public string TransactionType { get; set; } = string.Empty; // Purchase, Sale, Return, Adjustment
    public int? OrderId { get; set; }
    public Order? Order { get; set; }
    public string? Remark { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public int CreatedBy { get; set; }
}

public class Customer
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string ContactPerson { get; set; } = string.Empty;
    public string Phone { get; set; } = string.Empty;
    public string? Address { get; set; }
    public decimal CreditLimit { get; set; } // 赊销额度
    public decimal OutstandingBalance { get; set; } // 当前欠款
    public bool IsActive { get; set; } = true;
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public List<Order> Orders { get; set; } = new();
    public List<Payment> Payments { get; set; } = new();
}

public class SalesPerson
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string Phone { get; set; } = string.Empty;
    public string? Region { get; set; }
    public bool IsActive { get; set; } = true;
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public List<Order> Orders { get; set; } = new();
}

public class Order
{
    public int Id { get; set; }
    public string OrderNo { get; set; } = string.Empty;
    public int CustomerId { get; set; }
    public Customer Customer { get; set; } = null!;
    public int? SalesPersonId { get; set; }
    public SalesPerson? SalesPerson { get; set; }
    public DateTime OrderDate { get; set; }
    public decimal TotalAmount { get; set; }
    public decimal PaidAmount { get; set; }
    public decimal OutstandingAmount { get; set; }
    public string PaymentStatus { get; set; } = "Unpaid"; // Unpaid, PartiallyPaid, Paid
    public string OrderStatus { get; set; } = "Pending"; // Pending, Confirmed, Delivered, Completed, Cancelled
    public bool IsCreditSale { get; set; } // 是否赊销
    public DateTime? DueDate { get; set; } // 赊销到期日
    public string? Remark { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime? UpdatedAt { get; set; }
    public List<OrderItem> Items { get; set; } = new();
    public List<OrderPayment> OrderPayments { get; set; } = new();
}

public class OrderItem
{
    public int Id { get; set; }
    public int OrderId { get; set; }
    public Order Order { get; set; } = null!;
    public int ProductSkuId { get; set; }
    public ProductSku ProductSku { get; set; } = null!;
    public int Quantity { get; set; }
    public decimal UnitPrice { get; set; }
    public decimal Subtotal { get; set; }
    public int? InventoryBatchId { get; set; } // 发货时关联批次
    public InventoryBatch? InventoryBatch { get; set; }
}

public class Payment
{
    public int Id { get; set; }
    public string PaymentNo { get; set; } = string.Empty;
    public int CustomerId { get; set; }
    public Customer Customer { get; set; } = null!;
    public decimal Amount { get; set; }
    public DateTime PaymentDate { get; set; }
    public string PaymentMethod { get; set; } = "Cash"; // Cash, BankTransfer, WeChat, Alipay
    public string? ReferenceNo { get; set; } // 银行流水号等
    public string? Remark { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public int CreatedBy { get; set; }
    public List<OrderPayment> OrderPayments { get; set; } = new();
}

public class OrderPayment
{
    public int Id { get; set; }
    public int OrderId { get; set; }
    public Order Order { get; set; } = null!;
    public int PaymentId { get; set; }
    public Payment Payment { get; set; } = null!;
    public decimal Amount { get; set; } // 该笔支付用于此订单的金额
    public DateTime AppliedAt { get; set; } = DateTime.UtcNow;
}

public class User
{
    public int Id { get; set; }
    public string Username { get; set; } = string.Empty;
    public string PasswordHash { get; set; } = string.Empty;
    public string Role { get; set; } = "User"; // Admin, SalesPerson
    public int? SalesPersonId { get; set; }
    public bool IsActive { get; set; } = true;
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}
