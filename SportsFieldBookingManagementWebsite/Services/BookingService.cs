using Microsoft.EntityFrameworkCore;
using SportsFieldBookingManagementWebsite.Data;
using SportsFieldBookingManagementWebsite.Models;

namespace SportsFieldBookingManagementWebsite.Services
{
    public class BookingService
    {
        private readonly AppDbContext _db;

        public BookingService(AppDbContext db)
        {
            _db = db;
        }

        /// <summary>
        /// Lấy danh sách khung giờ của sân trong một ngày, kèm giá và tình trạng trống
        /// </summary>
        public async Task<List<FieldTimeSlotInfo>> GetFieldTimeSlotsForDateAsync(int fieldId, DateOnly date)
        {
            var fieldExists = await _db.Fields.AnyAsync(f => f.FieldId == fieldId);
            if (!fieldExists)
            {
                return new List<FieldTimeSlotInfo>();
            }

            var startOfDay = date.ToDateTime(TimeOnly.MinValue);
            var endOfDay = date.ToDateTime(TimeOnly.MaxValue);

            // Lấy booking trong ngày
            var bookings = await _db.Bookings
                .Where(b => b.FieldId == fieldId &&
                            b.Status != "Cancelled" &&
                            b.StartTime < endOfDay &&
                            b.EndTime > startOfDay)
                .ToListAsync();

            // Lấy các khung giờ của sân và include AvailableDates
            var slots = await _db.FieldTimeSlots
                .Where(ts => ts.FieldId == fieldId && ts.IsActive)
                .Include(ts => ts.AvailableDates.Where(ad => ad.IsActive))
                .OrderBy(ts => ts.StartTime)
                .ToListAsync();

            // Lọc slots theo ngày: ưu tiên AvailableDates, fallback về tất cả slots nếu không có AvailableDates
            var availableSlots = new List<FieldTimeSlot>();
            
            // Kiểm tra xem có slots nào có AvailableDates không
            var hasAvailableDates = slots.Any(ts => ts.AvailableDates?.Any() == true);
            
            if (hasAvailableDates)
            {
                // Nếu có AvailableDates, chỉ lấy slots có ngày khớp
                availableSlots = slots.Where(ts => 
                    ts.AvailableDates?.Any(ad => ad.IsActive && ad.AvailableDate == date) == true
                ).ToList();
            }
            else
            {
                // Nếu không có AvailableDates, sử dụng tất cả slots (fallback)
                availableSlots = slots;
            }

            var result = new List<FieldTimeSlotInfo>();
            
            foreach (var slot in availableSlots)
            {
                var slotStart = date.ToDateTime(TimeOnly.FromTimeSpan(slot.StartTime));
                var slotEnd = date.ToDateTime(TimeOnly.FromTimeSpan(slot.EndTime));

                bool isBooked = bookings.Any(b => slotStart < b.EndTime && slotEnd > b.StartTime);

                result.Add(new FieldTimeSlotInfo
                {
                    TimeSlotId = slot.TimeSlotId,
                    TimeSlotName = slot.TimeSlotName,
                    StartTime = slotStart,
                    EndTime = slotEnd,
                    Price = slot.Price,
                    TotalPrice = slot.Price,
                    IsAvailable = !isBooked
                });
            }

            return result;
        }


        /// <summary>
        /// Lấy danh sách sân với rating và thông tin chi tiết
        /// </summary>
        public async Task<List<FieldInfo>> GetFieldsWithInfoAsync()
        {
            var fields = await _db.Fields
                .Where(f => f.IsActive)
                .Include(f => f.Reviews)
                .Include(f => f.FieldTimeSlots.Where(ts => ts.IsActive))
                .Select(f => new FieldInfo
                {
                    FieldId = f.FieldId,
                    Name = f.Name,
                    Description = f.Description,
                    Location = f.Location,
                    Price = f.FieldTimeSlots != null && f.FieldTimeSlots.Any() 
                        ? f.FieldTimeSlots.Average(ts => ts.Price) 
                        : 0,
                    ImageUrl = f.ImageUrl,
                    SurfaceType = f.SurfaceType,
                    FieldType = f.FieldType,
                    AverageRating = f.Reviews != null && f.Reviews.Any() ? (decimal)f.Reviews.Average(r => r.Rating) : 0,
                    ReviewCount = f.Reviews != null ? f.Reviews.Count : 0
                })
                .ToListAsync();

            return fields;
        }

