using System.IO.Pipelines;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.Mvc;
using MongoDB.Driver;
using MongoDB.Driver.Search;
using sophieBeautyApi.Models;
using sophieBeautyApi.ServiceInterfaces;
using sophieBeautyApi.services;

namespace sophieBeautyApi.Controllers
{
    [ApiController]
    [Route("[controller]")]
    public class bookingController : ControllerBase
    {
        private readonly IBookingService _bookingService;
        private readonly IPaymentService _paymentService;

        private readonly IEmailService _emailService;

        private readonly ILogger<bookingController> _logger;




        public bookingController(IBookingService bookingService, IPaymentService paymentService, IEmailService emailService, ILogger<bookingController> logger)
        {
            this._bookingService = bookingService;
            this._paymentService = paymentService;
            this._emailService = emailService;
            this._logger = logger;
        }


        [Authorize]
        [HttpGet("Allbookings")]
        public async Task<ActionResult> getAll()
        {
            _logger.LogInformation("ROUTE ENTERED: get all bookings");
            var bookings = await _bookingService.getAll();

            return Ok(bookings);
        }

        [Authorize]
        [HttpGet("allConfirmedBookings")]
        public async Task<ActionResult> getAllConfirmedBookings()
        {
            _logger.LogInformation("ROUTE ENTERED: get all confirmed bookings");

            var bookings = await _bookingService.getAllConfirmedBookings();

            return Ok(bookings);
        }

        [HttpPost("Create")]
        public async Task<ActionResult> create([FromBody] newBookingDTO newBooking)
        {

            _logger.LogInformation("ROUTE ENTERED: create booking");

            if (!ModelState.IsValid)
            {
                return BadRequest(ModelState);
            }


            var result = await _bookingService.create(newBooking);

            if (result.IsSuccess == false)
            {
                switch (result.Error)
                {
                    case "INVALID_TREATMENTS":
                        return BadRequest("One or more selected treatments are invalid.");
                    case "TAKEN":
                        return BadRequest("TAKEN, Sorry the booking slot has already been taken");
                    case "NO_SLOT":
                        return BadRequest("There is no availability slot for the time chosen");
                    case "SERVER_ERROR":
                        return StatusCode(500, "An error occurred while creating the booking");
                    default:
                        return StatusCode(500, "An unexpected error occurred");
                }
            }

            if (result.Booking == null)
            {
                return StatusCode(500, "An error occurred when creating the booking");
            }

            booking createdBooking = result.Booking;
            //remove 25 seconds from expiray time

            // determine if booking requires deposit
            var ukZone = TimeZoneInfo.FindSystemTimeZoneById("GMT Standard Time");

            if (createdBooking.bookingStatus == booking.status.Confirmed)
            {

                createdBooking.appointmentDate = TimeZoneInfo.ConvertTimeFromUtc(createdBooking.appointmentDate, ukZone);

                await _emailService.Send(createdBooking);
                return CreatedAtAction(nameof(create), new { booking = createdBooking, clientSecret = (string?)null });
            }


            string? clientSecret = await _paymentService.CreatePaymentIntent(createdBooking);


            if (clientSecret == null)
            {
                return StatusCode(500, "An error occurred generating a Stripe payment intent");
            }

            createdBooking.expiryDate = result.Booking.expiryDate.AddSeconds(-60);
            createdBooking.appointmentDate = TimeZoneInfo.ConvertTimeFromUtc(createdBooking.appointmentDate, ukZone);

            // return CreatedAtAction(nameof(create), result.Booking.Id);
            return CreatedAtAction(nameof(create), new { booking = createdBooking, clientSecret = clientSecret });
        }


        [Authorize]
        [HttpPost("Create-Admin")]
        public async Task<ActionResult> createAdmin([FromBody] newBookingDTO newBooking)
        {

            _logger.LogInformation("ROUTE ENTERED: create booking admin");


            if (!ModelState.IsValid)
            {
                return BadRequest(ModelState);
            }


            var result = await _bookingService.createBookingAdmin(newBooking);

            if (result.IsSuccess == false)
            {
                switch (result.Error)
                {
                    case "INVALID_TREATMENTS":
                        return BadRequest("One or more selected treatments are invalid.");
                    case "TAKEN":
                        return BadRequest("TAKEN, Sorry the booking slot has already been taken");
                    case "NO_SLOT":
                        return BadRequest("There is no availability slot for the time chosen");
                    case "SERVER_ERROR":
                        return StatusCode(500, "An error occurred while creating the booking");
                    default:
                        return StatusCode(500, "An unexpected error occurred");
                }
            }

            if (result.Booking == null)
            {
                return StatusCode(500, "An error occurred when creating the booking");
            }



            // return CreatedAtAction(nameof(create), result.Booking.Id);
            return CreatedAtAction(nameof(create), result.Booking);
        }


