
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;
using ServiceA.Models;
using ServiceB;
using Grpc.Core;
using System.Text.Json;

namespace ServiceA.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    [Authorize]
    public class BookingsController : ControllerBase
    {
        private static List<Booking> bookings = new();

        private readonly TicketAvailability.TicketAvailabilityClient _client;
        private readonly ServiceA.WebSockets.WebSocketManager _webSocketManager;

        public BookingsController(
            TicketAvailability.TicketAvailabilityClient client,
            ServiceA.WebSockets.WebSocketManager webSocketManager)
        {
            _client = client;
            _webSocketManager = webSocketManager;
        }

        private async Task NotifyAsync(
            int transactionId,
            string resourceId,
            string eventType)
        {
            try
            {
                var availability = await _client.GetAvailabilityAsync(
                    new AvailabilityRequest
                    {
                        ResourceId = resourceId
                    });

                var message = JsonSerializer.Serialize(new
                {
                    transactionId,
                    resourceId,
                    eventType,
                    remainingCapacity = availability.AvailableSeats
                });

                await _webSocketManager.NotifyResourceAsync(
                    resourceId,
                    message);
            }
            catch (RpcException)
            {
                // Notification failure must not undo a successful booking.
            }
        }

        [HttpGet]
        public IActionResult GetAllBookings()
        {
            return Ok(bookings);
        }

        [HttpGet("{id}")]
        public IActionResult GetBooking(int id)
        {
            var booking = bookings.FirstOrDefault(b => b.Id == id);

            if (booking == null)
                return NotFound("Booking not found.");

            return Ok(booking);
        }

        [HttpPost]
        public async Task<IActionResult> CreateBooking(Booking booking)
        {
            try
            {
                var result = await _client.ReserveSeatsAsync(
                    new SeatRequest
                    {
                        ResourceId = booking.ResourceId,
                        Seats = booking.Seats
                    });

                if (!result.Success)
                    return Conflict(result.Message);

                booking.Id = bookings.Count == 0
                    ? 1
                    : bookings.Max(b => b.Id) + 1;

                bookings.Add(booking);

                await NotifyAsync(booking.Id, booking.ResourceId, "created");

                return CreatedAtAction(
                    nameof(GetBooking),
                    new { id = booking.Id },
                    booking);
            }
            catch (RpcException ex)
            {
                return StatusCode(503, ex.Status.Detail);
            }
        }

        [HttpPut("{id}")]
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> UpdateBooking(
            int id, Booking updatedBooking)
        {
            var booking = bookings.FirstOrDefault(b => b.Id == id);

            if (booking == null)
                return NotFound("Booking not found.");

            try
            {
                string oldResourceId = booking.ResourceId;

                if (booking.ResourceId == updatedBooking.ResourceId)
                {
                    int difference = updatedBooking.Seats - booking.Seats;

                    if (difference > 0)
                    {
                        var result = await _client.ReserveSeatsAsync(
                            new SeatRequest
                            {
                                ResourceId = booking.ResourceId,
                                Seats = difference
                            });

                        if (!result.Success)
                            return Conflict(result.Message);
                    }
                    else if (difference < 0)
                    {
                        var result = await _client.ReleaseSeatsAsync(
                            new SeatRequest
                            {
                                ResourceId = booking.ResourceId,
                                Seats = -difference
                            });

                        if (!result.Success)
                            return Conflict(result.Message);
                    }
                }
                else
                {
                    var reserveResult = await _client.ReserveSeatsAsync(
                        new SeatRequest
                        {
                            ResourceId = updatedBooking.ResourceId,
                            Seats = updatedBooking.Seats
                        });

                    if (!reserveResult.Success)
                        return Conflict(reserveResult.Message);

                    var releaseResult = await _client.ReleaseSeatsAsync(
                        new SeatRequest
                        {
                            ResourceId = booking.ResourceId,
                            Seats = booking.Seats
                        });

                    if (!releaseResult.Success)
                        return Conflict(releaseResult.Message);
                }

                booking.CustomerName = updatedBooking.CustomerName;
                booking.ResourceId = updatedBooking.ResourceId;
                booking.Seats = updatedBooking.Seats;

                await NotifyAsync(booking.Id, oldResourceId, "updated");

                if (oldResourceId != booking.ResourceId)
                {
                    await NotifyAsync(
                        booking.Id,
                        booking.ResourceId,
                        "updated");
                }

                return Ok(booking);
            }
            catch (RpcException ex)
            {
                return StatusCode(503, ex.Status.Detail);
            }
        }

        [HttpDelete("{id}")]
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> DeleteBooking(int id)
        {
            var booking = bookings.FirstOrDefault(b => b.Id == id);

            if (booking == null)
                return NotFound("Booking not found.");

            try
            {
                var result = await _client.ReleaseSeatsAsync(
                    new SeatRequest
                    {
                        ResourceId = booking.ResourceId,
                        Seats = booking.Seats
                    });

                if (!result.Success)
                    return Conflict(result.Message);

                bookings.Remove(booking);

                await NotifyAsync(
                    booking.Id,
                    booking.ResourceId,
                    "cancelled");

                return NoContent();
            }
            catch (RpcException ex)
            {
                return StatusCode(503, ex.Status.Detail);
            }
        }

        [HttpGet("availability/{resourceId}")]
        public async Task<IActionResult> GetAvailability(string resourceId)
        {
            try
            {
                var result = await _client.GetAvailabilityAsync(
                    new AvailabilityRequest
                    {
                        ResourceId = resourceId
                    });

                return Ok(result);
            }
            catch (RpcException ex)
            {
                return StatusCode(503, ex.Status.Detail);
            }
        }
    }
}