        /// <summary>
        /// Lấy danh sách phụ kiện có sẵn
        /// </summary>
        public async Task<List<AccessoryInfo>> GetAvailableAccessoriesAsync()
        {
            var accessories = await _db.Accessories
                .Include(a => a.FieldAccessories)
                .Where(a => a.IsActive && a.TotalQuantity > 0)
                .Select(a => new AccessoryInfo
                {
                    AccessoryId = a.AccessoryId,
                    Name = a.Name,
                    Description = a.Description ?? "",
                    RentalPrice = a.RentalPrice,
                    Quantity = a.TotalQuantity,
                    ImageUrl = a.ImageUrl ?? ""
                })
                .ToListAsync();

            return accessories;
        }

        /// <summary>
        /// Lấy danh sách phụ kiện có sẵn theo sân cụ thể
        /// </summary>
        public async Task<List<AccessoryInfo>> GetAvailableAccessoriesByFieldAsync(int fieldId)
        {
            var accessories = await _db.Accessories
                .Include(a => a.FieldAccessories)
                .Where(a => a.IsActive && a.FieldAccessories.Any(fa => fa.FieldId == fieldId && fa.IsActive && fa.Quantity > 0))
                .Select(a => new AccessoryInfo
                {
                    AccessoryId = a.AccessoryId,
                    Name = a.Name,
                    Description = a.Description ?? "",
                    RentalPrice = a.RentalPrice,
                    Quantity = a.FieldAccessories.First(fa => fa.FieldId == fieldId).Quantity,
                    ImageUrl = a.ImageUrl ?? ""
                })
                .ToListAsync();

            return accessories;
        }

        /// <summary>
        /// Lấy danh sách ưu đãi hiện tại
        /// </summary>
        public async Task<List<PromotionInfo>> GetActivePromotionsAsync()
        {
            var now = DateTime.Now;
            var promotions = await _db.Promotions
                .Where(p => p.IsActive && 
                           p.StartDate <= now && 
                           p.EndDate >= now && 
                           p.CurrentUsage < p.MaxUsage)
                .Select(p => new PromotionInfo
                {
                    PromotionId = p.PromotionId,
                    Name = p.Name,
                    Description = p.Description,
                    DiscountPercentage = p.DiscountPercentage,
                    Code = p.Code,
                    MaxUsage = p.MaxUsage,
                    CurrentUsage = p.CurrentUsage
                })
                .ToListAsync();

            return promotions;
        }

        /// <summary>
        /// Lấy danh sách ưu đãi hiện tại theo owner của sân
        /// </summary>
        public async Task<List<PromotionInfo>> GetActivePromotionsByFieldOwnerAsync(int fieldId)
        {
            var now = DateTime.Now;
            
            // Lấy ownerId của sân
            var field = await _db.Fields
                .Where(f => f.FieldId == fieldId)
                .Select(f => f.OwnerId)
                .FirstOrDefaultAsync();

            if (field == 0)
            {
                return new List<PromotionInfo>();
            }

            var promotions = await _db.Promotions
                .Where(p => p.IsActive && 
                           p.StartDate <= now && 
                           p.EndDate >= now && 
                           p.CurrentUsage < p.MaxUsage &&
                           p.OwnerId == field)
                .Select(p => new PromotionInfo
                {
                    PromotionId = p.PromotionId,
                    Name = p.Name,
                    Description = p.Description,
                    DiscountPercentage = p.DiscountPercentage,
                    Code = p.Code,
                    MaxUsage = p.MaxUsage,
                    CurrentUsage = p.CurrentUsage
                })
                .ToListAsync();

            return promotions;
        }