        [Authorize]
        [HttpPut("Update")]
        public async Task<ActionResult> update([FromBody] booking updatedbooking)
        {
            _logger.LogInformation("ROUTE ENTERED: update booking");
            if (!ModelState.IsValid)
            {
                return BadRequest(ModelState);
            }

            bool succeeded = await _bookingService.update(updatedbooking);

            if (!succeeded)
            {
                return StatusCode(500, "An internal error occurred while updating the booking.");
            }

            return Ok();
        }

        [Authorize]
        [HttpDelete("Delete/{id}")]
        public async Task<ActionResult> delete(string id)
        {

            _logger.LogInformation("ROUTE ENTERED: delete booking");

            if (string.IsNullOrEmpty(id))
            {
                return BadRequest("Id is required.");
            }

            var result = await _bookingService.delete(id);

            if (result.IsSuccess == false)
            {
                switch (result.Error)
                {
                    case "NOT_FOUND":
                        return NotFound("Booking not found");
                    case "CANNOT_DELETE_CONFIRMED_BOOKING":
                        return BadRequest("Cannot delete a archive booking that has already been confirmed");
                    default:
                        return StatusCode(500, "An unexpected error occurred");
                }
            }

            return NoContent();
        }

        [Authorize]
        [HttpGet("canDelete/{id}")]
        public async Task<ActionResult<bool>> canDelete(string id)
        {
            _logger.LogInformation("ROUTE ENTERED: can delete booking");

            if (string.IsNullOrEmpty(id))
            {
                return BadRequest("Id is required.");
            }

            var result = await _bookingService.userCanDeleteBooking(id);

            if (result == false)
            {
                return Ok(false);
            }

            return Ok(true);
        }


        [HttpPost("expired")]
        public async Task<ActionResult<bool>> isExpired([FromBody] String bookingId)
        {
            _logger.LogInformation("ROUTE ENTERED: is booking expired");


            var result = await _bookingService.isBookingExpired(bookingId);

            switch (result.Error)
            {
                case "NOT_FOUND":
                    return NotFound("Booking not found");
                case "EXPIRED":
                    return Ok(true);
                default:
                    return Ok(false);
            }
        }


        [HttpGet("{bookingId}/bookingStatus")]
        public async Task<ActionResult> bookingStatus(string bookingId)
        {
            _logger.LogInformation("ROUTE ENTERED: booking status");

            var booking = await _bookingService.getById(bookingId);

            if (booking == null)
            {
                return NotFound("Booking not found");
            }

            if (booking.bookingStatus == booking.status.Confirmed)
            {
                return Ok(new { status = "Confirmed" });
            }
            else if (booking.expiryDate < DateTime.UtcNow)
            {
                await _bookingService.MarkExpiredBookingsAsync();
                return Ok(new { status = "Expired" });
            }
            return Ok(new { status = "Pending" });


        }


        [HttpGet("{bookingId}/canRetryPayment")]
        public async Task<ActionResult<bool>> canRetryPayment(string bookingId)
        {
            _logger.LogInformation("ROUTE ENTERED: can retry payment");

            var b = await _bookingService.getById(bookingId);

            if (b == null)
            {
                return NotFound("Booking not found");
            }

            bool canRetry = false;

            if (b.expiryDate > DateTime.UtcNow && b.bookingStatus != booking.status.Confirmed && b.bookingStatus != booking.status.Expired)
            {
                canRetry = true;
            }




            return Ok(canRetry);
        }


        [HttpPut("{bookingId}/markExpired")]
        public async Task<ActionResult> markExpired(string bookingId)
        {
            _logger.LogInformation("ROUTE ENTERED: mark booking expired");

            await _bookingService.MarkExpiredBookingsAsync();

            return Ok();
        }

        [HttpGet("{bookingId}/expiryTime")]
        public async Task<ActionResult> getExpiryTime(String bookingId)
        {
            _logger.LogInformation("ROUTE ENTERED: get expiry time");

            var expiryTime = await _bookingService.getExpiryTime(bookingId);
            if (expiryTime == null)
            {
                return NotFound("Booking not found");
            }

            expiryTime = expiryTime.Value.AddSeconds(-25);
            return Ok(expiryTime);

        }

    }
}