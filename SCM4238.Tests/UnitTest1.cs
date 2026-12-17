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
