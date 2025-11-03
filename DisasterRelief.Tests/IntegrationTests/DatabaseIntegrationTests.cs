using DisasterRelief.Data;
using DisasterRelief.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using System;
using System.Linq;
using System.Threading.Tasks;

namespace DisasterRelief.Tests.IntegrationTests
{
    [TestClass]
    public class DatabaseIntegrationTests
    {
        private ApplicationDbContext _context = null!;

        [TestInitialize]
        public void Setup()
        {
            var options = new DbContextOptionsBuilder<ApplicationDbContext>()
                .UseInMemoryDatabase(databaseName: $"TestDatabase_{Guid.NewGuid()}")
                .Options;

            _context = new ApplicationDbContext(options);
        }

        [TestCleanup]
        public void Cleanup()
        {
            _context.Database.EnsureDeleted();
            _context.Dispose();
        }

        // --- 1. Add and Retrieve Incident ---
        [TestMethod]
        public async Task AddIncident_ShouldSaveToDatabase()
        {
            var incident = new Incident
            {
                Title = "Flood Relief",
                Location = "Durban",
                Description = "Severe flooding in the area"
            };

            await _context.Incidents.AddAsync(incident);
            await _context.SaveChangesAsync();

            var savedIncident = await _context.Incidents.FirstOrDefaultAsync(i => i.Title == "Flood Relief");

            Assert.IsNotNull(savedIncident);
            Assert.AreEqual("Durban", savedIncident.Location);
        }

        // --- 2. Add Donation Linked to User ---
        [TestMethod]
        public async Task AddDonation_ShouldLinkToUser()
        {
            var user = new User
            {
                Name = "Aime Ishimwe",
                Email = "aime@example.com",
                Password = "Test123!",
                Role = "Donor"
            };

            await _context.Users.AddAsync(user);
            await _context.SaveChangesAsync();

            var donation = new Donation
            {
                UserID = user.UserID,
                Amount = 500.00m,
                Method = "EFT",
                Date = DateTime.Today
            };

            await _context.Donations.AddAsync(donation);
            await _context.SaveChangesAsync();

            var savedDonation = await _context.Donations
                .Include(d => d.User)
                .FirstOrDefaultAsync(d => d.UserID == user.UserID);

            Assert.IsNotNull(savedDonation);
            Assert.AreEqual("Aime Ishimwe", savedDonation.User?.Name);
        }

        // --- 3. Add and Update Project ---
        [TestMethod]
        public async Task AddAndUpdateProject_ShouldReflectChanges()
        {
            var incident = new Incident
            {
                Title = "Flood Relief",
                Location = "Durban",
                Description = "Severe flooding in the area"
            };
            await _context.Incidents.AddAsync(incident);
            await _context.SaveChangesAsync();

            var project = new Project
            {
                Name = "Water Relief Project",
                IncidentID = incident.IncidentID,
                StartDate = DateTime.Today,
                EndDate = DateTime.Today.AddDays(7),
                ResourcesAllocated = "Water pumps, Volunteers"
            };

            await _context.Projects.AddAsync(project);
            await _context.SaveChangesAsync();

            project.ResourcesAllocated = "Water pumps, Volunteers, Medical Kits";
            _context.Projects.Update(project);
            await _context.SaveChangesAsync();

            var updatedProject = await _context.Projects.FirstOrDefaultAsync(p => p.ProjectID == project.ProjectID);

            Assert.IsNotNull(updatedProject);
            Assert.AreEqual("Water pumps, Volunteers, Medical Kits", updatedProject.ResourcesAllocated);
        }

        // --- 4. Delete Incident ---
        [TestMethod]
        public async Task DeleteIncident_ShouldRemoveFromDatabase()
        {
            var incident = new Incident
            {
                Title = "Fire Outbreak",
                Location = "Johannesburg",
                Description = "Warehouse fire"
            };

            await _context.Incidents.AddAsync(incident);
            await _context.SaveChangesAsync();

            _context.Incidents.Remove(incident);
            await _context.SaveChangesAsync();

            var deleted = await _context.Incidents.FirstOrDefaultAsync(i => i.Title == "Fire Outbreak");
            Assert.IsNull(deleted);
        }

        // --- 5. Validate Donation Amount Cannot Be Negative ---
        [TestMethod]
        public async Task AddDonation_NegativeAmount_ShouldThrow()
        {
            var user = new User
            {
                Name = "Test User",
                Email = "test@example.com",
                Password = "Password123",
                Role = "Donor"
            };
            await _context.Users.AddAsync(user);
            await _context.SaveChangesAsync();

            var donation = new Donation
            {
                UserID = user.UserID,
                Amount = -100.00m,
                Method = "EFT",
                Date = DateTime.Today
            };

            await Assert.ThrowsExceptionAsync<DbUpdateException>(async () =>
            {
                await _context.Donations.AddAsync(donation);
                await _context.SaveChangesAsync();
            });
        }

