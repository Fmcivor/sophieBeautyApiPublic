using System.Net;
using System.Net.Mail;
using System.Security.Cryptography;
using System.Text;
using Azure;
using Azure.Communication.Email;
using Microsoft.AspNetCore.Cryptography.KeyDerivation;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.Identity;
using MongoDB.Driver;
using sophieBeautyApi.Models;
using sophieBeautyApi.ServiceInterfaces;

namespace sophieBeautyApi.services
{
    public class emailService : IEmailService
    {

        private readonly IConfiguration _config;
        private readonly ILogger<emailService> _logger;

        public emailService(IConfiguration config, ILogger<emailService> logger)
        {
            _config = config;
            _logger = logger;
        }

        public async Task Send(booking newBooking)
        {
            try
            {
                var client = new EmailClient(_config["AzureEmailConnString"]);


                _logger.LogInformation("Sending booking confirmation email to {Email} for booking ID {BookingId}.", newBooking.email, newBooking.Id);
                var filePath = Path.Combine(AppContext.BaseDirectory, "BookingConfirmation.html");
                string htmlBody = File.ReadAllText(filePath);

                var ukZone = TimeZoneInfo.FindSystemTimeZoneById("GMT Standard Time");
                var treatmentTime = TimeZoneInfo.ConvertTimeFromUtc(newBooking.appointmentDate, ukZone);
                string formattedDate = treatmentTime.ToString("dd/MM/yyyy HH:mm");

                string treatmentHtml = "";

                foreach (var treatment in newBooking.treatmentNames)
                {
                    treatmentHtml += "<div>" + treatment + "</div>";
                }

                htmlBody = htmlBody.Replace("{{customer_name}}", newBooking.customerName);
                htmlBody = htmlBody.Replace("{{service_name}}", treatmentHtml);
                htmlBody = htmlBody.Replace("{{start_datetime}}", formattedDate);
                htmlBody = htmlBody.Replace("{{price}}", "£" + newBooking.remainingPayment.ToString());
                htmlBody = htmlBody.Replace("{{duration}}", newBooking.duration.ToString() + " Minutes");
                htmlBody = htmlBody.Replace("{{payment_method}}", "Cash");
                htmlBody = htmlBody.Replace("{{contact_url}}", "mailto:" + "info@beautybysophieee.com");

                var emailMessage = new EmailMessage(
                    senderAddress: "DoNotReply@shapedbysophiee.com",
                    content: new EmailContent("Booking Confirmation - " + newBooking.customerName + " - " + formattedDate)
                    {
                        PlainText = @"Your booking at shaped by sophiee was successful",
                        Html = htmlBody
                    },
                    recipients: new EmailRecipients(new List<EmailAddress>
                    {
                        new EmailAddress(newBooking.email)
                    }));

                _logger.LogInformation("Email message prepared for {Email}. Sending now...", newBooking.email);
                EmailSendOperation emailSendOperation = client.Send(
                    WaitUntil.Started,
                    emailMessage);

                await notifyNewBooking(newBooking);


            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error sending booking confirmation email for booking ID {BookingId} to {Email}.", newBooking.Id, newBooking.email);
                Console.WriteLine("Azure Email Error: " + ex.Message);
                if (ex.InnerException != null)
                    Console.WriteLine(ex.InnerException.Message);
            }
        }


        public async Task sendCancellation(booking cancelledBooking)
        {
            try
            {
                var client = new EmailClient(_config["AzureEmailConnString"]);

                _logger.LogInformation("Sending booking cancellation email to {Email} for booking ID {BookingId}.", cancelledBooking.email, cancelledBooking.Id);

                var filePath = Path.Combine(AppContext.BaseDirectory, "bookingCancelled.html");
                string htmlBody = File.ReadAllText(filePath);

                var ukZone = TimeZoneInfo.FindSystemTimeZoneById("GMT Standard Time");
                var treatmentTime = TimeZoneInfo.ConvertTimeFromUtc(cancelledBooking.appointmentDate, ukZone);
                string formattedDate = treatmentTime.ToString("dd/MM/yyyy HH:mm");

                string treatmentHtml = "";

                foreach (var treatment in cancelledBooking.treatmentNames)
                {
                    treatmentHtml += "<div>" + treatment + "</div>";
                }

                htmlBody = htmlBody.Replace("{{customer_name}}", cancelledBooking.customerName);
                htmlBody = htmlBody.Replace("{{service_name}}", treatmentHtml);
                htmlBody = htmlBody.Replace("{{start_datetime}}", formattedDate);
                htmlBody = htmlBody.Replace("{{price}}", "£" + cancelledBooking.remainingPayment.ToString());
                htmlBody = htmlBody.Replace("{{duration}}", cancelledBooking.duration.ToString() + " Minutes");
                htmlBody = htmlBody.Replace("{{payment_method}}", "Cash");
                htmlBody = htmlBody.Replace("{{contact_url}}", "mailto:" + "info@beautybysophieee.com");

                var emailMessage = new EmailMessage(
                    senderAddress: "DoNotReply@shapedbysophiee.com",
                    content: new EmailContent("Booking Cancellation - " + cancelledBooking.customerName + " - " + formattedDate)
                    {
                        PlainText = @"Your booking at shaped by sophiee was successful",
                        Html = htmlBody
                    },
                    recipients: new EmailRecipients(new List<EmailAddress>
                    {
                        new EmailAddress(cancelledBooking.email)
                    }));

                _logger.LogInformation("Sending booking cancellation email to {Email} for booking ID {BookingId}.", cancelledBooking.email, cancelledBooking.Id);

                EmailSendOperation emailSendOperation = await client.SendAsync(
                    WaitUntil.Started,
                    emailMessage);


            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error sending booking cancellation email for booking ID {BookingId} to {Email}.", cancelledBooking.Id, cancelledBooking.email);
                Console.WriteLine("Azure Email Error: " + ex.Message);
                if (ex.InnerException != null)
                    Console.WriteLine(ex.InnerException.Message);
            }

        }

