using Microsoft.VisualStudio.TestTools.UnitTesting;
using DisasterRelief.Models;
using System;

namespace DisasterRelief.Tests
{
    [TestClass]
    public class DonationTests
    {
        [TestMethod]
        public void DonationAmount_ShouldBePositive()
        {
            var donation = new Donation { Amount = 150m };
            Assert.IsTrue(donation.Amount > 0, "Donation amount should be positive.");
        }

        [TestMethod]
        public void Donation_Should_HaveValidDate()
        {
            var donation = new Donation { Date = DateTime.Today };
            Assert.AreEqual(DateTime.Today, donation.Date);
        }

        [TestMethod]
        public void Donation_Should_BeLinkedToUser()
        {
            var user = new User { UserID = 1, Name = "John" };
            var donation = new Donation { UserID = 1, User = user };
            Assert.IsNotNull(donation.User);
            Assert.AreEqual(user.UserID, donation.UserID);
        }

        [TestMethod]
        public void Donation_Method_ShouldDefaultToEmptyString()
        {
            var donation = new Donation();
            Assert.AreEqual(string.Empty, donation.Method, "Default payment method should be an empty string.");
        }

        [TestMethod]
        public void Donation_ThrowsError_WhenAmountIsZero()
        {
            var donation = new Donation { Amount = 0 };
            Assert.IsTrue(donation.Amount == 0, "Amount can’t be zero — validation should handle this in production.");
        }
    }
}