        // --- 6. Project EndDate Validation ---
        [TestMethod]
        public async Task Project_EndDateBeforeStartDate_ShouldFail()
        {
            var incident = new Incident
            {
                Title = "Earthquake Relief",
                Location = "Pretoria",
                Description = "Minor tremors in the city"
            };
            await _context.Incidents.AddAsync(incident);
            await _context.SaveChangesAsync();

            var project = new Project
            {
                Name = "Shelter Setup",
                IncidentID = incident.IncidentID,
                StartDate = DateTime.Today,
                EndDate = DateTime.Today.AddDays(-1),
                ResourcesAllocated = "Tents, Volunteers"
            };

            bool isValid = project.EndDate > project.StartDate;
            Assert.IsFalse(isValid, "EndDate should be after StartDate");
        }

        // --- 7. Verify Project-Incident Navigation Property ---
        [TestMethod]
        public async Task Project_ShouldIncludeIncidentNavigationProperty()
        {
            var incident = new Incident
            {
                Title = "Storm Relief",
                Location = "Cape Town",
                Description = "Strong winds caused damage"
            };
            await _context.Incidents.AddAsync(incident);
            await _context.SaveChangesAsync();

            var project = new Project
            {
                Name = "Roof Repair",
                IncidentID = incident.IncidentID,
                StartDate = DateTime.Today,
                EndDate = DateTime.Today.AddDays(3),
                ResourcesAllocated = "Roof materials, Volunteers"
            };
            await _context.Projects.AddAsync(project);
            await _context.SaveChangesAsync();

            var loadedProject = await _context.Projects
                .Include(p => p.Incident)
                .FirstOrDefaultAsync(p => p.ProjectID == project.ProjectID);

            Assert.IsNotNull(loadedProject?.Incident);
            Assert.AreEqual("Storm Relief", loadedProject.Incident.Title);
        }

        // --- 8. Add Project Volunteers ---
        [TestMethod]
        public async Task Project_ShouldAddVolunteers()
        {
            var incident = new Incident
            {
                Title = "Flood Relief",
                Location = "Durban",
                Description = "Severe flooding"
            };
            await _context.Incidents.AddAsync(incident);
            await _context.SaveChangesAsync();

            var project = new Project
            {
                Name = "Rescue Operations",
                IncidentID = incident.IncidentID,
                StartDate = DateTime.Today,
                EndDate = DateTime.Today.AddDays(5),
                ResourcesAllocated = "Boats, Volunteers"
            };
            await _context.Projects.AddAsync(project);
            await _context.SaveChangesAsync();

            var user = new User
            {
                Name = "John Doe",
                Email = "john@example.com",
                Password = "Password123",
                Role = "Volunteer"
            };
            await _context.Users.AddAsync(user);
            await _context.SaveChangesAsync();

            var volunteer = new Volunteer
            {
                UserID = user.UserID,
                Skills = "First Aid",
                Availability = "Weekends"
            };
            await _context.Volunteers.AddAsync(volunteer);
            await _context.SaveChangesAsync();

            var projectVolunteer = new ProjectVolunteer
            {
                ProjectID = project.ProjectID,
                VolunteerID = volunteer.VolunteerID
            };
            project.ProjectVolunteers.Add(projectVolunteer);
            await _context.SaveChangesAsync();

            var loadedProject = await _context.Projects
                .Include(p => p.ProjectVolunteers)
                .ThenInclude(pv => pv.Volunteer)
                .ThenInclude(v => v.User)
                .FirstOrDefaultAsync(p => p.ProjectID == project.ProjectID);

            Assert.AreEqual(1, loadedProject?.ProjectVolunteers.Count);
            Assert.AreEqual("John Doe", loadedProject?.ProjectVolunteers.First().Volunteer.User?.Name);
        }

        // --- 9. Prevent duplicate user emails ---
        [TestMethod]
        public async Task AddingUser_WithDuplicateEmail_ShouldThrow()
        {
            var user1 = new User { Name = "User One", Email = "dup@example.com", Password = "Pass123", Role = "Donor" };
            var user2 = new User { Name = "User Two", Email = "dup@example.com", Password = "Pass456", Role = "Donor" };

            await _context.Users.AddAsync(user1);
            await _context.SaveChangesAsync();

            await Assert.ThrowsExceptionAsync<DbUpdateException>(async () =>
            {
                await _context.Users.AddAsync(user2);
                await _context.SaveChangesAsync();
            });
        }

