using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging;
using Moq;
using sophieBeautyApi;
using sophieBeautyApi.Controllers;
using sophieBeautyApi.Models;
using sophieBeautyApi.RepositoryInterfaces;
using sophieBeautyApi.ServiceInterfaces;
using sophieBeautyApi.services;

public class BookingControllerTests
{
    [Fact]
    public async Task getAllConfirmedBookings_ReturnsWinterAndSummerAppointmentsInUkWallTime()
    {
        var winterAppointmentUtc = new DateTime(2026, 1, 15, 10, 0, 0, DateTimeKind.Utc);
        var summerAppointmentUtc = new DateTime(2026, 7, 15, 9, 0, 0, DateTimeKind.Utc);
        var bookings = new[]
        {
            MakeBooking("winter", winterAppointmentUtc),
            MakeBooking("summer", summerAppointmentUtc)
        };

        var bookingRepository = new Mock<IBookingRepository>();
        bookingRepository
            .Setup(repository => repository.GetAllConfirmedBookingsAsync())
            .ReturnsAsync(bookings);

        var bookingService = new bookingService(
            bookingRepository.Object,
            Mock.Of<IAvailabilitySlotService>(),
            Mock.Of<ITreatmentService>(),
            Mock.Of<IEmailService>(),
            Mock.Of<ILogger<bookingService>>());

        var controller = new bookingController(
            bookingService,
            Mock.Of<IPaymentService>(),
            Mock.Of<IEmailService>(),
            Mock.Of<ILogger<bookingController>>());

        var actionResult = await controller.getAllConfirmedBookings();

        var okResult = Assert.IsType<OkObjectResult>(actionResult);
        var returnedBookings = Assert.IsAssignableFrom<IEnumerable<booking>>(okResult.Value);
        var returnedWinterBooking = Assert.Single(returnedBookings, booking => booking.Id == "winter");
        var returnedSummerBooking = Assert.Single(returnedBookings, booking => booking.Id == "summer");

        Assert.Equal(new DateTime(2026, 1, 15, 10, 0, 0), returnedWinterBooking.appointmentDate);
        Assert.Equal(DateTimeKind.Unspecified, returnedWinterBooking.appointmentDate.Kind);
        Assert.Equal(new DateTime(2026, 7, 15, 10, 0, 0), returnedSummerBooking.appointmentDate);
        Assert.Equal(DateTimeKind.Unspecified, returnedSummerBooking.appointmentDate.Kind);
        bookingRepository.Verify(repository => repository.GetAllConfirmedBookingsAsync(), Times.Once);
    }

    private static booking MakeBooking(string id, DateTime appointmentDate) => new(
        customerName: "Sophie Test",
        appointmentDate: appointmentDate,
        email: "test@test.com",
        treatmentNames: new List<string> { "facial" },
        cost: 50,
        duration: 60,
        payByCard: false,
        paid: false,
        bookingStatus: booking.status.Confirmed,
        phoneNumber: "07709797855")
    {
        Id = id
    };
}
