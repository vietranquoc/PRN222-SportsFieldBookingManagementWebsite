namespace SportsFieldBookingManagementWebsite.Momo.Dtos
{
    public class CreatePaymentDto
    {
        public string PaymentContent { get; set; } = string.Empty;
        public string PaymentCurrency { get; set; } = "VND";
        public string PaymentRefId { get; set; } = string.Empty;
        public decimal RequiredAmount { get; set; }
        public DateTime PaymentDate { get; set; } = DateTime.Now;
        public DateTime ExpireDate { get; set; } = DateTime.Now.AddMinutes(15);
        public string PaymentLanguage { get; set; } = "vi";
        public string PaymentDestinationId { get; set; } = "MOMO";
        public int BookingId { get; set; }
    }
}
