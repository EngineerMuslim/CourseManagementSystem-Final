using CourseManagementSystem.Models;
using CourseManagementSystem.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;

namespace CourseManagementSystem.Controllers
{
    [Authorize(Roles = "Instructor")]
    public class InstructorController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly UserManager<ApplicationUser> _userManager;

        public InstructorController(ApplicationDbContext context, UserManager<ApplicationUser> userManager)
        {
            _context = context;
            _userManager = userManager;
        }

        public async Task<IActionResult> Dashboard()
        {
            var user = await _userManager.GetUserAsync(User);

            var vm = new InstructorDashboardVM
            {
                TotalCourses = _context.Courses.Count(c => c.InstructorId == user.Id),
                TotalStudents = _context.Enrollments.Count(e => e.Course.InstructorId == user.Id),
                AverageRating = _context.Courses.Where(c => c.InstructorId == user.Id).Average(c => c.AverageRating)
            };

            return View(vm);
        }
    }
}
