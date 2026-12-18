
extern alias ServiceBGrpc;
using Grpc.Core;
using GrpcServiceB = ServiceBGrpc::ServiceB;
using GrpcServices = ServiceBGrpc::ServiceB.Services;

namespace SCM4238.Tests;

public class GrpcAvailabilityTests
{
    private readonly GrpcServices.TicketAvailabilityService _service = new();

    [Fact]
    public async Task GetAvailability_Returns_Initial_Capacity()
    {
        GrpcServices.TicketAvailabilityService.Reset();

        var result = await _service.GetAvailability(
            new GrpcServiceB.AvailabilityRequest
            {
                ResourceId = "4238-R1"
            }, null!);

        Assert.Equal(4258, result.TotalCapacity);
        Assert.Equal(4258, result.AvailableSeats);
    }

    [Fact]
    public async Task Reserve_And_Release_Restore_Available_Seats()
    {
        GrpcServices.TicketAvailabilityService.Reset();
        int transactionId = 900001;

        var reserved = await _service.ReserveSeats(
            new GrpcServiceB.SeatRequest
            {
                ResourceId = "4238-R1",
                Seats = 2,
                TransactionId = transactionId
            }, null!);

        Assert.True(reserved.Success);
        Assert.Equal(4256, reserved.AvailableSeats);

        var released = await _service.ReleaseSeats(
            new GrpcServiceB.SeatRequest
            {
                ResourceId = "4238-R1",
                Seats = 2,
                TransactionId = transactionId
            }, null!);

        Assert.True(released.Success);
        Assert.Equal(4258, released.AvailableSeats);
    }

    [Fact]
    public async Task Insufficient_Capacity_Does_Not_Change_Availability()
    {
        GrpcServices.TicketAvailabilityService.Reset();
        int transactionId = 900002;

        var fullReservation = await _service.ReserveSeats(
            new GrpcServiceB.SeatRequest
            {
                ResourceId = "4238-R2",
                Seats = 4263,
                TransactionId = transactionId
            }, null!);

        Assert.True(fullReservation.Success);
        Assert.Equal(0, fullReservation.AvailableSeats);

        var rejected = await _service.ReserveSeats(
            new GrpcServiceB.SeatRequest
            {
                ResourceId = "4238-R2",
                Seats = 1,
                TransactionId = 900003
            }, null!);

        Assert.False(rejected.Success);
        Assert.Equal(0, rejected.AvailableSeats);

        var restored = await _service.ReleaseSeats(
            new GrpcServiceB.SeatRequest
            {
                ResourceId = "4238-R2",
                Seats = 4263,
                TransactionId = transactionId
            }, null!);

        Assert.True(restored.Success);
        Assert.Equal(4263, restored.AvailableSeats);
    }

    [Fact]
    public async Task Duplicate_Release_Is_Rejected_Without_Changing_Availability()
    {
        GrpcServices.TicketAvailabilityService.Reset();
        int transactionId = 900004;

        await _service.ReserveSeats(
            new GrpcServiceB.SeatRequest
            {
                ResourceId = "4238-R3",
                Seats = 2,
                TransactionId = transactionId
            }, null!);

        var firstRelease = await _service.ReleaseSeats(
            new GrpcServiceB.SeatRequest
            {
                ResourceId = "4238-R3",
                Seats = 2,
                TransactionId = transactionId
            }, null!);

        Assert.True(firstRelease.Success);

        var duplicateRelease = await _service.ReleaseSeats(
            new GrpcServiceB.SeatRequest
            {
                ResourceId = "4238-R3",
                Seats = 2,
                TransactionId = transactionId
            }, null!);

        Assert.False(duplicateRelease.Success);
        Assert.Equal(4268, duplicateRelease.AvailableSeats);
    }

    [Fact]
    public async Task Unknown_Resource_Returns_NotFound()
    {
        GrpcServices.TicketAvailabilityService.Reset();

        var exception = await Assert.ThrowsAsync<RpcException>(() =>
            _service.GetAvailability(
                new GrpcServiceB.AvailabilityRequest
                {
                    ResourceId = "INVALID"
                }, null!));

        Assert.Equal(StatusCode.NotFound, exception.StatusCode);
    }

    [Fact]
    public async Task Invalid_Reservation_Returns_InvalidArgument()
    {
        GrpcServices.TicketAvailabilityService.Reset();

        var exception = await Assert.ThrowsAsync<RpcException>(() =>
            _service.ReserveSeats(
                new GrpcServiceB.SeatRequest
                {
                    ResourceId = "4238-R1",
                    Seats = 0,
                    TransactionId = 900005
                }, null!));

        Assert.Equal(StatusCode.InvalidArgument, exception.StatusCode);
    }

    [Fact]
    public async Task Reset_Restores_Initial_Capacity_And_Clears_Reservations()
    {
        int transactionId = 900006;

        GrpcServices.TicketAvailabilityService.Reset();

        var reserved = await _service.ReserveSeats(
            new GrpcServiceB.SeatRequest
            {
                ResourceId = "4238-R1",
                Seats = 2,
                TransactionId = transactionId
            }, null!);

        Assert.True(reserved.Success);
        Assert.Equal(4256, reserved.AvailableSeats);

        GrpcServices.TicketAvailabilityService.Reset();

        var availability = await _service.GetAvailability(
            new GrpcServiceB.AvailabilityRequest
            {
                ResourceId = "4238-R1"
            }, null!);

        Assert.Equal(4258, availability.TotalCapacity);
        Assert.Equal(4258, availability.AvailableSeats);

        var oldRelease = await _service.ReleaseSeats(
            new GrpcServiceB.SeatRequest
            {
                ResourceId = "4238-R1",
                Seats = 2,
                TransactionId = transactionId
            }, null!);

        Assert.False(oldRelease.Success);
        Assert.Equal(4258, oldRelease.AvailableSeats);
    }
}
