
using System.Diagnostics;
using Grpc.Core;
using ServiceB;

namespace ServiceB.Services
{
    public interface ITicketAvailabilityService
    {
        Task<AvailabilityReply> GetAvailability(AvailabilityRequest request, ServerCallContext context);
        Task<OperationReply> ReleaseSeats(SeatRequest request, ServerCallContext context);
        Task<OperationReply> ReserveSeats(SeatRequest request, ServerCallContext context);
    }

    [DebuggerDisplay($"{{{nameof(GetDebuggerDisplay)}(),nq}}")]
    public class TicketAvailabilityService : TicketAvailability.TicketAvailabilityBase, ITicketAvailabilityService
    {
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

        public override Task<AvailabilityReply> GetAvailability(
            AvailabilityRequest request,
            ServerCallContext context)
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

        public override Task<OperationReply> ReserveSeats(
            SeatRequest request,
            ServerCallContext context)
        {
            if (!availableSeats.ContainsKey(request.ResourceId))
                throw new RpcException(new Status(StatusCode.NotFound, "Resource not found."));

            if (request.Seats <= 0)
                throw new RpcException(new Status(StatusCode.InvalidArgument, "Seats must be greater than zero."));

            if (availableSeats[request.ResourceId] < request.Seats)
            {
                return Task.FromResult(new OperationReply
                {
                    Success = false,
                    Message = "Not enough available seats.",
                    AvailableSeats = availableSeats[request.ResourceId]
                });
            }

            availableSeats[request.ResourceId] -= request.Seats;

            return Task.FromResult(new OperationReply
            {
                Success = true,
                Message = "Seats reserved successfully.",
                AvailableSeats = availableSeats[request.ResourceId]
            });
        }

        public override Task<OperationReply> ReleaseSeats(
            SeatRequest request,
            ServerCallContext context)
        {
            if (!availableSeats.ContainsKey(request.ResourceId))
                throw new RpcException(new Status(StatusCode.NotFound, "Resource not found."));

            if (request.Seats <= 0)
                throw new RpcException(new Status(StatusCode.InvalidArgument, "Seats must be greater than zero."));

            if (availableSeats[request.ResourceId] + request.Seats > capacities[request.ResourceId])
            {
                return Task.FromResult(new OperationReply
                {
                    Success = false,
                    Message = "Cannot release more seats than were reserved.",
                    AvailableSeats = availableSeats[request.ResourceId]
                });
            }

            availableSeats[request.ResourceId] += request.Seats;

            return Task.FromResult(new OperationReply
            {
                Success = true,
                Message = "Seats released successfully.",
                AvailableSeats = availableSeats[request.ResourceId]
            });
        }

        private string GetDebuggerDisplay()
        {
            return base.ToString() ?? nameof(TicketAvailabilityService);
        }
    }
}