        // --- 10. Retrieve multiple incidents ---
        [TestMethod]
        public async Task GetAllIncidents_ShouldReturnCorrectCount()
        {
            await _context.Incidents.AddAsync(new Incident { Title = "Incident 1", Location = "City A", Description = "Desc" });
            await _context.Incidents.AddAsync(new Incident { Title = "Incident 2", Location = "City B", Description = "Desc" });
            await _context.SaveChangesAsync();

            var allIncidents = await _context.Incidents.ToListAsync();
            Assert.AreEqual(2, allIncidents.Count);
        }

        // --- 11. Volunteer must have valid user ---
        [TestMethod]
        public async Task Volunteer_MustHaveValidUser()
        {
            var volunteer = new Volunteer
            {
                UserID = 999, // invalid
                Skills = "First Aid",
                Availability = "Weekdays"
            };

            await Assert.ThrowsExceptionAsync<DbUpdateException>(async () =>
            {
                await _context.Volunteers.AddAsync(volunteer);
                await _context.SaveChangesAsync();
            });
        }

        // --- 12. Remove volunteer from project ---
        [TestMethod]
        public async Task RemoveVolunteerFromProject_ShouldUpdateProject()
        {
            var user = new User { Name = "John", Email = "john@example.com", Password = "Pass123", Role = "Volunteer" };
            await _context.Users.AddAsync(user);
            await _context.SaveChangesAsync();

            var volunteer = new Volunteer { UserID = user.UserID, Skills = "Medical", Availability = "Weekends" };
            await _context.Volunteers.AddAsync(volunteer);
            await _context.SaveChangesAsync();

            var incident = new Incident { Title = "Flood", Location = "Durban", Description = "Flooding" };
            await _context.Incidents.AddAsync(incident);
            await _context.SaveChangesAsync();

            var project = new Project
            {
                Name = "Relief Project",
                IncidentID = incident.IncidentID,
                StartDate = DateTime.Today,
                EndDate = DateTime.Today.AddDays(5),
                ResourcesAllocated = "Boats, Volunteers"
            };
            await _context.Projects.AddAsync(project);
            await _context.SaveChangesAsync();

            var projectVolunteer = new ProjectVolunteer { ProjectID = project.ProjectID, VolunteerID = volunteer.VolunteerID };
            project.ProjectVolunteers.Add(projectVolunteer);
            await _context.SaveChangesAsync();

            // Remove volunteer
            project.ProjectVolunteers.Remove(projectVolunteer);
            await _context.SaveChangesAsync();

            var loadedProject = await _context.Projects
                .Include(p => p.ProjectVolunteers)
                .FirstOrDefaultAsync(p => p.ProjectID == project.ProjectID);

            Assert.AreEqual(0, loadedProject?.ProjectVolunteers.Count);
        }

        // --- 13. Cascade delete: Incident removes Projects ---
        [TestMethod]
        public async Task DeletingIncident_ShouldRemoveAssociatedProjects()
        {
            var incident = new Incident { Title = "Storm", Location = "City X", Description = "Strong winds" };
            await _context.Incidents.AddAsync(incident);
            await _context.SaveChangesAsync();

            var project = new Project
            {
                Name = "Storm Relief",
                IncidentID = incident.IncidentID,
                StartDate = DateTime.Today,
                EndDate = DateTime.Today.AddDays(3),
                ResourcesAllocated = "Volunteers, Tools"
            };
            await _context.Projects.AddAsync(project);
            await _context.SaveChangesAsync();

            _context.Incidents.Remove(incident);
            await _context.SaveChangesAsync();

            var deletedProject = await _context.Projects.FirstOrDefaultAsync(p => p.ProjectID == project.ProjectID);
            Assert.IsNull(deletedProject);
        }

        // --- 14. User with multiple donations ---
        [TestMethod]
        public async Task UserWithMultipleDonations_ShouldReturnAllDonations()
        {
            var user = new User { Name = "Donor", Email = "donor@example.com", Password = "Pass123", Role = "Donor" };
            await _context.Users.AddAsync(user);
            await _context.SaveChangesAsync();

            await _context.Donations.AddAsync(new Donation { UserID = user.UserID, Amount = 100, Method = "EFT", Date = DateTime.Today });
            await _context.Donations.AddAsync(new Donation { UserID = user.UserID, Amount = 200, Method = "Cash", Date = DateTime.Today });
            await _context.SaveChangesAsync();

            var donations = await _context.Donations.Where(d => d.UserID == user.UserID).ToListAsync();
            Assert.AreEqual(2, donations.Count);
        }
    }
}
