
using Microsoft.EntityFrameworkCore;
using PayFlow.Application.Interfaces;
using PayFlow.Domain.Entities;
using PayFlow.Domain.Enums;
using PayFlow.Infrastructure.Data;
using PayFlow.Application.Exceptions;


namespace PayFlow.Infrastructure.Repositories;

public class PaymentRepository : IPaymentRepository
{
    private readonly AppDbContext _context;

    public PaymentRepository(AppDbContext context)
    {
        _context = context;
    }


    public async Task AddAsync(
        Payment payment,
        CancellationToken cancellationToken = default)
    {
        await _context.Payments.AddAsync(payment, cancellationToken);

        try
        {
            await _context.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateException)
        {
            _context.Entry(payment).State = EntityState.Detached;

            if (!string.IsNullOrWhiteSpace(payment.IdempotencyKey))
            {
                var keyAlreadyExists = await _context.Payments
                    .AsNoTracking()
                    .AnyAsync(
                        p => p.IdempotencyKey == payment.IdempotencyKey,
                        cancellationToken
                    );

                if (keyAlreadyExists)
                {
                    throw new DuplicateIdempotencyKeyException();
                }
            }

            throw;
        }
    }


    public async Task<IEnumerable<Payment>> GetAllAsync(
        PaymentStatus? status = null,
        string? reference = null,
        CancellationToken cancellationToken = default)
    {
        var query = _context.Payments.AsNoTracking();

        if (status.HasValue)
        {
            query = query.Where(p => p.Status == status.Value);
        }

        if (!string.IsNullOrWhiteSpace(reference))
        {
            query = query.Where(p => p.Reference.Contains(reference));
        }

        var payments = await query.ToListAsync(cancellationToken);

        return payments.OrderByDescending(p => p.CreatedAt);
    }

    public async Task<Payment?> GetByIdAsync(
        Guid id,
        CancellationToken cancellationToken = default)
    {
        return await _context.Payments
            .AsNoTracking()
            .FirstOrDefaultAsync(p => p.Id == id, cancellationToken);
    }

    public async Task UpdateAsync(
    Payment payment,
    CancellationToken cancellationToken = default)
    {
        _context.Payments.Update(payment);

        await _context.SaveChangesAsync(cancellationToken);
    }

    public async Task<Payment?> GetByIdempotencyKeyAsync(
    string idempotencyKey,
    CancellationToken cancellationToken = default)
    {
        return await _context.Payments
            .AsNoTracking()
            .FirstOrDefaultAsync(
                p => p.IdempotencyKey == idempotencyKey,
                cancellationToken
            );
    }
}
