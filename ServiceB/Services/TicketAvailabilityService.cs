
using Grpc.Core;
using ServiceB;

namespace ServiceB.Services
{
    public class TicketAvailabilityService : TicketAvailability.TicketAvailabilityBase
    {
        private static readonly object sync = new();

        private static readonly Dictionary<string, int> capacities = new()
        {
            { "4238-R1", 4258 },
            { "4238-R2", 4263 },
            { "4238-R3", 4268 }
        };

        private static readonly Dictionary<string, int> availableSeats = new()
        {
            { "4238-R1", 4258 },
            { "4238-R2", 4263 },
            { "4238-R3", 4268 }
        };

        // Tracks reserved seats using resource ID + transaction ID.
        private static readonly Dictionary<(string ResourceId, int TransactionId), int>
            reservations = new();

        public override Task<AvailabilityReply> GetAvailability(
            AvailabilityRequest request,
            ServerCallContext context)
        {
            lock (sync)
            {
                if (!availableSeats.ContainsKey(request.ResourceId))
                    throw new RpcException(new Status(StatusCode.NotFound, "Resource not found."));

                return Task.FromResult(new AvailabilityReply
                {
                    ResourceId = request.ResourceId,
                    TotalCapacity = capacities[request.ResourceId],
                    AvailableSeats = availableSeats[request.ResourceId]
                });
            }
        }

        public override Task<OperationReply> ReserveSeats(
            SeatRequest request,
            ServerCallContext context)
        {
            lock (sync)
            {
                if (!availableSeats.ContainsKey(request.ResourceId))
                    throw new RpcException(new Status(StatusCode.NotFound, "Resource not found."));

                if (request.Seats <= 0 || request.TransactionId <= 0)
                    throw new RpcException(new Status(StatusCode.InvalidArgument,
                        "Seats and transaction ID must be greater than zero."));

                int currentAvailable = availableSeats[request.ResourceId];

                if (currentAvailable < request.Seats)
                {
                    return Task.FromResult(new OperationReply
                    {
                        Success = false,
                        Message = "Not enough available seats.",
                        AvailableSeats = currentAvailable
                    });
                }

                var key = (request.ResourceId, request.TransactionId);

                availableSeats[request.ResourceId] -= request.Seats;

                reservations[key] = reservations.GetValueOrDefault(key) + request.Seats;

                return Task.FromResult(new OperationReply
                {
                    Success = true,
                    Message = "Seats reserved successfully.",
                    AvailableSeats = availableSeats[request.ResourceId]
                });
            }
        }

        public override Task<OperationReply> ReleaseSeats(
            SeatRequest request,
            ServerCallContext context)
        {
            lock (sync)
            {
                if (!availableSeats.ContainsKey(request.ResourceId))
                    throw new RpcException(new Status(StatusCode.NotFound, "Resource not found."));

                if (request.Seats <= 0 || request.TransactionId <= 0)
                    throw new RpcException(new Status(StatusCode.InvalidArgument,
                        "Seats and transaction ID must be greater than zero."));

                var key = (request.ResourceId, request.TransactionId);

                int reservedSeats = reservations.GetValueOrDefault(key);

                if (reservedSeats < request.Seats)
                {
                    return Task.FromResult(new OperationReply
                    {
                        Success = false,
                        Message = "No matching reservation or seats already released.",
                        AvailableSeats = availableSeats[request.ResourceId]
                    });
                }

                reservations[key] -= request.Seats;
                availableSeats[request.ResourceId] += request.Seats;

                if (reservations[key] == 0)
                    reservations.Remove(key);

                return Task.FromResult(new OperationReply
                {
                    Success = true,
                    Message = "Seats released successfully.",
                    AvailableSeats = availableSeats[request.ResourceId]
                });
            }
        }

        // Resets all resources to their initial capacities.
        public static void Reset()
        {
            lock (sync)
            {
                foreach (var resourceId in capacities.Keys)
                {
                    availableSeats[resourceId] = capacities[resourceId];
                }

                reservations.Clear();
            }
        }
    }
}
