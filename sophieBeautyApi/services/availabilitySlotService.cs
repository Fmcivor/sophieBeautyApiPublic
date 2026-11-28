using sophieBeautyApi.Models;
using sophieBeautyApi.RepositoryInterfaces;
using sophieBeautyApi.ServiceInterfaces;

namespace sophieBeautyApi.services
{
    public class availablilitySlotService: IAvailabilitySlotService
    {

        private readonly IAvailabilitySlotRepository _availabilitySlotRepository;
        private readonly IBookingRepository _bookingRepository;
        private readonly ILogger<availablilitySlotService> _logger;

        public availablilitySlotService(IAvailabilitySlotRepository availabilitySlotRepository, IBookingRepository bookingRepository, ILogger<availablilitySlotService> logger)
        {
            this._availabilitySlotRepository = availabilitySlotRepository;
            this._bookingRepository = bookingRepository;
            this._logger = logger;
        }


        public async Task<IEnumerable<availablilitySlot>> getAll()
        {
            var availabilitySlots = await _availabilitySlotRepository.GetAllAsync();

            _logger.LogInformation($"Retrieved {availabilitySlots.Count()} availability slots from the repository.");

            return availabilitySlots;
        }


        public async Task<availablilitySlot?> create(availablilitySlot newSlot)
        {
            var existingSlots = await getSlotsByDate(DateTime.ParseExact(newSlot.date, "yyyy-MM-dd", System.Globalization.CultureInfo.InvariantCulture));
            _logger.LogInformation($"Retrieved {existingSlots.Count()} existing availability slots for the date {newSlot.date}.");
            // Check for overlapping slots
            if (existingSlots.Any())
            {
                foreach (var slot in existingSlots)
                {
                    if (!(newSlot.endTime < slot.startTime || newSlot.startTime > slot.endTime))
                    {
                        _logger.LogWarning($"Overlap detected: New slot ({newSlot.startTime} - {newSlot.endTime}) overlaps with existing slot ({slot.startTime} - {slot.endTime}).");
                        return null;  // Overlap detected
                    }
                }
            }

            _logger.LogInformation($"No overlap detected. Proceeding to create new availability slot for date {newSlot.date}.");
            return await _availabilitySlotRepository.CreateAsync(newSlot);
        }

        public async Task<bool> bookingWithinAvailabilitySlot(DateTime apptTime, int duration)
        {
            var ukZone = TimeZoneInfo.FindSystemTimeZoneById("GMT Standard Time");

            var bookingUkFullDate = TimeZoneInfo.ConvertTimeFromUtc(apptTime, ukZone);

            var slotsOnDate = await getSlotsByDate(bookingUkFullDate);

            if (slotsOnDate == null)
            {
                _logger.LogWarning($"No availability slots found for date {bookingUkFullDate.ToString("yyyy-MM-dd")}. Booking cannot be accommodated.");
                return false;
            }


            var bookingTime = bookingUkFullDate.TimeOfDay;
            var bookingEnd = bookingTime.Add(TimeSpan.FromMinutes(duration));

            bool withinSlot = false;

            foreach (availablilitySlot slot in slotsOnDate)
            {
                if (bookingTime >= slot.startTime && bookingTime <= slot.endTime)
                {
                    _logger.LogInformation($"Booking time {bookingTime} starts within the availability slot {slot.startTime} - {slot.endTime}.");
                    withinSlot = true;
                    break;
                }
            }

            if (withinSlot == false)
            {
                _logger.LogWarning($"Booking time {bookingTime} is not within any availability slots for date {bookingUkFullDate.ToString("yyyy-MM-dd")}. Booking cannot be accommodated.");
                return false;
            }

            var start = apptTime.Date;
            var end = start.AddDays(1);

            var existingBookings = await _bookingRepository.GetBookingsByDateAsync(start, end);
            var localZone = TimeZoneInfo.FindSystemTimeZoneById("GMT Standard Time");

            bool overlap = false;

            overlap = existingBookings.Any(b =>
            {
                TimeSpan existingStart = TimeZoneInfo.ConvertTimeFromUtc(b.appointmentDate, localZone).TimeOfDay;
                TimeSpan existingEnd = existingStart.Add(TimeSpan.FromMinutes(b.duration));
                return bookingTime < existingEnd && bookingEnd > existingStart && b.bookingStatus != booking.status.Expired;
            });

            if (overlap)
            {
                _logger.LogWarning($"Booking time {bookingTime} overlaps with an existing booking. Booking cannot be accommodated.");
                return false;
            }
            
            _logger.LogInformation($"Booking time {bookingTime} is valid and does not overlap with existing bookings. Booking can be accommodated.");
            return true;
        }