        /// <summary>
        /// Kiểm tra xem khung giờ có bị trùng với booking khác không
        /// </summary>
        public async Task<bool> HasTimeOverlapAsync(int fieldId, DateTime startTime, DateTime endTime, int? excludeBookingId = null)
        {
            var query = _db.Bookings.Where(b => 
                b.FieldId == fieldId && 
                b.Status != "Cancelled" &&
                startTime < b.EndTime && 
                endTime > b.StartTime);

            if (excludeBookingId.HasValue)
            {
                query = query.Where(b => b.BookingId != excludeBookingId.Value);
            }

            return await query.AnyAsync();
        }

        /// <summary>
        /// Kiểm tra sân có trống trong khung giờ không
        /// </summary>
        public async Task<bool> IsFieldAvailableAsync(int fieldId, DateTime startTime, DateTime endTime, int? excludeBookingId = null)
        {
            return !await HasTimeOverlapAsync(fieldId, startTime, endTime, excludeBookingId);
        }

        /// <summary>
        /// Lấy danh sách khung giờ trống của sân trong ngày
        /// </summary>
        public async Task<List<TimeSlot>> GetAvailableTimeSlotsAsync(int fieldId, DateOnly date, int slotDurationMinutes = 60)
        {
            var startOfDay = date.ToDateTime(TimeOnly.MinValue);
            var endOfDay = date.ToDateTime(TimeOnly.MaxValue);

            // Lấy tất cả booking trong ngày
            var existingBookings = await _db.Bookings
                .Where(b => b.FieldId == fieldId && 
                           b.Status != "Cancelled" &&
                           b.StartTime >= startOfDay && 
                           b.StartTime < endOfDay)
                .OrderBy(b => b.StartTime)
                .ToListAsync();

            var availableSlots = new List<TimeSlot>();
            var currentTime = startOfDay.AddHours(6); // Giả sử sân mở cửa từ 6h sáng
            var endTime = startOfDay.AddHours(22); // Đóng cửa lúc 22h

            while (currentTime.AddMinutes(slotDurationMinutes) <= endTime)
            {
                var slotEnd = currentTime.AddMinutes(slotDurationMinutes);
                
                // Kiểm tra slot này có bị booking nào chiếm không
                var isAvailable = !existingBookings.Any(b => 
                    currentTime < b.EndTime && slotEnd > b.StartTime);

                if (isAvailable)
                {
                    availableSlots.Add(new TimeSlot 
                    { 
                        StartTime = currentTime, 
                        EndTime = slotEnd,
                        IsAvailable = true 
                    });
                }

                currentTime = slotEnd;
            }

            return availableSlots;
        }

        /// <summary>
        /// Lấy lịch trống của sân trong tháng
        /// </summary>
        public async Task<MonthlyCalendar> GetMonthlyCalendarAsync(int fieldId, int year, int month)
        {
            var startDate = new DateOnly(year, month, 1);
            var endDate = startDate.AddMonths(1).AddDays(-1);
            
            var bookings = await _db.Bookings
                .Where(b => b.FieldId == fieldId && 
                           b.Status != "Cancelled" &&
                           DateOnly.FromDateTime(b.StartTime) >= startDate && 
                           DateOnly.FromDateTime(b.StartTime) <= endDate)
                .ToListAsync();

            var calendar = new MonthlyCalendar
            {
                Year = year,
                Month = month,
                Days = new List<DayInfo>()
            };

            for (var date = startDate; date <= endDate; date = date.AddDays(1))
            {
                var dayBookings = bookings.Where(b => DateOnly.FromDateTime(b.StartTime) == date).ToList();
                var dayInfo = new DayInfo
                {
                    Date = date,
                    IsAvailable = dayBookings.Count < 16, // Giả sử tối đa 16 slot/ngày
                    BookedSlots = dayBookings.Count,
                    TotalSlots = 16
                };
                calendar.Days.Add(dayInfo);
            }

            return calendar;
        }

