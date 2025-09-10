using Microsoft.Extensions.Options;
using SportsFieldBookingManagementWebsite.Momo.Config;
using SportsFieldBookingManagementWebsite.Momo.Dtos;
using SportsFieldBookingManagementWebsite.Momo.Request;
using SportsFieldBookingManagementWebsite.Data;
using Microsoft.EntityFrameworkCore;

namespace SportsFieldBookingManagementWebsite.Momo.Services
{
    public class MomoPaymentService : IMomoPaymentService
    {
        private readonly MomoConfig _momoConfig;
        private readonly AppDbContext _dbContext;

        public MomoPaymentService(IOptions<MomoConfig> momoConfig, AppDbContext dbContext)
        {
            _momoConfig = momoConfig.Value;
            _dbContext = dbContext;
        }

        public async Task<PaymentLinkDto> CreatePaymentAsync(CreatePaymentDto request)
        {
            try
            {
                // Tạo payment record trong database
                var payment = new Models.Payment
                {
                    BookingId = request.BookingId,
                    Amount = request.RequiredAmount,
                    PaymentDate = request.PaymentDate,
                    Status = "Pending"
                };

                _dbContext.Payments.Add(payment);
                await _dbContext.SaveChangesAsync();

                // Tạo request cho MoMo
                var momoRequest = new MomoOneTimePaymentRequest(
                    partnerCode: _momoConfig.PartnerCode,
                    requestId: Guid.NewGuid().ToString(),
                    amount: (long)(request.RequiredAmount), 
                    orderId: $"BK{request.BookingId:D6}",
                    orderInfo: request.PaymentContent,
                    redirectUrl: $"{_momoConfig.ReturnUrl}?bookingId={request.BookingId}",
                    ipnUrl: _momoConfig.IpnUrl,
                    requestType: "captureWallet",
                    extraData: "",
                    lang: request.PaymentLanguage
                );



                // Tạo chữ ký
                momoRequest.MakeSignature(_momoConfig.AccessKey, _momoConfig.SecretKey);

                // Lấy payment URL từ MoMo
                var (isSuccess, paymentUrl) = momoRequest.GetLink(_momoConfig.PaymentUrl);

                if (isSuccess && !string.IsNullOrEmpty(paymentUrl))
                {
                    return new PaymentLinkDto
                    {
                        PaymentId = payment.PaymentId.ToString(),
                        PaymentUrl = paymentUrl
                    };
                }
                else
                {
                    // Nếu tạo payment URL thất bại, cập nhật trạng thái payment
                    payment.Status = "Failed";
                    await _dbContext.SaveChangesAsync();

                    throw new Exception($"Không thể tạo payment URL MoMo: {paymentUrl}");
                }
            }
            catch (Exception ex)
            {
                throw new Exception($"Lỗi khi tạo payment MoMo: {ex.Message}");
            }
        }
    }
}