        public async Task sendReminder(booking booking)
        {
            try
            {
                var client = new EmailClient(_config["AzureEmailConnString"]);

                _logger.LogInformation("Sending booking reminder email to {Email} for booking ID {BookingId}.", booking.email, booking.Id);
                var filePath = Path.Combine(AppContext.BaseDirectory, "bookingReminder.html");
                string htmlBody = File.ReadAllText(filePath);

                var ukZone = TimeZoneInfo.FindSystemTimeZoneById("GMT Standard Time");
                var treatmentTime = TimeZoneInfo.ConvertTimeFromUtc(booking.appointmentDate, ukZone);
                string formattedDate = treatmentTime.ToString("dd/MM/yyyy HH:mm");

                string treatmentHtml = "";

                foreach (var treatment in booking.treatmentNames)
                {
                    treatmentHtml += "<div>" + treatment + "</div>";
                }

                htmlBody = htmlBody.Replace("{{customer_name}}", booking.customerName);
                htmlBody = htmlBody.Replace("{{service_name}}", treatmentHtml);
                htmlBody = htmlBody.Replace("{{start_datetime}}", formattedDate);
                htmlBody = htmlBody.Replace("{{price}}", "£" + booking.remainingPayment.ToString());
                htmlBody = htmlBody.Replace("{{duration}}", booking.duration.ToString() + " Minutes");
                htmlBody = htmlBody.Replace("{{payment_method}}", "Cash");
                htmlBody = htmlBody.Replace("{{contact_url}}", "mailto:" + "info@beautybysophieee.com");

                var emailMessage = new EmailMessage(
                    senderAddress: "DoNotReply@shapedbysophiee.com",
                    content: new EmailContent("Booking Reminder - " + booking.customerName + " - " + formattedDate)
                    {
                        PlainText = @"Reminder for your upcoming appointment at shaped by sophiee on the " + formattedDate,
                        Html = htmlBody
                    },
                    recipients: new EmailRecipients(new List<EmailAddress>
                    {
                        new EmailAddress(booking.email)
                    }));


                _logger.LogInformation("Sending booking reminder email to {Email} for booking ID {BookingId}.", booking.email, booking.Id);
                EmailSendOperation emailSendOperation = await client.SendAsync(
                    WaitUntil.Started,
                    emailMessage);

            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error sending booking reminder email for booking ID {BookingId} to {Email}.", booking.Id, booking.email);
                Console.WriteLine("Azure Email Error: " + ex.Message);
                if (ex.InnerException != null)
                    Console.WriteLine(ex.InnerException.Message);
            }
        }

        public async Task notifyNewBooking(booking newBooking)
        {
            try
            {
                var client = new EmailClient(_config["AzureEmailConnString"]);

                _logger.LogInformation("Sending new booking notification email for booking ID {BookingId}.", newBooking.Id);
                var filePath = Path.Combine(AppContext.BaseDirectory, "bookingNotification.html");
                string htmlBody = File.ReadAllText(filePath);

                var ukZone = TimeZoneInfo.FindSystemTimeZoneById("GMT Standard Time");
                var treatmentTime = TimeZoneInfo.ConvertTimeFromUtc(newBooking.appointmentDate, ukZone);
                string formattedDate = treatmentTime.ToString("dd/MM/yyyy HH:mm");

                string treatmentHtml = "";

                foreach (var treatment in newBooking.treatmentNames)
                {
                    treatmentHtml += "<div>" + treatment + "</div>";
                }

                htmlBody = htmlBody.Replace("{{customer_name}}", newBooking.customerName);
                htmlBody = htmlBody.Replace("{{service_name}}", treatmentHtml);
                htmlBody = htmlBody.Replace("{{start_datetime}}", formattedDate);
                htmlBody = htmlBody.Replace("{{price}}", "£" + newBooking.remainingPayment.ToString());
                htmlBody = htmlBody.Replace("{{duration}}", newBooking.duration.ToString() + " Minutes");
                htmlBody = htmlBody.Replace("{{payment_method}}", "Cash");
                htmlBody = htmlBody.Replace("{{contact_url}}", "mailto:" + "info@beautybysophieee.com");

                var emailMessage = new EmailMessage(
                    senderAddress: "DoNotReply@shapedbysophiee.com",
                    content: new EmailContent("New Booking - " + newBooking.customerName + " - " + formattedDate)
                    {
                        PlainText = @"New Booking made by " + newBooking.customerName,
                        Html = htmlBody
                    },
                    recipients: new EmailRecipients(new List<EmailAddress>
                    {
                        new EmailAddress("info@beautybysophieee.com")
                    }));

                _logger.LogInformation("Sending new booking notification email for booking ID {BookingId}.", newBooking.Id);

                EmailSendOperation emailSendOperation = await client.SendAsync(
                    WaitUntil.Started,
                    emailMessage);


            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error sending new booking notification email for booking ID {BookingId}.", newBooking.Id);
                Console.WriteLine("Azure Email Error: " + ex.Message);
                if (ex.InnerException != null)
                    Console.WriteLine(ex.InnerException.Message);
            }
        }

    }
}
