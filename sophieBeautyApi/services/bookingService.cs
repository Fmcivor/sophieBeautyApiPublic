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

        public bookingService(IBookingRepository bookingRepository, IAvailabilitySlotService availabilitySlotService, ITreatmentService treatmentService,
        IEmailService emailService)
        {
            this._bookingRepository = bookingRepository;
            this._availabilityService = availabilitySlotService;
            this._treatmentService = treatmentService;
            this._emailService = emailService;
        }

        public async Task<IEnumerable<booking>> getAll()
        {
            var bookings = await _bookingRepository.GetAllAsync();


            var ukZone = TimeZoneInfo.FindSystemTimeZoneById("GMT Standard Time");
            foreach (var b in bookings)
            {
                b.appointmentDate = TimeZoneInfo.ConvertTimeFromUtc(b.appointmentDate, ukZone);
            }

            return bookings;
        }

        public async Task<IEnumerable<booking>> getAllConfirmedBookings()
        {
            var bookings = await _bookingRepository.GetAllConfirmedBookingsAsync();

            var ukZone = TimeZoneInfo.FindSystemTimeZoneById("GMT Standard Time");
            foreach (var b in bookings)
            {
                b.appointmentDate = TimeZoneInfo.ConvertTimeFromUtc(b.appointmentDate, ukZone);
            }

            return bookings;
        }

        public async Task<BookingResult> create(newBookingDTO newBooking)
        {
            var treatments = await _treatmentService.getListByIds(newBooking.treatmentIds);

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

            bool paid = false;
            if (newBooking.payByCard)
            {
                paid = true;
            }

            booking booking = new booking(newBooking.customerName, newBooking.appointmentDate, newBooking.email, treatmentNames, price,duration, newBooking.payByCard, paid, booking.status.DepositPending,newBooking.phoneNumber);

        

            bool withinAvailableTimeSlot = await _availabilityService.bookingWithinAvailabilitySlot(booking.appointmentDate, booking.duration);

            if (!withinAvailableTimeSlot)
            {
                return new BookingResult("TAKEN");
            }

            if (booking.cost < 2)
            {
                // expirytime doesn't matter due to status
                booking.bookingStatus = booking.status.Confirmed;
            }

            try
            {
                var created = await _bookingRepository.CreateAsync(booking);

                // Null check
                if (created == null)
                {
                    return new BookingResult("SERVER_ERROR");
                }

                return new BookingResult(created);
            }
            catch (Exception)
            {
                return new BookingResult("SERVER_ERROR");
            }
        }

        public async Task<BookingResult> createBookingAdmin(newBookingDTO newBooking)
        {
            var treatments = await _treatmentService.getListByIds(newBooking.treatmentIds);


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

            bool paid = false;
            if (newBooking.payByCard)
            {
                paid = true;
            }

            booking booking = new booking(newBooking.customerName, newBooking.appointmentDate, newBooking.email, treatmentNames, price,duration, newBooking.payByCard, paid, booking.status.Confirmed,newBooking.phoneNumber);

            booking.remainingPayment = booking.cost;

            bool withinAvailableTimeSlot = await _availabilityService.bookingWithinAvailabilitySlot(booking.appointmentDate, booking.duration);

            if (!withinAvailableTimeSlot)
            {
                return new BookingResult("TAKEN");
            }

            try
            {
                var created = await _bookingRepository.CreateAsync(booking);

                // Null check
                if (created == null)
                {
                    return new BookingResult("SERVER_ERROR");
                }

                // await _emailService.Send(created);

                return new BookingResult(created);
            }
            catch (Exception)
            {
                return new BookingResult("SERVER_ERROR");
            }


        
        }
        public async Task<booking?> getById(string id)
        {
            return await _bookingRepository.GetByIdAsync(id);
        }

        public async Task<bool> update(booking updatedBooking)
        {
            if (updatedBooking.Id == null)
            {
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
                return false;
            }

            if (booking.appointmentDate < DateTime.UtcNow)
            {
                return false;
            }

            return true;
        }

        public async Task<BookingResult> delete(string id)
        {

            var booking = await _bookingRepository.GetByIdAsync(id);

            if (booking == null)
            {
                return new BookingResult("NOT_FOUND");
            }

            if (booking.appointmentDate < DateTime.UtcNow && booking.bookingStatus == booking.status.Confirmed)
            {
                return new BookingResult("CANNOT_DELETE_CONFIRMED_BOOKING");
            }

            var succeeded = await _bookingRepository.DeleteAsync(id);

            if (!succeeded)
            {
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
                return new BookingResult("NOT_FOUND");
            }

            if (booking.bookingStatus != booking.status.DepositPending)
            {
                return new BookingResult("NOT_EXPIRED");
            }

            if (DateTime.UtcNow > booking.expiryDate.AddSeconds(-25) && booking.bookingStatus == booking.status.DepositPending)
            {
                booking.bookingStatus = booking.status.Expired;
                await _bookingRepository.UpdateAsync(booking);
                
                return new BookingResult("EXPIRED");
            }

            return new BookingResult("NOT_EXPIRED");
        }


        public async Task MarkExpiredBookingsAsync()
        {
            var expiredBookings = await _bookingRepository.GetExpiredBookingsAsync(DateTime.UtcNow);

            foreach (var booking in expiredBookings)
            {
                booking.bookingStatus = booking.status.Expired;
                await _bookingRepository.UpdateAsync(booking);
            }
        }

        public async Task deleteOldExpiredBookingsAsync()
        {
            var oldExpiredBookings = await _bookingRepository.getOldExpiredBookingsAsync(DateTime.UtcNow.AddDays(-2));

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
                return null;
            }

            return booking.expiryDate;
        }
        

        public async Task deleteYearOldBookingsAsync()
        {
            var cutoffDate = DateTime.UtcNow.AddYears(-1);
            bool result = await _bookingRepository.deleteOldBookingsAsync(cutoffDate);

            if (!result)
            {
                throw new Exception("Failed to delete year-old bookings.");
            }
        }
            
    }
}