        /// <summary>
        /// Tạo booking mới
        /// </summary>
        public async Task<BookingResult> CreateBookingAsync(CreateBookingRequest request)
        {
            try
            {
                // Debug logging
                Console.WriteLine($"CreateBookingAsync called with:");
                Console.WriteLine($"  FieldId: {request.FieldId}");
                Console.WriteLine($"  UserId: {request.UserId}");
                Console.WriteLine($"  StartTime: {request.StartTime}");
                Console.WriteLine($"  EndTime: {request.EndTime}");
                Console.WriteLine($"  FieldPrice: {request.FieldPrice}");

                // 1. Kiểm tra thời gian không được trong quá khứ
                var now = DateTime.Now;
                if (request.StartTime <= now)
                {
                    Console.WriteLine($"StartTime {request.StartTime} is in the past");
                    return BookingResult.Conflict("Không thể đặt sân trong quá khứ. Vui lòng chọn thời gian trong tương lai.");
                }

                // 2. Kiểm tra thời gian kết thúc phải sau thời gian bắt đầu
                if (request.EndTime <= request.StartTime)
                {
                    Console.WriteLine($"EndTime {request.EndTime} is not after StartTime {request.StartTime}");
                    return BookingResult.Conflict("Thời gian kết thúc phải sau thời gian bắt đầu");
                }

                // 3. Kiểm tra thời gian có bị trùng không
                if (await HasTimeOverlapAsync(request.FieldId, request.StartTime, request.EndTime))
                {
                    Console.WriteLine($"Time overlap detected for field {request.FieldId}");
                    return BookingResult.Conflict("Khung giờ này đã bị đặt trước");
                }

                // 4. Kiểm tra sân có tồn tại không
                var field = await _db.Fields.FindAsync(request.FieldId);
                if (field == null)
                {
                    Console.WriteLine($"Field {request.FieldId} not found");
                    return BookingResult.NotFound("Không tìm thấy sân");
                }

                // 5. Kiểm tra user có tồn tại không
                var user = await _db.Users.FindAsync(request.UserId);
                if (user == null)
                {
                    Console.WriteLine($"User {request.UserId} not found");
                    return BookingResult.NotFound("Không tìm thấy người dùng");
                }

                // 6. Tính tổng tiền đầy đủ bao gồm sân, phụ kiện và ưu đãi
                var fieldPrice = request.FieldPrice;
                var accessoryPrice = 0m;
                
                // Tính giá phụ kiện
                if (request.Accessories?.Any() == true)
                {
                    foreach (var accessory in request.Accessories)
                    {
                        var accessoryEntity = await _db.Accessories
                            .Include(a => a.FieldAccessories)
                            .FirstOrDefaultAsync(a => a.AccessoryId == accessory.AccessoryId);
                        
                        if (accessoryEntity != null)
                        {
                            var fieldAccessory = accessoryEntity.FieldAccessories
                                .FirstOrDefault(fa => fa.FieldId == request.FieldId && fa.IsActive);
                            
                            if (fieldAccessory != null && fieldAccessory.Quantity >= accessory.Quantity)
                            {
                                accessoryPrice += accessoryEntity.RentalPrice * accessory.Quantity;
                            }
                        }
                    }
                }
                
                // Tính tổng tiền trước ưu đãi
                var totalBeforeDiscount = fieldPrice + accessoryPrice;
                
                // Tính ưu đãi
                var discountAmount = 0m;
                if (request.PromotionId.HasValue)
                {
                    var promotion = await _db.Promotions.FindAsync(request.PromotionId.Value);
                    if (promotion != null)
                    {
                        discountAmount = totalBeforeDiscount * promotion.DiscountPercentage / 100;
                    }
                }
                
                // Tổng tiền cuối cùng
                var totalPrice = totalBeforeDiscount - discountAmount;

                Console.WriteLine($"Calculated prices:");
                Console.WriteLine($"  FieldPrice: {fieldPrice}");
                Console.WriteLine($"  AccessoryPrice: {accessoryPrice}");
                Console.WriteLine($"  TotalBeforeDiscount: {totalBeforeDiscount}");
                Console.WriteLine($"  DiscountAmount: {discountAmount}");
                Console.WriteLine($"  TotalPrice: {totalPrice}");

                // 7. Tạo booking
                var booking = new Booking
                {
                    FieldId = request.FieldId,
                    UserId = request.UserId,
                    StartTime = request.StartTime,
                    EndTime = request.EndTime,
                    Status = "PendingPayment", // Chờ thanh toán online hoặc chọn phương thức
                    TotalPrice = totalPrice, // Tổng tiền đầy đủ
                    SubscriptionId = request.SubscriptionId,
                    PromotionId = request.PromotionId
                };

                _db.Bookings.Add(booking);
                await _db.SaveChangesAsync();

                Console.WriteLine($"Booking created with ID: {booking.BookingId}");

                // 8. Tạo booking details cho phụ kiện
                if (request.Accessories?.Any() == true)
                {
                    foreach (var accessory in request.Accessories)
                    {
                        var accessoryEntity = await _db.Accessories
                            .Include(a => a.FieldAccessories)
                            .FirstOrDefaultAsync(a => a.AccessoryId == accessory.AccessoryId);
                        
                        if (accessoryEntity != null)
                        {
                            var fieldAccessory = accessoryEntity.FieldAccessories
                                .FirstOrDefault(fa => fa.FieldId == request.FieldId && fa.IsActive);
                            
                            if (fieldAccessory != null && fieldAccessory.Quantity >= accessory.Quantity)
                            {
                                var bookingDetail = new BookingDetail
                                {
                                    BookingId = booking.BookingId,
                                    AccessoryId = accessory.AccessoryId,
                                    Quantity = accessory.Quantity,
                                    SubTotal = accessoryEntity.RentalPrice * accessory.Quantity
                                };
                                _db.BookingDetails.Add(bookingDetail);

                                // Cập nhật số lượng tồn kho tại sân cụ thể
                                fieldAccessory.Quantity -= accessory.Quantity;
                                
                                // Cập nhật tổng số lượng
                                accessoryEntity.TotalQuantity -= accessory.Quantity;
                            }
                        }
                    }
                }

                await _db.SaveChangesAsync();

                Console.WriteLine($"Booking completed successfully with ID: {booking.BookingId}");
                return BookingResult.Success(booking);
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Exception in CreateBookingAsync: {ex.Message}");
                Console.WriteLine($"StackTrace: {ex.StackTrace}");
                return BookingResult.Error($"Lỗi khi tạo booking: {ex.Message}");
            }
        }

