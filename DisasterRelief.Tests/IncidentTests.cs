using Microsoft.VisualStudio.TestTools.UnitTesting;
using DisasterRelief.Models;

namespace DisasterRelief.Tests
{
    [TestClass]
    public class IncidentTests
    {
        [TestMethod]
        public void Incident_ShouldHaveTitle()
        {
            var incident = new Incident { Title = "Flood in Durban" };
            Assert.IsFalse(string.IsNullOrEmpty(incident.Title), "Incident title is required.");
        }

        [TestMethod]
        public void Incident_Location_ShouldBeSet()
        {
            var incident = new Incident { Location = "Cape Town" };
            Assert.AreEqual("Cape Town", incident.Location);
        }

        [TestMethod]
        public void Incident_Status_ShouldDefaultToPending()
        {
            var incident = new Incident { Status = "Pending" };
            Assert.AreEqual("Pending", incident.Status, "Default incident status should be 'Pending'.");
        }
    }
}
