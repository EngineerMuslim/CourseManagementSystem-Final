using CourseManagementSystem.Models;
using CourseManagementSystem.Repository;
using CourseManagementSystem.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;

namespace CourseManagementSystem.Controllers
{
    // تأمين الكنترولر بالكامل بحيث لا يدخله إلا المدرسون بشكل مبدئي
    [Authorize(Roles = "Instructor,Admin")]
    public class SectionController : Controller
    {
        private readonly ISectionRepository _sectionRepository;
        private readonly ICourseRepository _courseRepository; // حقن مستودع الكورسات للتحقق من الملكية

        public SectionController(ISectionRepository sectionRepository, ICourseRepository courseRepository)
        {
            _sectionRepository = sectionRepository;
            _courseRepository = courseRepository;
        }

        // ==========================================================================
        // 1. عرض سكاشن كورس معين (Index)
        // ==========================================================================
        [HttpGet]
        public IActionResult Index(int courseId)
        {
            var course = _courseRepository.GetById(courseId);
            if (course == null) return NotFound();

            // الحماية: التأكد أن المدرس الحالي هو صاحب الكورس
            var currentUserId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            bool isAdmin = User.IsInRole("Admin");

            if (!isAdmin &&
                course.InstructorId != currentUserId)
            {
                return Forbid();
            }

            var sections = _sectionRepository.GetSectionsByCourseId(courseId);
            ViewBag.CourseId = courseId;
            ViewBag.CourseTitle = course.Title;

            return View(sections);
        }

        // ==========================================================================
        // 2. شاشة إنشاء سيكشن جديد (GET)
        // ==========================================================================
        [HttpGet]
        public IActionResult Create(int courseId)
        {
            var course = _courseRepository.GetById(courseId);
            if (course == null) return NotFound();

            // الحماية: منع أي مدرس غريب من طلب صفحة الإضافة لكورس غيره
            var currentUserId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            bool isAdmin = User.IsInRole("Admin");

            if (!isAdmin &&
                course.InstructorId != currentUserId)
            {
                return Forbid();
            }

            ViewBag.CourseId = courseId;
            return View();
        }

        // ==========================================================================
        // 3. استقبال بيانات الإنشاء وحفظها (POST)
        // ==========================================================================
        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult Create(SectionViewModel vm)
        {
            if (!ModelState.IsValid)
                return View(vm);

            var course = _courseRepository.GetById(vm.CourseId);
            if (course == null) return NotFound();

            // الحماية: منع التلاعب بالـ Request من الـ Postman أو الـ DevTools
            var currentUserId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            bool isAdmin = User.IsInRole("Admin");

            if (!isAdmin &&
                course.InstructorId != currentUserId)
            {
                return Forbid();
            }

            _sectionRepository.Add(new Section
            {
                CourseId = vm.CourseId,
                Title = vm.Title
            });

            _sectionRepository.Save();

            return RedirectToAction("Index", new { courseId = vm.CourseId });
        }

        // ==========================================================================
        // 4. شاشة تعديل سيكشن (GET)
        // ==========================================================================
        [HttpGet]
        public IActionResult Edit(int id)
        {
            var section = _sectionRepository.GetById(id);
            if (section == null) return NotFound();

            var course = _courseRepository.GetById(section.CourseId);
            if (course == null) return NotFound();

            // الحماية: منع تعديل سيكشن تابع لكورس مدرس آخر
            var currentUserId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            bool isAdmin = User.IsInRole("Admin");

            if (!isAdmin &&
                course.InstructorId != currentUserId)
            {
                return Forbid();
            }

            var vm = new SectionViewModel
            {
                CourseId = section.CourseId,
                Title = section.Title
            };

            return View(vm);
        }

        // ==========================================================================
        // 5. استقبال وتعديل السيكشن (POST)
        // ==========================================================================
        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult Edit(int id, SectionViewModel vm)
        {
            if (!ModelState.IsValid)
                return View(vm);

            var section = _sectionRepository.GetById(id);
            if (section == null) return NotFound();

            var course = _courseRepository.GetById(section.CourseId);
            if (course == null) return NotFound();

            // الحماية: تأكيد ملكية المدرس قبل عملية الـ Update الفعالية في الـ DB
            var currentUserId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            bool isAdmin = User.IsInRole("Admin");

            if (!isAdmin &&
                course.InstructorId != currentUserId)
            {
                return Forbid();
            }

            section.Title = vm.Title;

            _sectionRepository.Update(section);
            _sectionRepository.Save();

            return RedirectToAction("Index", new { courseId = section.CourseId });
        }

        // ==========================================================================
        // 6. شاشة طلب حذف سيكشن (GET)
        // ==========================================================================
        [HttpGet]
        public IActionResult Delete(int id)
        {
            var section = _sectionRepository.GetById(id);
            if (section == null) return NotFound();

            var course = _courseRepository.GetById(section.CourseId);
            if (course == null) return NotFound();

            // الحماية: منع الوصول لصفحة تأكيد الحذف من مدرس آخر
            var currentUserId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            bool isAdmin = User.IsInRole("Admin");

            if (!isAdmin &&
                course.InstructorId != currentUserId)
            {
                return Forbid();
            }

            return View(section);
        }

        // ==========================================================================
        // 7. تأكيد وحذف السيكشن نهائياً (POST)
        // ==========================================================================
        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public IActionResult DeleteConfirmed(int id)
        {
            var sec = _sectionRepository.GetById(id);
            if (sec == null) return NotFound();

            var course = _courseRepository.GetById(sec.CourseId);
            if (course == null) return NotFound();

            // الحماية القصوى: منع تنفيذ الحذف الفعلي إلا إذا كان هو صاحب الكورس الرئيسي
            var currentUserId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            bool isAdmin = User.IsInRole("Admin");

            if (!isAdmin &&
                course.InstructorId != currentUserId)
            {
                return Forbid();
            }

            int courseId = sec.CourseId;

            _sectionRepository.Delete(sec.Id);
            _sectionRepository.Save(); // تعديل مهم: تم إضافة الـ Save المفقودة لتنفيذ الحذف

            return RedirectToAction("Index", new { courseId });
        }

        // ==========================================================================
        // 8. محتوى المنهج الدراسي للطلاب (Content) - متاح للجميع أو للطلاب المنضمين
        // ==========================================================================
        [AllowAnonymous] // السماح للجميع أو الطلاب برؤية محتوى الكورس
        [HttpGet]
        public IActionResult Content(int courseId)
        {
            var course = _courseRepository.GetById(courseId);
            if (course == null) return NotFound();

            var sections = _sectionRepository.GetSectionsByCourseId(courseId);

            ViewBag.CourseTitle = course.Title;
            ViewBag.CourseId = courseId;

            return View(sections);
        }
    }
}