        private static decimal CalculateTotalPriceByTimeSlots(
            decimal basePricePerHour,
            List<FieldTimeSlot> timeSlots,
            DateTime bookingStart,
            DateTime bookingEnd)
        {
            if (bookingEnd <= bookingStart)
            {
                return 0m;
            }

            // Không có slot thì dùng toàn bộ giá cơ bản
            if (timeSlots == null || timeSlots.Count == 0)
            {
                var totalHours = (bookingEnd - bookingStart).TotalHours;
                return basePricePerHour * (decimal)totalHours;
            }

            decimal total = 0m;
            double coveredHours = 0d;

            // Lặp qua từng ngày trong khoảng booking
            for (var day = bookingStart.Date; day <= bookingEnd.Date; day = day.AddDays(1))
            {
                foreach (var slot in timeSlots)
                {
                    var slotStart = day.Add(slot.StartTime);
                    var slotEnd = day.Add(slot.EndTime);

                    // Tính giao nhau giữa [bookingStart, bookingEnd] và [slotStart, slotEnd]
                    var overlapStart = bookingStart > slotStart ? bookingStart : slotStart;
                    var overlapEnd = bookingEnd < slotEnd ? bookingEnd : slotEnd;

                    if (overlapEnd > overlapStart)
                    {
                        var hours = (overlapEnd - overlapStart).TotalHours;
                        var pricePerHour = slot.Price > 0 ? slot.Price : basePricePerHour;
                        total += pricePerHour * (decimal)hours;
                        coveredHours += hours;
                    }
                }
            }

            // Nếu còn khoảng thời gian chưa phủ bởi bất kỳ slot nào, dùng giá cơ bản
            var totalHoursAll = (bookingEnd - bookingStart).TotalHours;
            var leftoverHours = totalHoursAll - coveredHours;
            if (leftoverHours > 0.0001) // tránh lỗi số thực
            {
                total += basePricePerHour * (decimal)leftoverHours;
            }

            return total;
        }

