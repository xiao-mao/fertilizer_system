using Microsoft.EntityFrameworkCore;
using FertilizerSales.API.Data;
using FertilizerSales.API.Models;
using FertilizerSales.API.Dtos;

namespace FertilizerSales.API.Services;

public interface IOrderService
{
    Task<OrderDto> CreateOrderAsync(CreateOrderDto dto, int userId);
    Task<OrderDto?> GetOrderByIdAsync(int id);
    Task<List<OrderDto>> GetOrdersAsync(int? customerId = null, int? salesPersonId = null, string? status = null);
    Task<OrderDto> ConfirmOrderAsync(int orderId);
    Task<OrderDto> DeliverOrderAsync(int orderId, List<int> batchIds);
    Task<OrderDto> ApplyPaymentToOrderAsync(int orderId, int paymentId, decimal amount);
}

public class OrderService : IOrderService
{
    private readonly AppDbContext _context;

    public OrderService(AppDbContext context)
    {
        _context = context;
    }

    public async Task<OrderDto> CreateOrderAsync(CreateOrderDto dto, int userId)
    {
        await using var transaction = await _context.Database.BeginTransactionAsync();
        try
        {
            // 验证客户
            var customer = await _context.Customers.FindAsync(dto.CustomerId)
                ?? throw new Exception("Customer not found");

            // 计算订单总额
            var skuIds = dto.Items.Select(i => i.ProductSkuId).ToList();
            var skus = await _context.ProductSkus
                .Where(s => skuIds.Contains(s.Id))
                .ToListAsync();

            if (skus.Count != dto.Items.Count)
                throw new Exception("Some product SKUs not found");

            var order = new Order
            {
                OrderNo = $"ORD{DateTime.UtcNow:yyyyMMddHHmmss}{new Random().Next(1000, 9999)}",
                CustomerId = dto.CustomerId,
                SalesPersonId = dto.SalesPersonId,
                OrderDate = DateTime.UtcNow,
                IsCreditSale = dto.IsCreditSale,
                DueDate = dto.DueDate,
                Remark = dto.Remark,
                OrderStatus = "Pending",
                PaymentStatus = "Unpaid"
            };

            foreach (var item in dto.Items)
            {
                var sku = skus.First(s => s.Id == item.ProductSkuId);
                var orderItem = new OrderItem
                {
                    ProductSkuId = item.ProductSkuId,
                    Quantity = item.Quantity,
                    UnitPrice = item.UnitPrice,
                    Subtotal = item.Quantity * item.UnitPrice
                };
                order.Items.Add(orderItem);
            }

            order.TotalAmount = order.Items.Sum(i => i.Subtotal);
            order.OutstandingAmount = order.TotalAmount;

            _context.Orders.Add(order);
            await _context.SaveChangesAsync();

            await transaction.CommitAsync();

            return await MapToOrderDtoAsync(order.Id);
        }
        catch
        {
            await transaction.RollbackAsync();
            throw;
        }
    }

    public async Task<OrderDto?> GetOrderByIdAsync(int id)
    {
        var order = await _context.Orders
            .Include(o => o.Customer)
            .Include(o => o.SalesPerson)
            .Include(o => o.Items).ThenInclude(i => i.ProductSku).ThenInclude(p => p.Product)
            .Include(o => o.OrderPayments).ThenInclude(op => op.Payment)
            .FirstOrDefaultAsync(o => o.Id == id);

        if (order == null) return null;

        return await MapToOrderDtoAsync(order.Id);
    }

    public async Task<List<OrderDto>> GetOrdersAsync(int? customerId = null, int? salesPersonId = null, string? status = null)
    {
        var query = _context.Orders.AsQueryable();

        if (customerId.HasValue)
            query = query.Where(o => o.CustomerId == customerId.Value);

        if (salesPersonId.HasValue)
            query = query.Where(o => o.SalesPersonId == salesPersonId.Value);

        if (!string.IsNullOrEmpty(status))
            query = query.Where(o => o.OrderStatus == status);

        var orders = await query
            .Include(o => o.Customer)
            .Include(o => o.SalesPerson)
            .Include(o => o.Items).ThenInclude(i => i.ProductSku).ThenInclude(p => p.Product)
            .OrderByDescending(o => o.CreatedAt)
            .ToListAsync();

        var dtos = new List<OrderDto>();
        foreach (var order in orders)
        {
            dtos.Add(await MapToOrderDtoAsync(order.Id));
        }
        return dtos;
    }

    public async Task<OrderDto> ConfirmOrderAsync(int orderId)
    {
        var order = await _context.Orders.FindAsync(orderId)
            ?? throw new Exception("Order not found");

        if (order.OrderStatus != "Pending")
            throw new Exception("Order cannot be confirmed");

        order.OrderStatus = "Confirmed";
        order.UpdatedAt = DateTime.UtcNow;

        await _context.SaveChangesAsync();

        return await MapToOrderDtoAsync(orderId);
    }

