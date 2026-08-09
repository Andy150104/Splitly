using System.Security.Cryptography;
using BillSplitService.Application.Abstractions.Services;

namespace BillSplitService.Application.Services;

public sealed class PaymentCodeGenerator : IPaymentCodeGenerator
{
    private const string Prefix = "SL";

    public string Generate()
    {
        int suffix = RandomNumberGenerator.GetInt32(0, 100_000_000);
        return $"{Prefix}{suffix:D8}";
    }
}