        /// <summary>
        /// Hủy booking
        /// </summary>
        public async Task<BookingResult> CancelBookingAsync(int bookingId, int userId)
        {
            var booking = await _db.Bookings
                .Include(b => b.BookingDetails)
                    .ThenInclude(bd => bd.Accessory)
                .FirstOrDefaultAsync(b => b.BookingId == bookingId && b.UserId == userId);

            if (booking == null)
            {
                return BookingResult.NotFound("Không tìm thấy booking");
            }

            if (booking.Status == "Cancelled")
            {
                return BookingResult.Conflict("Booking đã bị hủy trước đó");
            }

            // Chỉ cho phép hủy nếu còn ít nhất 2 giờ trước khi bắt đầu
            if (DateTime.Now.AddHours(2) >= booking.StartTime)
            {
                return BookingResult.Conflict("Không thể hủy booking trong vòng 2 giờ trước khi bắt đầu");
            }

            try
            {
                using var transaction = await _db.Database.BeginTransactionAsync();
                try
                {
                    // Trả lại phụ kiện vào kho
                    if (booking.BookingDetails?.Any() == true)
                    {
                        foreach (var detail in booking.BookingDetails)
                        {
                            if (detail.Accessory != null)
                            {
                                // Cập nhật số lượng trong FieldAccessory
                                var fieldAccessory = await _db.FieldAccessories
                                    .FirstOrDefaultAsync(fa => fa.AccessoryId == detail.AccessoryId && fa.FieldId == booking.FieldId);
                                
                                if (fieldAccessory != null)
                                {
                                    fieldAccessory.Quantity += detail.Quantity;
                                }
                                
                                // Cập nhật tổng số lượng
                                detail.Accessory.TotalQuantity += detail.Quantity;
                            }
                        }
                    }

                    // Cập nhật trạng thái booking
                    booking.Status = "Cancelled";
                    await _db.SaveChangesAsync();

                    await transaction.CommitAsync();
                    return BookingResult.Success(booking);
                }
                catch (Exception ex)
                {
                    await transaction.RollbackAsync();
                    throw;
                }
            }
            catch (Exception ex)
            {
                return BookingResult.Error($"Lỗi khi hủy booking: {ex.Message}");
            }
        }

        /// <summary>
        /// Hủy booking từ Owner (có thể hủy bất kỳ lúc nào)
        /// </summary>
        public async Task<BookingResult> CancelBookingByOwnerAsync(int bookingId)
        {
            var booking = await _db.Bookings
                .Include(b => b.BookingDetails)
                    .ThenInclude(bd => bd.Accessory)
                .FirstOrDefaultAsync(b => b.BookingId == bookingId);

            if (booking == null)
            {
                return BookingResult.NotFound("Không tìm thấy booking");
            }

            if (booking.Status == "Cancelled")
            {
                return BookingResult.Conflict("Booking đã bị hủy trước đó");
            }

            using var transaction = await _db.Database.BeginTransactionAsync();
            try
            {
                // Trả lại phụ kiện vào kho
                if (booking.BookingDetails?.Any() == true)
                {
                    foreach (var detail in booking.BookingDetails)
                    {
                        if (detail.Accessory != null)
                        {
                            // Cập nhật số lượng trong FieldAccessory
                            var fieldAccessory = await _db.FieldAccessories
                                .FirstOrDefaultAsync(fa => fa.AccessoryId == detail.AccessoryId && fa.FieldId == booking.FieldId);
                            
                            if (fieldAccessory != null)
                            {
                                fieldAccessory.Quantity += detail.Quantity;
                            }
                            
                            // Cập nhật tổng số lượng
                            detail.Accessory.TotalQuantity += detail.Quantity;
                        }
                    }
                }

                // Cập nhật trạng thái booking
                booking.Status = "Cancelled";
                await _db.SaveChangesAsync();

                await transaction.CommitAsync();
                return BookingResult.Success(booking);
            }
            catch (Exception ex)
            {
                await transaction.RollbackAsync();
                return BookingResult.Error($"Lỗi khi hủy booking: {ex.Message}");
            }
        }