    public async Task<OrderDto> DeliverOrderAsync(int orderId, List<int> batchIds)
    {
        await using var transaction = await _context.Database.BeginTransactionAsync();
        try
        {
            var order = await _context.Orders
                .Include(o => o.Items)
                .FirstOrDefaultAsync(o => o.Id == orderId)
                ?? throw new Exception("Order not found");

            if (order.OrderStatus != "Confirmed")
                throw new Exception("Order must be confirmed before delivery");

            if (batchIds.Count != order.Items.Count)
                throw new Exception("Batch count must match item count");

            for (int i = 0; i < order.Items.Count; i++)
            {
                var item = order.Items[i];
                var batch = await _context.InventoryBatches.FindAsync(batchIds[i])
                    ?? throw new Exception($"Batch {batchIds[i]} not found");

                if (batch.CurrentQuantity < item.Quantity)
                    throw new Exception($"Insufficient stock in batch {batch.BatchNo}");

                // 扣减库存
                batch.CurrentQuantity -= item.Quantity;
                item.InventoryBatchId = batch.Id;

                // 记录库存交易
                var transactionRecord = new InventoryTransaction
                {
                    InventoryBatchId = batch.Id,
                    QuantityChange = -item.Quantity,
                    TransactionType = "Sale",
                    OrderId = orderId,
                    CreatedBy = 1, // TODO: Get from user context
                    Remark = $"Order {order.OrderNo}"
                };
                _context.InventoryTransactions.Add(transactionRecord);
            }

            order.OrderStatus = "Delivered";
            order.UpdatedAt = DateTime.UtcNow;

            await _context.SaveChangesAsync();
            await transaction.CommitAsync();

            return await MapToOrderDtoAsync(orderId);
        }
        catch
        {
            await transaction.RollbackAsync();
            throw;
        }
    }

    public async Task<OrderDto> ApplyPaymentToOrderAsync(int orderId, int paymentId, decimal amount)
    {
        await using var transaction = await _context.Database.BeginTransactionAsync();
        try
        {
            var order = await _context.Orders.FindAsync(orderId)
                ?? throw new Exception("Order not found");

            var payment = await _context.Payments.FindAsync(paymentId)
                ?? throw new Exception("Payment not found");

            if (order.OutstandingAmount <= 0)
                throw new Exception("Order already fully paid");

            if (amount > order.OutstandingAmount)
                amount = order.OutstandingAmount;

            // 检查支付剩余可用金额
            var appliedTotal = payment.OrderPayments.Sum(op => op.Amount);
            var remainingPayment = payment.Amount - appliedTotal;
            if (amount > remainingPayment)
                amount = remainingPayment;

            var orderPayment = new OrderPayment
            {
                OrderId = orderId,
                PaymentId = paymentId,
                Amount = amount
            };
            _context.OrderPayments.Add(orderPayment);

            order.PaidAmount += amount;
            order.OutstandingAmount -= amount;

            if (order.OutstandingAmount <= 0)
            {
                order.PaymentStatus = "Paid";
            }
            else if (order.PaidAmount > 0)
            {
                order.PaymentStatus = "PartiallyPaid";
            }

            // 更新客户欠款
            var customer = await _context.Customers.FindAsync(order.CustomerId)!;
            customer.OutstandingBalance -= amount;

            await _context.SaveChangesAsync();
            await transaction.CommitAsync();

            return await MapToOrderDtoAsync(orderId);
        }
        catch
        {
            await transaction.RollbackAsync();
            throw;
        }
    }

    private async Task<OrderDto> MapToOrderDtoAsync(int orderId)
    {
        var order = await _context.Orders
            .Include(o => o.Customer)
            .Include(o => o.SalesPerson)
            .Include(o => o.Items).ThenInclude(i => i.ProductSku).ThenInclude(p => p.Product)
            .Include(o => o.OrderPayments).ThenInclude(op => op.Payment)
            .FirstOrDefaultAsync(o => o.Id == orderId)
            ?? throw new Exception("Order not found");

        return new OrderDto
        {
            Id = order.Id,
            OrderNo = order.OrderNo,
            CustomerId = order.CustomerId,
            CustomerName = order.Customer.Name,
            SalesPersonId = order.SalesPersonId,
            SalesPersonName = order.SalesPerson?.Name,
            OrderDate = order.OrderDate,
            TotalAmount = order.TotalAmount,
            PaidAmount = order.PaidAmount,
            OutstandingAmount = order.OutstandingAmount,
            PaymentStatus = order.PaymentStatus,
            OrderStatus = order.OrderStatus,
            IsCreditSale = order.IsCreditSale,
            DueDate = order.DueDate,
            Remark = order.Remark,
            Items = order.Items.Select(i => new OrderItemDto
            {
                Id = i.Id,
                ProductSkuId = i.ProductSkuId,
                ProductSkuCode = i.ProductSku.SkuCode,
                ProductName = i.ProductSku.Product.Name,
                Specification = i.ProductSku.Specification,
                Quantity = i.Quantity,
                UnitPrice = i.UnitPrice,
                Subtotal = i.Subtotal,
                InventoryBatchId = i.InventoryBatchId,
                BatchNo = i.InventoryBatch?.BatchNo
            }).ToList()
        };
    }
}
