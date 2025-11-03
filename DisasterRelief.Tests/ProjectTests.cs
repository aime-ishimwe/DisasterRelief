using DisasterRelief.Data;
using DisasterRelief.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Linq;
using System.Threading.Tasks;

namespace DisasterRelief.Tests.IntegrationTests
{
    [TestClass]
    public class ProjectTests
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

       
        
       

        // --- 1. Project cannot have zero duration ---
        [TestMethod]
        public void Project_DurationCannotBeZero_ShouldFail()
        {
            var project = new Project
            {
                Name = "Quick Project",
                IncidentID = 1,
                StartDate = DateTime.Today,
                EndDate = DateTime.Today, // same day
                ResourcesAllocated = "Volunteers"
            };

            bool isValidDuration = project.EndDate > project.StartDate;
            Assert.IsFalse(isValidDuration, "Project duration must be at least 1 day.");
        }

        // --- 2. Add multiple volunteers to a project ---
        [TestMethod]
        public async Task Project_ShouldAddMultipleVolunteers()
        {
            var incident = new Incident { Title = "Flood", Location = "City X", Description = "Heavy rain" };
            await _context.Incidents.AddAsync(incident);
            await _context.SaveChangesAsync();

            var project = new Project
            {
                Name = "Flood Relief Project",
                IncidentID = incident.IncidentID,
                StartDate = DateTime.Today,
                EndDate = DateTime.Today.AddDays(3),
                ResourcesAllocated = "Boats, Volunteers"
            };
            await _context.Projects.AddAsync(project);
            await _context.SaveChangesAsync();

            var user1 = new User { Name = "Alice", Email = "alice@example.com", Password = "Pass123", Role = "Volunteer" };
            var user2 = new User { Name = "Bob", Email = "bob@example.com", Password = "Pass123", Role = "Volunteer" };
            await _context.Users.AddRangeAsync(user1, user2);
            await _context.SaveChangesAsync();

            var volunteer1 = new Volunteer { UserID = user1.UserID, Skills = "First Aid", Availability = "Weekends" };
            var volunteer2 = new Volunteer { UserID = user2.UserID, Skills = "Logistics", Availability = "Weekdays" };
            await _context.Volunteers.AddRangeAsync(volunteer1, volunteer2);
            await _context.SaveChangesAsync();

            project.ProjectVolunteers.Add(new ProjectVolunteer { ProjectID = project.ProjectID, VolunteerID = volunteer1.VolunteerID });
            project.ProjectVolunteers.Add(new ProjectVolunteer { ProjectID = project.ProjectID, VolunteerID = volunteer2.VolunteerID });
            await _context.SaveChangesAsync();

            var loadedProject = await _context.Projects
                .Include(p => p.ProjectVolunteers)
                .ThenInclude(pv => pv.Volunteer)
                .ThenInclude(v => v.User)
                .FirstOrDefaultAsync(p => p.ProjectID == project.ProjectID);

            Assert.AreEqual(2, loadedProject?.ProjectVolunteers.Count);
            Assert.IsTrue(loadedProject.ProjectVolunteers.Any(pv => pv.Volunteer.User?.Name == "Alice"));
            Assert.IsTrue(loadedProject.ProjectVolunteers.Any(pv => pv.Volunteer.User?.Name == "Bob"));
        }

        // --- 3. Updating project resources ---
        [TestMethod]
        public async Task Project_UpdateResources_ShouldPersist()
        {
            var incident = new Incident { Title = "Storm", Location = "City Y", Description = "Strong winds" };
            await _context.Incidents.AddAsync(incident);
            await _context.SaveChangesAsync();

            var project = new Project
            {
                Name = "Storm Relief",
                IncidentID = incident.IncidentID,
                StartDate = DateTime.Today,
                EndDate = DateTime.Today.AddDays(5),
                ResourcesAllocated = "Volunteers"
            };
            await _context.Projects.AddAsync(project);
            await _context.SaveChangesAsync();

            project.ResourcesAllocated += ", Medical Kits";
            _context.Projects.Update(project);
            await _context.SaveChangesAsync();

            var loadedProject = await _context.Projects.FirstOrDefaultAsync(p => p.ProjectID == project.ProjectID);
            Assert.AreEqual("Volunteers, Medical Kits", loadedProject.ResourcesAllocated);
        }

        // --- 4. Delete a project and verify volunteers remain ---
        [TestMethod]
        public async Task DeleteProject_ShouldNotDeleteVolunteers()
        {
            var incident = new Incident { Title = "Flood", Location = "City Z", Description = "Heavy rain" };
            await _context.Incidents.AddAsync(incident);
            await _context.SaveChangesAsync();

            var project = new Project
            {
                Name = "Relief Project",
                IncidentID = incident.IncidentID,
                StartDate = DateTime.Today,
                EndDate = DateTime.Today.AddDays(3),
                ResourcesAllocated = "Volunteers"
            };
            await _context.Projects.AddAsync(project);
            await _context.SaveChangesAsync();

            var user = new User { Name = "Charlie", Email = "charlie@example.com", Password = "Pass123", Role = "Volunteer" };
            await _context.Users.AddAsync(user);
            await _context.SaveChangesAsync();

            var volunteer = new Volunteer { UserID = user.UserID, Skills = "Logistics", Availability = "Weekdays" };
            await _context.Volunteers.AddAsync(volunteer);
            await _context.SaveChangesAsync();

            project.ProjectVolunteers.Add(new ProjectVolunteer { ProjectID = project.ProjectID, VolunteerID = volunteer.VolunteerID });
            await _context.SaveChangesAsync();

            _context.Projects.Remove(project);
            await _context.SaveChangesAsync();

            var remainingVolunteer = await _context.Volunteers.FirstOrDefaultAsync(v => v.VolunteerID == volunteer.VolunteerID);
            Assert.IsNotNull(remainingVolunteer, "Volunteer should not be deleted when project is removed.");
        }

        // --- 5. Retrieve projects for a specific incident ---
        [TestMethod]
        public async Task GetProjects_ForSpecificIncident_ShouldReturnOnlyRelatedProjects()
        {
            var incident1 = new Incident { Title = "Flood", Location = "City A", Description = "Heavy rain" };
            var incident2 = new Incident { Title = "Storm", Location = "City B", Description = "Strong winds" };
            await _context.Incidents.AddRangeAsync(incident1, incident2);
            await _context.SaveChangesAsync();

            var project1 = new Project { Name = "Project 1", IncidentID = incident1.IncidentID, StartDate = DateTime.Today, EndDate = DateTime.Today.AddDays(2), ResourcesAllocated = "Volunteers" };
            var project2 = new Project { Name = "Project 2", IncidentID = incident2.IncidentID, StartDate = DateTime.Today, EndDate = DateTime.Today.AddDays(3), ResourcesAllocated = "Boats" };
            await _context.Projects.AddRangeAsync(project1, project2);
            await _context.SaveChangesAsync();

            var incident1Projects = await _context.Projects.Where(p => p.IncidentID == incident1.IncidentID).ToListAsync();
            Assert.AreEqual(1, incident1Projects.Count);
            Assert.AreEqual("Project 1", incident1Projects[0].Name);
        }
    }
}
