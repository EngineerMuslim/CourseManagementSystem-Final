using CourseManagementSystem.Models;
using CourseManagementSystem.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace CourseManagementSystem.Controllers
{
    [Authorize(Roles = "Admin")]
    public class AdminController : Controller
    {
        private readonly ApplicationDbContext _context;

        public AdminController(ApplicationDbContext context)
        {
            _context = context;
        }

        public IActionResult Dashboard()
        {
            var studentRoleId = _context.Roles
                .Where(r => r.Name == "Student")
                .Select(r => r.Id)
                .FirstOrDefault();

            var instructorRoleId = _context.Roles
                .Where(r => r.Name == "Instructor")
                .Select(r => r.Id)
                .FirstOrDefault();

            var vm = new AdminDashboardVM
            {
                TotalCourses = _context.Courses.Count(),

                TotalStudents = _context.UserRoles
                    .Count(ur => ur.RoleId == studentRoleId),

                TotalInstructors = _context.UserRoles
                    .Count(ur => ur.RoleId == instructorRoleId),

                TotalCategories = _context.Categories.Count(),

                TotalEnrollments = _context.Enrollments.Count(),

                CategoryNames = _context.Categories
                    .Select(c => c.Name)
                    .ToList(),

                CategoryCounts = _context.Categories
                    .Select(c => c.Courses.Count())
                    .ToList(),

                TopCourses = _context.Courses
                    .Include(c => c.Category)
                    .Include(c => c.Enrollments)
                    .Select(c => new TopCourseVM
                    {
                        Title = c.Title,
                        CategoryName = c.Category != null
                            ? c.Category.Name
                            : "General",

                        EnrollmentCount = c.Enrollments.Count()
                    })
                    .OrderByDescending(c => c.EnrollmentCount)
                    .Take(5)
                    .ToList(),
                RecentStudents = new List<string>(),
                EnrollmentMonths = new List<string>()



            };

            return View("~/Views/Dashboard/Admin.cshtml", vm);
        }
    }
}
