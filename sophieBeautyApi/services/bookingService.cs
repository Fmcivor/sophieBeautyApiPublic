using MongoDB.Bson;
using Microsoft.AspNetCore.Http.HttpResults;
using MongoDB.Driver;
using sophieBeautyApi.Models;
using sophieBeautyApi.RepositoryInterfaces;
using sophieBeautyApi.ServiceInterfaces;

namespace sophieBeautyApi.services
{
    public class bookingService : IBookingService
    {
        private readonly IBookingRepository _bookingRepository;

        private readonly IAvailabilitySlotService _availabilityService;
        private readonly ITreatmentService _treatmentService;
        private readonly IEmailService _emailService;

        private readonly ILogger<bookingService> _logger;

        public bookingService(IBookingRepository bookingRepository, IAvailabilitySlotService availabilitySlotService, ITreatmentService treatmentService,
        IEmailService emailService, ILogger<bookingService> logger)
        {
            this._bookingRepository = bookingRepository;
            this._availabilityService = availabilitySlotService;
            this._treatmentService = treatmentService;
            this._emailService = emailService;
            this._logger = logger;
        }

        public async Task<IEnumerable<booking>> getAll()
        {
            var bookings = await _bookingRepository.GetAllAsync();


            _logger.LogInformation("Retrieved {Count} bookings from the database.", bookings.Count());

            var ukZone = TimeZoneInfo.FindSystemTimeZoneById("GMT Standard Time");

            _logger.LogInformation("Converting booking appointment dates to UK time zone.");
            foreach (var b in bookings)
            {
                b.appointmentDate = TimeZoneInfo.ConvertTimeFromUtc(b.appointmentDate, ukZone);
            }

            return bookings;
        }

        public async Task<IEnumerable<booking>> getAllConfirmedBookings()
        {
            var bookings = await _bookingRepository.GetAllConfirmedBookingsAsync();

            _logger.LogInformation("Retrieved {Count} confirmed bookings from the database.", bookings.Count());

            var ukZone = TimeZoneInfo.FindSystemTimeZoneById("GMT Standard Time");
            _logger.LogInformation("Converting confirmed booking appointment dates to UK time zone.");
            foreach (var b in bookings)
            {
                b.appointmentDate = TimeZoneInfo.ConvertTimeFromUtc(b.appointmentDate, ukZone);
            }

            return bookings;
        }

        public async Task<BookingResult> create(newBookingDTO newBooking)
        {
            var treatments = await getRequestedTreatments(newBooking.treatmentIds);
            if (treatments == null)
            {
                return new BookingResult("INVALID_TREATMENTS");
            }

            List<string> treatmentNames = new List<string>();
            int duration = 0;
            int price = 0;

            _logger.LogInformation("Calculating total duration and price for the new booking.");

            foreach (var t in treatments)
            {
                treatmentNames.Add(t.name);
                duration += t.duration;
                price += t.price;
            }

            duration = (int)(Math.Ceiling(duration / 30.0) * 30);

            _logger.LogInformation("Total duration: {Duration} minutes, Total price: {Price} for the new booking.", duration, price);

            bool paid = false;
            if (newBooking.payByCard)
            {
                paid = true;
            }

            booking booking = new booking(newBooking.customerName, newBooking.appointmentDate, newBooking.email, treatmentNames, price, duration, newBooking.payByCard, paid, booking.status.DepositPending, newBooking.phoneNumber);



            bool withinAvailableTimeSlot = await _availabilityService.bookingWithinAvailabilitySlot(booking.appointmentDate, booking.duration);

            if (!withinAvailableTimeSlot)
            {
                _logger.LogWarning("The requested booking time slot is already taken.");
                return new BookingResult("TAKEN");
            }

            if (booking.cost < 2)
            {
                // expirytime doesn't matter due to status
                _logger.LogInformation("Booking cost is less than 2, Deposit is not required. Setting booking status to Confirmed.");
                booking.bookingStatus = booking.status.Confirmed;
            }

            try
            {
                var created = await _bookingRepository.CreateAsync(booking);

                // Null check
                if (created == null)
                {
                    _logger.LogError("500 Internal Server Error: Failed to create booking in the database.");
                    return new BookingResult("SERVER_ERROR");
                }

                _logger.LogInformation("Booking created successfully.");
                return new BookingResult(created);
            }
            catch (Exception)
            {
                _logger.LogError("500 Internal Server Error: Exception occurred while creating booking.");
                return new BookingResult("SERVER_ERROR");
            }
        }

