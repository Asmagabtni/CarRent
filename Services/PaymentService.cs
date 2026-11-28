namespace CarRent.Services;

public class PaymentService
{
    private readonly ApplicationDbContext _db;
    public PaymentService(ApplicationDbContext db) { _db = db; }

    public async Task<(bool Ok, string Message, Payment Payment)> RecordAsync(
        int rentalId, decimal amount, PaymentMethod method, string reference, string recordedBy)
    {
        var rental = await _db.Rentals.Include(r => r.Payments).FirstOrDefaultAsync(r => r.Id == rentalId);
        if (rental == null) return (false, "Rental not found.", null);
        if (amount <= 0) return (false, "The amount must be greater than zero.", null);
        if (amount > rental.Remaining)
            return (false, "The amount exceeds the remaining balance (" + rental.Remaining.ToString("N2") + " TND).", null);

        var payment = new Payment
        {
            RentalId = rentalId,
            Amount = amount,
            Method = method,
            Reference = reference,
            RecordedBy = recordedBy,
            PaidAt = DateTime.Now
        };
        _db.Payments.Add(payment);
        await _db.SaveChangesAsync();
        return (true, "Payment recorded.", payment);
    }
}
