using Microsoft.EntityFrameworkCore;
using FertilizerSales.API.Data;
using FertilizerSales.API.Models;
using FertilizerSales.API.Dtos;

namespace FertilizerSales.API.Services;

public interface IPaymentService
{
    Task<PaymentDto> CreatePaymentAsync(CreatePaymentDto dto, int userId);
    Task<PaymentDto?> GetPaymentByIdAsync(int id);
    Task<List<PaymentDto>> GetPaymentsAsync(int? customerId = null);
    Task<PaymentDto> AllocatePaymentAsync(int paymentId, List<PaymentAllocationDto> allocations);
}

public class PaymentService : IPaymentService
{
    private readonly AppDbContext _context;

    public PaymentService(AppDbContext context)
    {
        _context = context;
    }

    public async Task<PaymentDto> CreatePaymentAsync(CreatePaymentDto dto, int userId)
    {
        await using var transaction = await _context.Database.BeginTransactionAsync();
        try
        {
            var customer = await _context.Customers.FindAsync(dto.CustomerId)
                ?? throw new Exception("Customer not found");

            var payment = new Payment
            {
                PaymentNo = $"PAY{DateTime.UtcNow:yyyyMMddHHmmss}{new Random().Next(1000, 9999)}",
                CustomerId = dto.CustomerId,
                Amount = dto.Amount,
                PaymentDate = dto.PaymentDate,
                PaymentMethod = dto.PaymentMethod,
                ReferenceNo = dto.ReferenceNo,
                Remark = dto.Remark,
                CreatedBy = userId
            };

            _context.Payments.Add(payment);
            await _context.SaveChangesAsync();

            // 如果有分配信息，立即分配
            if (dto.Allocations.Any())
            {
                await AllocatePaymentInternalAsync(payment.Id, dto.Allocations);
            }

            await transaction.CommitAsync();

            return await MapToPaymentDtoAsync(payment.Id);
        }
        catch
        {
            await transaction.RollbackAsync();
            throw;
        }
    }

    public async Task<PaymentDto?> GetPaymentByIdAsync(int id)
    {
        var payment = await _context.Payments
            .Include(p => p.Customer)
            .Include(p => p.OrderPayments).ThenInclude(op => op.Order)
            .FirstOrDefaultAsync(p => p.Id == id);

        if (payment == null) return null;

        return await MapToPaymentDtoAsync(id);
    }

    public async Task<List<PaymentDto>> GetPaymentsAsync(int? customerId = null)
    {
        var query = _context.Payments.AsQueryable();

        if (customerId.HasValue)
            query = query.Where(p => p.CustomerId == customerId.Value);

        var payments = await query
            .Include(p => p.Customer)
            .Include(p => p.OrderPayments).ThenInclude(op => op.Order)
            .OrderByDescending(p => p.CreatedAt)
            .ToListAsync();

        var dtos = new List<PaymentDto>();
        foreach (var payment in payments)
        {
            dtos.Add(await MapToPaymentDtoAsync(payment.Id));
        }
        return dtos;
    }

    public async Task<PaymentDto> AllocatePaymentAsync(int paymentId, List<PaymentAllocationDto> allocations)
    {
        await using var transaction = await _context.Database.BeginTransactionAsync();
        try
        {
            await AllocatePaymentInternalAsync(paymentId, allocations);
            await transaction.CommitAsync();
            return await MapToPaymentDtoAsync(paymentId);
        }
        catch
        {
            await transaction.RollbackAsync();
            throw;
        }
    }

    private async Task AllocatePaymentInternalAsync(int paymentId, List<PaymentAllocationDto> allocations)
    {
        var payment = await _context.Payments
            .Include(p => p.OrderPayments)
            .FirstOrDefaultAsync(p => p.Id == paymentId)
            ?? throw new Exception("Payment not found");

        var appliedTotal = payment.OrderPayments.Sum(op => op.Amount);
        var remainingPayment = payment.Amount - appliedTotal;

        foreach (var allocation in allocations)
        {
            if (allocation.Amount <= 0)
                continue;

            var order = await _context.Orders.FindAsync(allocation.OrderId)
                ?? throw new Exception($"Order {allocation.OrderId} not found");

            if (order.OutstandingAmount <= 0)
                throw new Exception($"Order {order.OrderNo} already fully paid");

            var allocateAmount = Math.Min(allocation.Amount, order.OutstandingAmount);
            allocateAmount = Math.Min(allocateAmount, remainingPayment);

            if (allocateAmount <= 0)
                break;

            // 检查是否已经有关联
            var existingOrderPayment = payment.OrderPayments
                .FirstOrDefault(op => op.OrderId == allocation.OrderId);

            if (existingOrderPayment != null)
            {
                existingOrderPayment.Amount += allocateAmount;
            }
            else
            {
                var orderPayment = new OrderPayment
                {
                    OrderId = allocation.OrderId,
                    PaymentId = paymentId,
                    Amount = allocateAmount
                };
                _context.OrderPayments.Add(orderPayment);
            }

            // 更新订单支付状态
            order.PaidAmount += allocateAmount;
            order.OutstandingAmount -= allocateAmount;

            if (order.OutstandingAmount <= 0)
            {
                order.PaymentStatus = "Paid";
            }
            else if (order.PaidAmount > 0)
            {
                order.PaymentStatus = "PartiallyPaid";
            }

            remainingPayment -= allocateAmount;
        }

        // 更新客户欠款
        var customer = await _context.Customers.FindAsync(payment.CustomerId)!;
        var totalAllocated = allocations.Sum(a => a.Amount);
        customer.OutstandingBalance -= totalAllocated;

        await _context.SaveChangesAsync();
    }

    private async Task<PaymentDto> MapToPaymentDtoAsync(int paymentId)
    {
        var payment = await _context.Payments
            .Include(p => p.Customer)
            .Include(p => p.OrderPayments).ThenInclude(op => op.Order)
            .FirstOrDefaultAsync(p => p.Id == paymentId)
            ?? throw new Exception("Payment not found");

        return new PaymentDto
        {
            Id = payment.Id,
            PaymentNo = payment.PaymentNo,
            CustomerId = payment.CustomerId,
            CustomerName = payment.Customer.Name,
            Amount = payment.Amount,
            PaymentDate = payment.PaymentDate,
            PaymentMethod = payment.PaymentMethod,
            ReferenceNo = payment.ReferenceNo,
            Remark = payment.Remark,
            OrderPayments = payment.OrderPayments.Select(op => new OrderPaymentDto
            {
                OrderId = op.OrderId,
                OrderNo = op.Order.OrderNo,
                Amount = op.Amount
            }).ToList()
        };
    }
}