        public async Task<BookingResult> createBookingAdmin(newBookingDTO newBooking)
        {
            var treatments = await getRequestedTreatments(newBooking.treatmentIds);
            if (treatments == null)
            {
                return new BookingResult("INVALID_TREATMENTS");
            }


            List<string> treatmentNames = new List<string>();
            int duration = 0;
            int price = 0;

            foreach (var t in treatments)
            {
                treatmentNames.Add(t.name);
                duration += t.duration;
                price += t.price;
            }

            duration = (int)(Math.Ceiling(duration / 30.0) * 30);

            _logger.LogInformation("Calculating total duration and price for the new booking (Admin). Total duration: {Duration} minutes, Total price: {Price}.", duration, price);

            bool paid = false;
            if (newBooking.payByCard)
            {
                paid = true;
            }

            booking booking = new booking(newBooking.customerName, newBooking.appointmentDate, newBooking.email, treatmentNames, price, duration, newBooking.payByCard, paid, booking.status.Confirmed, newBooking.phoneNumber);

            booking.remainingPayment = booking.cost;

            bool withinAvailableTimeSlot = await _availabilityService.bookingWithinAvailabilitySlot(booking.appointmentDate, booking.duration);

            if (!withinAvailableTimeSlot)
            {
                _logger.LogWarning("The requested booking time slot is already taken.");
                return new BookingResult("TAKEN");
            }

            try
            {
                var created = await _bookingRepository.CreateAsync(booking);

                // Null check
                if (created == null)
                {
                    _logger.LogError("500 Internal Server Error: Failed to create booking in the database.");
                    return new BookingResult("SERVER_ERROR");
                }

                _logger.LogInformation("Booking created successfully (Admin).");
                return new BookingResult(created);
            }
            catch (Exception)
            {
                _logger.LogError("500 Internal Server Error: Exception occurred while creating booking (Admin).");
                return new BookingResult("SERVER_ERROR");
            }



        }

        private async Task<List<treatment>?> getRequestedTreatments(List<string>? treatmentIds)
        {
            if (treatmentIds == null
                || treatmentIds.Count == 0
                || treatmentIds.Any(id => string.IsNullOrWhiteSpace(id) || !ObjectId.TryParse(id, out _))
                || treatmentIds.Distinct(StringComparer.OrdinalIgnoreCase).Count() != treatmentIds.Count)
            {
                _logger.LogWarning("Booking creation rejected because treatment IDs are empty, malformed, or duplicated.");
                return null;
            }

            var treatments = (await _treatmentService.getListByIds(treatmentIds)).ToList();
            if (treatments.Count != treatmentIds.Count)
            {
                _logger.LogWarning("Booking creation rejected because one or more treatment IDs were not found.");
                return null;
            }

            return treatments;
        }

        public async Task<booking?> getById(string id)
        {
            return await _bookingRepository.GetByIdAsync(id);
        }

        public async Task<bool> update(booking updatedBooking)
        {
            if (updatedBooking.Id == null)
            {
                _logger.LogWarning("Update failed: Booking ID is null.");
                return false;
            }

            var result = await _bookingRepository.UpdateAsync(updatedBooking);
            return result;
        }


        public async Task<bool> userCanDeleteBooking(string bookingId)
        {
            var booking = await _bookingRepository.GetByIdAsync(bookingId);

            if (booking == null)
            {
                _logger.LogWarning("User cannot delete booking: Booking not found.");
                return false;
            }

            if (booking.appointmentDate < DateTime.UtcNow)
            {
                _logger.LogWarning("User cannot delete booking: Booking is in the past.");
                return false;
            }

            return true;
        }