        /// <summary>
        /// Hoàn thành booking (khi hết thời gian) và trả lại phụ kiện
        /// </summary>
        public async Task<BookingResult> CompleteBookingAsync(int bookingId)
        {
            var booking = await _db.Bookings
                .Include(b => b.BookingDetails)
                    .ThenInclude(bd => bd.Accessory)
                .FirstOrDefaultAsync(b => b.BookingId == bookingId);

            if (booking == null)
            {
                return BookingResult.NotFound("Không tìm thấy booking");
            }

            if (booking.Status == "Completed")
            {
                return BookingResult.Conflict("Booking đã hoàn thành trước đó");
            }

            if (booking.Status == "Cancelled")
            {
                return BookingResult.Conflict("Không thể hoàn thành booking đã bị hủy");
            }

            // Chỉ cho phép hoàn thành nếu đã hết thời gian
            if (DateTime.Now < booking.EndTime)
            {
                return BookingResult.Conflict("Chưa đến thời gian kết thúc booking");
            }

            using var transaction = await _db.Database.BeginTransactionAsync();
            try
            {
                // Trả lại phụ kiện vào kho
                if (booking.BookingDetails?.Any() == true)
                {
                    foreach (var detail in booking.BookingDetails)
                    {
                        if (detail.Accessory != null)
                        {
                            // Cập nhật số lượng trong FieldAccessory
                            var fieldAccessory = await _db.FieldAccessories
                                .FirstOrDefaultAsync(fa => fa.AccessoryId == detail.AccessoryId && fa.FieldId == booking.FieldId);
                            
                            if (fieldAccessory != null)
                            {
                                fieldAccessory.Quantity += detail.Quantity;
                            }
                            
                            // Cập nhật tổng số lượng
                            detail.Accessory.TotalQuantity += detail.Quantity;
                        }
                    }
                }

                // Cập nhật trạng thái booking
                booking.Status = "Completed";
                await _db.SaveChangesAsync();

                await transaction.CommitAsync();
                return BookingResult.Success(booking);
            }
            catch (Exception ex)
            {
                await transaction.RollbackAsync();
                return BookingResult.Error($"Lỗi khi hoàn thành booking: {ex.Message}");
            }
        }

        /// <summary>
        /// Tự động hoàn thành các booking đã hết thời gian
        /// </summary>
        public async Task<int> AutoCompleteExpiredBookingsAsync()
        {
            var expiredBookings = await _db.Bookings
                .Include(b => b.BookingDetails)
                    .ThenInclude(bd => bd.Accessory)
                .Where(b => b.Status == "Confirmed" && 
                           b.EndTime < DateTime.Now)
                .ToListAsync();

            int completedCount = 0;

            foreach (var booking in expiredBookings)
            {
                try
                {
                    // Trả lại phụ kiện vào kho
                    if (booking.BookingDetails?.Any() == true)
                    {
                        foreach (var detail in booking.BookingDetails)
                        {
                            if (detail.Accessory != null)
                            {
                                // Cập nhật số lượng trong FieldAccessory
                                var fieldAccessory = await _db.FieldAccessories
                                    .FirstOrDefaultAsync(fa => fa.AccessoryId == detail.AccessoryId && fa.FieldId == booking.FieldId);
                                
                                if (fieldAccessory != null)
                                {
                                    fieldAccessory.Quantity += detail.Quantity;
                                }
                                
                                // Cập nhật tổng số lượng
                                detail.Accessory.TotalQuantity += detail.Quantity;
                            }
                        }
                    }

                    // Cập nhật trạng thái booking
                    booking.Status = "Completed";
                    completedCount++;
                }
                catch (Exception ex)
                {
                    // Log lỗi nhưng tiếp tục xử lý các booking khác
                    // TODO: Implement proper logging
                    continue;
                }
            }

            if (completedCount > 0)
            {
                await _db.SaveChangesAsync();
            }

            return completedCount;
        }

        /// <summary>
        /// Lấy danh sách các booking đã hết thời gian nhưng chưa hoàn thành
        /// </summary>
        public async Task<List<Booking>> GetExpiredBookingsAsync()
        {
            return await _db.Bookings
                .Include(b => b.Field)
                .Include(b => b.User)
                .Include(b => b.BookingDetails)
                    .ThenInclude(bd => bd.Accessory)
                .Where(b => b.Status == "Confirmed" && 
                           b.EndTime < DateTime.Now)
                .OrderByDescending(b => b.EndTime)
                .ToListAsync();
        }

