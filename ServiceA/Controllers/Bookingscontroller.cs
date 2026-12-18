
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
        private static readonly List<Booking> bookings = new();
        private static int _nextId = 0;

        private readonly TicketAvailability.TicketAvailabilityClient _client;
        private readonly ServiceA.WebSockets.WebSocketManager _webSocketManager;

        public BookingsController(
            TicketAvailability.TicketAvailabilityClient client,
            ServiceA.WebSockets.WebSocketManager webSocketManager)
        {
            _client = client;
            _webSocketManager = webSocketManager;
        }

        private IActionResult MapRpcError(RpcException ex) =>
            ex.StatusCode switch
            {
                Grpc.Core.StatusCode.NotFound => NotFound(ex.Status.Detail),
                Grpc.Core.StatusCode.InvalidArgument => BadRequest(ex.Status.Detail),
                _ => StatusCode(503, ex.Status.Detail)
            };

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

        private async Task CompensateReservationAsync(
            string resourceId,
            int seats,
            int transactionId)
        {
            try
            {
                await _client.ReleaseSeatsAsync(new SeatRequest
                {
                    ResourceId = resourceId,
                    Seats = seats,
                    TransactionId = transactionId
                });
            }
            catch (RpcException)
            {
                // Best-effort compensation.
            }
        }

        [ProducesResponseType(StatusCodes.Status200OK)]
        [HttpGet]
        public IActionResult GetAllBookings()
        {
            return Ok(bookings);
        }

        [ProducesResponseType(StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        [HttpGet("{id}")]
        public IActionResult GetBooking(int id)
        {
            var booking = bookings.FirstOrDefault(b => b.Id == id);

            if (booking == null)
                return NotFound("Booking not found.");

            return Ok(booking);
        }

        [ProducesResponseType(StatusCodes.Status201Created)]
        [ProducesResponseType(StatusCodes.Status400BadRequest)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        [ProducesResponseType(StatusCodes.Status409Conflict)]
        [ProducesResponseType(StatusCodes.Status503ServiceUnavailable)]
        [HttpPost]
        public async Task<IActionResult> CreateBooking(Booking booking)
        {
            booking.Id = Interlocked.Increment(ref _nextId);

            try
            {
                var result = await _client.ReserveSeatsAsync(
                    new SeatRequest
                    {
                        ResourceId = booking.ResourceId,
                        Seats = booking.Seats,
                        TransactionId = booking.Id
                    });

                if (!result.Success)
                    return Conflict(result.Message);

                bookings.Add(booking);

                await NotifyAsync(
                    booking.Id,
                    booking.ResourceId,
                    "created");

                return CreatedAtAction(
                    nameof(GetBooking),
                    new { id = booking.Id },
                    booking);
            }
            catch (RpcException ex)
            {
                return MapRpcError(ex);
            }
        }

        [ProducesResponseType(StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status400BadRequest)]
        [ProducesResponseType(StatusCodes.Status403Forbidden)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        [ProducesResponseType(StatusCodes.Status409Conflict)]
        [ProducesResponseType(StatusCodes.Status503ServiceUnavailable)]
        [HttpPut("{id}")]
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> UpdateBooking(
            int id,
            Booking updatedBooking)
        {
            var booking = bookings.FirstOrDefault(b => b.Id == id);

            if (booking == null)
                return NotFound("Booking not found.");

            string oldResourceId = booking.ResourceId;
            int oldSeats = booking.Seats;
            bool resourceChanged = oldResourceId != updatedBooking.ResourceId;
            bool newReservationMade = false;

            try
            {
                if (!resourceChanged)
                {
                    int difference = updatedBooking.Seats - oldSeats;

                    if (difference > 0)
                    {
                        var result = await _client.ReserveSeatsAsync(
                            new SeatRequest
                            {
                                ResourceId = oldResourceId,
                                Seats = difference,
                                TransactionId = booking.Id
                            });

                        if (!result.Success)
                            return Conflict(result.Message);
                    }
                    else if (difference < 0)
                    {
                        var result = await _client.ReleaseSeatsAsync(
                            new SeatRequest
                            {
                                ResourceId = oldResourceId,
                                Seats = -difference,
                                TransactionId = booking.Id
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
                            Seats = updatedBooking.Seats,
                            TransactionId = booking.Id
                        });

                    if (!reserveResult.Success)
                        return Conflict(reserveResult.Message);

                    newReservationMade = true;

                    OperationReply releaseResult;

                    try
                    {
                        releaseResult = await _client.ReleaseSeatsAsync(
                            new SeatRequest
                            {
                                ResourceId = oldResourceId,
                                Seats = oldSeats,
                                TransactionId = booking.Id
                            });
                    }
                    catch (RpcException)
                    {
                        newReservationMade = false;
                        await CompensateReservationAsync(
                            updatedBooking.ResourceId,
                            updatedBooking.Seats,
                            booking.Id);
                        throw;
                    }

                    if (!releaseResult.Success)
                    {
                        await CompensateReservationAsync(
                            updatedBooking.ResourceId,
                            updatedBooking.Seats,
                            booking.Id);

                        return Conflict(releaseResult.Message);
                    }

                    newReservationMade = false;
                }

                booking.CustomerName = updatedBooking.CustomerName;
                booking.ResourceId = updatedBooking.ResourceId;
                booking.Seats = updatedBooking.Seats;

                await NotifyAsync(
                    booking.Id,
                    oldResourceId,
                    "updated");

                if (resourceChanged)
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
                if (resourceChanged && newReservationMade)
                {
                    await CompensateReservationAsync(
                        updatedBooking.ResourceId,
                        updatedBooking.Seats,
                        booking.Id);
                }

                return MapRpcError(ex);
            }
        }

        [ProducesResponseType(StatusCodes.Status204NoContent)]
        [ProducesResponseType(StatusCodes.Status403Forbidden)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        [ProducesResponseType(StatusCodes.Status409Conflict)]
        [ProducesResponseType(StatusCodes.Status503ServiceUnavailable)]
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
                        Seats = booking.Seats,
                        TransactionId = booking.Id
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
                return MapRpcError(ex);
            }
        }

        [ProducesResponseType(StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status400BadRequest)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        [ProducesResponseType(StatusCodes.Status503ServiceUnavailable)]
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
                return MapRpcError(ex);
            }
        }
    }
}