        public async Task<BookingResult> delete(string id)
        {

            var booking = await _bookingRepository.GetByIdAsync(id);

            if (booking == null)
            {
                _logger.LogWarning("Delete failed: Booking not found.");
                return new BookingResult("NOT_FOUND");
            }

            if (booking.appointmentDate < DateTime.UtcNow && booking.bookingStatus == booking.status.Confirmed)
            {
                _logger.LogWarning("Delete failed: Cannot delete a confirmed booking that is in the past.");
                return new BookingResult("CANNOT_DELETE_CONFIRMED_BOOKING");
            }

            var succeeded = await _bookingRepository.DeleteAsync(id);

            if (!succeeded)
            {
                _logger.LogError("500 Internal Server Error: Failed to delete booking from the database.");
                return new BookingResult("SERVER_ERROR");
            }

            await _emailService.sendCancellation(booking);
            return new BookingResult(booking);
        }



        public async Task<BookingResult> isBookingExpired(string bookingId)
        {

            var booking = await _bookingRepository.GetByIdAsync(bookingId);

            if (booking == null)
            {
                _logger.LogWarning("Booking not found for ID: {BookingId}.", bookingId);
                return new BookingResult("NOT_FOUND");
            }

            if (booking.bookingStatus != booking.status.DepositPending)
            {
                _logger.LogInformation("Booking with ID: {BookingId} is not in DepositPending status. Current status: {Status}.", bookingId, booking.bookingStatus);
                return new BookingResult("NOT_EXPIRED");
            }

            if (DateTime.UtcNow > booking.expiryDate.AddSeconds(-25) && booking.bookingStatus == booking.status.DepositPending)
            {
                _logger.LogInformation("Booking with ID: {BookingId} has expired. Updating status to Expired.", bookingId);
                booking.bookingStatus = booking.status.Expired;
                await _bookingRepository.UpdateAsync(booking);

                return new BookingResult("EXPIRED");
            }

            _logger.LogInformation("Booking with ID: {BookingId} is not expired. Current time: {CurrentTime}, Expiry time: {ExpiryTime}.", bookingId, DateTime.UtcNow, booking.expiryDate);
            return new BookingResult("NOT_EXPIRED");
        }


        public async Task MarkExpiredBookingsAsync()
        {
            var expiredBookings = await _bookingRepository.GetExpiredBookingsAsync(DateTime.UtcNow);

            _logger.LogInformation("Found {Count} expired bookings to mark as Expired.", expiredBookings.Count());
            foreach (var booking in expiredBookings)
            {
                booking.bookingStatus = booking.status.Expired;
                await _bookingRepository.UpdateAsync(booking);
            }
        }

        public async Task deleteOldExpiredBookingsAsync()
        {
            var oldExpiredBookings = await _bookingRepository.getOldExpiredBookingsAsync(DateTime.UtcNow.AddDays(-2));

            _logger.LogInformation("Found {Count} old expired bookings to delete.", oldExpiredBookings.Count());
            foreach (var booking in oldExpiredBookings)
            {
                await _bookingRepository.DeleteAsync(booking.Id!);
            }
        }

        public async Task<DateTime?> getExpiryTime(string bookingId)
        {
            var booking = await _bookingRepository.GetByIdAsync(bookingId);

            if (booking == null)
            {
                _logger.LogWarning("Booking not found for ID: {BookingId}.", bookingId);
                return null;
            }

            return booking.expiryDate;
        }


        public async Task deleteYearOldBookingsAsync()
        {
            var cutoffDate = DateTime.UtcNow.AddYears(-1);
            bool result = await _bookingRepository.deleteOldBookingsAsync(cutoffDate);

            _logger.LogInformation("Attempted to delete bookings older than {CutoffDate}. Success: {Result}.", cutoffDate, result);
            if (!result)
            {
                _logger.LogError("Failed to delete bookings older than {CutoffDate}.", cutoffDate);
                throw new Exception("Failed to delete year-old bookings.");
            }
        }

    }
}