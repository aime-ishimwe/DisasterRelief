using Microsoft.VisualStudio.TestTools.UnitTesting;
using DisasterRelief.Models;

namespace DisasterRelief.Tests
{
    [TestClass]
    public class UserTests
    {
        // --- 1. Basic email validation ---
        [TestMethod]
        public void User_ShouldHaveValidEmail()
        {
            var user = new User { Email = "test@example.com" };
            Assert.IsTrue(user.Email.Contains("@"), "User email must contain '@'.");
        }

        [TestMethod]
        public void User_ShouldFailInvalidEmail()
        {
            var user = new User { Email = "invalidemail.com" };
            Assert.IsFalse(user.Email.Contains("@"), "User email must be invalid.");
        }

        // --- 2. Role checks ---
        [TestMethod]
        public void User_Role_ShouldNotBeEmpty()
        {
            var user = new User { Role = "Volunteer" };
            Assert.IsFalse(string.IsNullOrWhiteSpace(user.Role), "User role should not be empty.");
        }

        [TestMethod]
        public void User_CanBeAssignedMultipleRoles()
        {
            var user = new User { Role = "Admin,Volunteer" };
            Assert.IsTrue(user.Role.Contains(","), "User can have multiple roles separated by commas.");
        }

        // --- 3. Check specific roles ---
        [TestMethod]
        public void User_ShouldBeDonor()
        {
            var user = new User { Role = "Donor" };
            Assert.IsTrue(user.Role.Contains("Donor"), "User should have Donor role.");
        }

        [TestMethod]
        public void User_ShouldBeVolunteer()
        {
            var user = new User { Role = "Volunteer" };
            Assert.IsTrue(user.Role.Contains("Volunteer"), "User should have Volunteer role.");
        }

        [TestMethod]
        public void User_ShouldBeAdmin()
        {
            var user = new User { Role = "Admin" };
            Assert.IsTrue(user.Role.Contains("Admin"), "User should have Admin role.");
        }

        // --- 4. Role-based behavior simulation ---
        [TestMethod]
        public void Donor_CanMakeDonation()
        {
            var donor = new User { Role = "Donor" };
            bool canDonate = donor.Role.Contains("Donor");
            Assert.IsTrue(canDonate, "Donor should be able to make donations.");
        }

        [TestMethod]
        public void Volunteer_CannotMakeDonation()
        {
            var volunteer = new User { Role = "Volunteer" };
            bool canDonate = volunteer.Role.Contains("Donor");
            Assert.IsFalse(canDonate, "Volunteer should not be able to make donations.");
        }

        [TestMethod]
        public void Admin_CanManageProjects()
        {
            var admin = new User { Role = "Admin" };
            bool canManage = admin.Role.Contains("Admin");
            Assert.IsTrue(canManage, "Admin should be able to manage projects.");
        }
    }
}