        public async Task<bool> delete(availablilitySlot slot)
        {
            _logger.LogInformation($"Attempting to delete availability slot for date {slot.date} from {slot.startTime} to {slot.endTime}.");
            return await _availabilitySlotRepository.DeleteAsync(slot);
        }


        public async Task<IEnumerable<TimeSpan>> getAvailableTimes(availableTimesRequest request)
        {

            var slots = await getSlotsByDate(request.date);

            var allTimes = new List<TimeSpan>();


            var start = request.date.Date;
            var end = start.AddDays(1);

            var bookingsOnDate = await _bookingRepository.GetBookingsByDateAsync(start, end);

            var localZone = TimeZoneInfo.FindSystemTimeZoneById("GMT Standard Time");

            _logger.LogInformation($"Retrieved {bookingsOnDate.Count()} bookings for date {request.date.ToString("yyyy-MM-dd")}.");
            _logger.LogInformation($"Checking availability for requested booking duration of {request.bookingDuration} minutes at {request.date.ToString("yyyy-MM-dd")}.");

            // check all availability slots
            foreach (availablilitySlot slot in slots)
            {
                for (TimeSpan i = slot.startTime; i <= slot.endTime; i = i.Add(TimeSpan.FromHours(0.5)))
                {
                    bool slotTaken = bookingsOnDate.Any(b =>
                    {
                        TimeSpan slotStart = i;
                        TimeSpan slotEnd = i.Add(TimeSpan.FromMinutes(request.bookingDuration));
                        TimeSpan existingStart = TimeZoneInfo.ConvertTimeFromUtc(b.appointmentDate, localZone).TimeOfDay;
                        TimeSpan existingEnd = existingStart.Add(TimeSpan.FromMinutes(b.duration));

                        if (slotStart < existingEnd && slotEnd > existingStart && b.bookingStatus != booking.status.Expired)
                        {
                            _logger.LogInformation($"Time slot {slotStart} - {slotEnd} is taken due to existing booking from {existingStart} to {existingEnd}.");
                            return true;
                        }
                        return false;
                    });

                    if (!slotTaken)
                    {
                        allTimes.Add(i);
                        _logger.LogInformation($"Time slot {i} is available.");
                    }
                }
            }

            return allTimes;

        }



        public async Task<IEnumerable<availablilitySlot>> getSlotsByDate(DateTime date)
        {
            _logger.LogInformation($"Retrieving availability slots for date {date.ToString("yyyy-MM-dd")}.");
            return await _availabilitySlotRepository.GetSlotsByDateAsync(date);
        }



        //dev only
        
        public async Task<bool> deleteAll()
        {
            _logger.LogInformation("Deleting all availability slots (dev only).");
            return await _availabilitySlotRepository.DeleteAllAsync();
        }



        public async Task deleteMonthOldAvailabilitySlotsAsync()
        {
            var cutoffDate = DateTime.UtcNow.AddMonths(-1);
            bool result = await _availabilitySlotRepository.deleteOldAvailabilitySlotsAsync(cutoffDate);

            _logger.LogInformation($"Deleting availability slots older than {cutoffDate.ToString("yyyy-MM-dd")}.");

            if (!result)
            {
                _logger.LogError("Failed to delete month-old availability slots.");
                throw new Exception("Failed to delete month-old availability slots.");
            }
        }



    }
}