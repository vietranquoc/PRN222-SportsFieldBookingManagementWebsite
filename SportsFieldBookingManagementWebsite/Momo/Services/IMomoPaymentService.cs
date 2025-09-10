using SportsFieldBookingManagementWebsite.Momo.Dtos;

namespace SportsFieldBookingManagementWebsite.Momo.Services
{
    public interface IMomoPaymentService
    {
        Task<PaymentLinkDto> CreatePaymentAsync(CreatePaymentDto request);
    }
}
