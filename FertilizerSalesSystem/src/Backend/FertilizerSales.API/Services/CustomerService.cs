using Microsoft.EntityFrameworkCore;
using FertilizerSales.API.Data;
using FertilizerSales.API.Models;
using FertilizerSales.API.Dtos;

namespace FertilizerSales.API.Services;

public interface ICustomerService
{
    Task<CustomerDto> CreateCustomerAsync(CreateCustomerDto dto);
    Task<CustomerDto?> GetCustomerByIdAsync(int id);
    Task<List<CustomerDto>> GetCustomersAsync(bool? isActive = null, string? searchKeyword = null);
    Task<CustomerDto> UpdateCustomerAsync(int id, UpdateCustomerDto dto);
    Task<CustomerDto> DeleteCustomerAsync(int id);
    Task<CustomerDto> AdjustCreditLimitAsync(int customerId, decimal newCreditLimit);
}

public class CustomerService : ICustomerService
{
    private readonly AppDbContext _context;

    public CustomerService(AppDbContext context)
    {
        _context = context;
    }

    public async Task<CustomerDto> CreateCustomerAsync(CreateCustomerDto dto)
    {
        var customer = new Customer
        {
            Name = dto.Name,
            ContactPerson = dto.ContactPerson,
            Phone = dto.Phone,
            Address = dto.Address,
            CreditLimit = dto.CreditLimit,
            OutstandingBalance = 0,
            IsActive = true
        };

        _context.Customers.Add(customer);
        await _context.SaveChangesAsync();

        return MapToCustomerDto(customer);
    }

    public async Task<CustomerDto?> GetCustomerByIdAsync(int id)
    {
        var customer = await _context.Customers
            .Include(c => c.Orders)
            .Include(c => c.Payments)
            .FirstOrDefaultAsync(c => c.Id == id);

        if (customer == null) return null;

        return MapToCustomerDto(customer);
    }

    public async Task<List<CustomerDto>> GetCustomersAsync(bool? isActive = null, string? searchKeyword = null)
    {
        var query = _context.Customers.AsQueryable();

        if (isActive.HasValue)
            query = query.Where(c => c.IsActive == isActive.Value);

        if (!string.IsNullOrEmpty(searchKeyword))
            query = query.Where(c => 
                c.Name.Contains(searchKeyword) || 
                c.ContactPerson.Contains(searchKeyword) ||
                c.Phone.Contains(searchKeyword));

        var customers = await query
            .OrderByDescending(c => c.CreatedAt)
            .ToListAsync();

        return customers.Select(MapToCustomerDto).ToList();
    }

    public async Task<CustomerDto> UpdateCustomerAsync(int id, UpdateCustomerDto dto)
    {
        var customer = await _context.Customers.FindAsync(id)
            ?? throw new Exception("Customer not found");

        customer.Name = dto.Name;
        customer.ContactPerson = dto.ContactPerson;
        customer.Phone = dto.Phone;
        customer.Address = dto.Address;
        customer.IsActive = dto.IsActive;
        customer.UpdatedAt = DateTime.UtcNow;

        // 如果调整信用额度，需要检查是否低于当前欠款
        if (dto.CreditLimit.HasValue)
        {
            if (dto.CreditLimit.Value < customer.OutstandingBalance)
                throw new Exception($"Credit limit cannot be lower than outstanding balance ({customer.OutstandingBalance})");
            
            customer.CreditLimit = dto.CreditLimit.Value;
        }

        await _context.SaveChangesAsync();

        return MapToCustomerDto(customer);
    }

    public async Task<CustomerDto> DeleteCustomerAsync(int id)
    {
        var customer = await _context.Customers.FindAsync(id)
            ?? throw new Exception("Customer not found");

        // 检查是否有未完成的订单或欠款
        var hasOutstandingOrders = await _context.Orders
            .AnyAsync(o => o.CustomerId == id && o.OrderStatus != "Cancelled" && o.OutstandingAmount > 0);

        if (hasOutstandingOrders)
            throw new Exception("Cannot delete customer with outstanding orders or balance");

        customer.IsActive = false;
        customer.UpdatedAt = DateTime.UtcNow;

        await _context.SaveChangesAsync();

        return MapToCustomerDto(customer);
    }

    public async Task<CustomerDto> AdjustCreditLimitAsync(int customerId, decimal newCreditLimit)
    {
        var customer = await _context.Customers.FindAsync(customerId)
            ?? throw new Exception("Customer not found");

        if (newCreditLimit < customer.OutstandingBalance)
            throw new Exception($"Credit limit cannot be lower than outstanding balance ({customer.OutstandingBalance})");

        customer.CreditLimit = newCreditLimit;
        customer.UpdatedAt = DateTime.UtcNow;

        await _context.SaveChangesAsync();

        return MapToCustomerDto(customer);
    }

    private CustomerDto MapToCustomerDto(Customer customer)
    {
        return new CustomerDto
        {
            Id = customer.Id,
            Name = customer.Name,
            ContactPerson = customer.ContactPerson,
            Phone = customer.Phone,
            Address = customer.Address,
            CreditLimit = customer.CreditLimit,
            OutstandingBalance = customer.OutstandingBalance,
            IsActive = customer.IsActive
        };
    }
}