        /// <summary>
        /// Lấy danh sách các booking sắp hết thời gian (trong vòng 30 phút)
        /// </summary>
        public async Task<List<Booking>> GetUpcomingExpiredBookingsAsync()
        {
            var thirtyMinutesFromNow = DateTime.Now.AddMinutes(30);
            return await _db.Bookings
                .Include(b => b.Field)
                .Include(b => b.User)
                .Where(b => b.Status == "Confirmed" && 
                           b.EndTime <= thirtyMinutesFromNow &&
                           b.EndTime > DateTime.Now)
                .OrderBy(b => b.EndTime)
                .ToListAsync();
        }
    }

    // DTOs và Result classes
    public class CreateBookingRequest
    {
        public int FieldId { get; set; }
        public int UserId { get; set; }
        public DateTime StartTime { get; set; }
        public DateTime EndTime { get; set; }
        public int? SubscriptionId { get; set; }
        public int? PromotionId { get; set; }
        public List<AccessoryRequest> Accessories { get; set; } = new();
        public bool IsMonthlyBooking { get; set; } = false;
        public int? MonthlyDuration { get; set; } // Số tháng
        public decimal FieldPrice { get; set; } // Giá sân thực tế từ selectedSlot.totalPrice
    }

    public class AccessoryRequest
    {
        public int AccessoryId { get; set; }
        public int Quantity { get; set; }
    }

    public class TimeSlot
    {
        public DateTime StartTime { get; set; }
        public DateTime EndTime { get; set; }
        public bool IsAvailable { get; set; }
    }

    public class FieldInfo
    {
        public int FieldId { get; set; }
        public string Name { get; set; }
        public string Description { get; set; }
        public string Location { get; set; }
        public decimal Price { get; set; }
        public string ImageUrl { get; set; }

        public string SurfaceType { get; set; }
        public string FieldType { get; set; }
        public decimal AverageRating { get; set; }
        public int ReviewCount { get; set; }
    }

    public class AccessoryInfo
    {
        public int AccessoryId { get; set; }
        public string Name { get; set; }
        public string Description { get; set; }
        public decimal RentalPrice { get; set; }
        public int Quantity { get; set; }
        public string ImageUrl { get; set; }
    }

    public class PromotionInfo
    {
        public int PromotionId { get; set; }
        public string Name { get; set; }
        public string Description { get; set; }
        public decimal DiscountPercentage { get; set; }
        public string Code { get; set; }
        public int MaxUsage { get; set; }
        public int CurrentUsage { get; set; }
    }

    public class FieldTimeSlotInfo
    {
        public int TimeSlotId { get; set; }
        public string TimeSlotName { get; set; }
        public DateTime StartTime { get; set; }
        public DateTime EndTime { get; set; }
        public decimal Price { get; set; }
        public decimal TotalPrice { get; set; }
        public bool IsAvailable { get; set; }
    }

    public class MonthlyCalendar
    {
        public int Year { get; set; }
        public int Month { get; set; }
        public List<DayInfo> Days { get; set; } = new();
    }

    public class DayInfo
    {
        public DateOnly Date { get; set; }
        public bool IsAvailable { get; set; }
        public int BookedSlots { get; set; }
        public int TotalSlots { get; set; }
    }

    public class BookingResult
    {
        public bool IsSuccess { get; set; }
        public string Message { get; set; }
        public Booking? Data { get; set; }

        public static BookingResult Success(Booking booking) => new()
        {
            IsSuccess = true,
            Data = booking,
            Message = "Tạo booking thành công"
        };

        public static BookingResult Conflict(string message) => new()
        {
            IsSuccess = false,
            Message = message
        };

        public static BookingResult NotFound(string message) => new()
        {
            IsSuccess = false,
            Message = message
        };

        public static BookingResult Error(string message) => new()
        {
            IsSuccess = false,
            Message = message
        };
    }
}
