using System.ComponentModel.DataAnnotations;
using ServiceA.Models;

namespace SCM4238.Tests;

public class BookingValidationTests
{
    [Theory]
    [InlineData(1, true)]
    [InlineData(2, true)]
    [InlineData(3, true)]
    [InlineData(0, false)]
    [InlineData(4, false)]
    [InlineData(-1, false)]
    public void Seats_Must_Be_Between_One_And_Three(
        int seats, bool expectedValid)
    {
        var booking = new Booking
        {
            CustomerName = "Test Customer",
            ResourceId = "4238-R1",
            Seats = seats
        };

        var results = new List<ValidationResult>();
        var context = new ValidationContext(booking);

        bool isValid = Validator.TryValidateObject(
            booking, context, results, true);

        Assert.Equal(expectedValid, isValid);
    }
}

public class BookingRequiredFieldsTests
{
    private static bool IsValid(Booking booking)
    {
        var results = new List<ValidationResult>();
        var context = new ValidationContext(booking);

        return Validator.TryValidateObject(
            booking, context, results, true);
    }

    [Fact]
    public void CustomerName_Is_Required()
    {
        var booking = new Booking
        {
            CustomerName = "",
            ResourceId = "4238-R1",
            Seats = 1
        };

        Assert.False(IsValid(booking));
    }

    [Theory]
    [InlineData(100, true)]
    [InlineData(101, false)]
    public void CustomerName_Must_Not_Exceed_100_Characters(
        int length, bool expectedValid)
    {
        var booking = new Booking
        {
            CustomerName = new string('A', length),
            ResourceId = "4238-R1",
            Seats = 1
        };

        Assert.Equal(expectedValid, IsValid(booking));
    }

    [Fact]
    public void ResourceId_Is_Required()
    {
        var booking = new Booking
        {
            CustomerName = "Test Customer",
            ResourceId = "",
            Seats = 1
        };

        Assert.False(IsValid(booking));
    }
}
