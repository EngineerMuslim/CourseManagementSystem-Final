using CourseManagementSystem.Models;
using CourseManagementSystem.Repository;
using CourseManagementSystem.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;

namespace CourseManagementSystem.Controllers
{
    [Authorize]
    public class CourseController : Controller
    {
        private readonly ICourseRepository _courseRepository;
        private readonly ICategoryRepository _categoryRepository;
        private readonly IWebHostEnvironment _webHostEnvironment;
        private readonly IWishlistRepository _wishlistRepository;
        private readonly ICartRepository _cartRepository;
        private readonly IEnrollmentRepository _enrollmentRepository;
        private readonly ApplicationDbContext _context;
        private readonly UserManager<ApplicationUser> _userManager;
        public CourseController(
            ApplicationDbContext context,
    ICourseRepository courseRepository,
    ICategoryRepository categoryRepository,
    ICartRepository cartRepository,
    IEnrollmentRepository enrollmentRepository,
    IWishlistRepository wishlistRepository,
    UserManager<ApplicationUser> userManager,
    IWebHostEnvironment webHostEnvironment)
        {
            _context = context;
            _courseRepository = courseRepository;
            _categoryRepository = categoryRepository;
            _cartRepository = cartRepository;
            _wishlistRepository = wishlistRepository;
            _enrollmentRepository = enrollmentRepository;
            _userManager = userManager;
            _webHostEnvironment = webHostEnvironment;
        }
        // ==========================================================================
        // 1. شاشة عرض الكورسات العامة (Search & Filter)
        // ==========================================================================
        [AllowAnonymous]
        public IActionResult Index(string? search, int? categoryId, int pageNumber = 1, int pageSize = 8)
        {
            // 1. جلب الكورسات مع الفلترة
            var courses = _courseRepository.SearchCourses(search, categoryId);

            // 2. تطبيق الـ Pagination (باستخدام LINQ)
            var totalItems = courses.Count();
            var pagedCourses = courses
                .OrderByDescending(c => c.Id)
                .Skip((pageNumber - 1) * pageSize)
                .Take(pageSize)
                .ToList();

            // 3. التحويل لـ ViewModel
            var courseListVM = pagedCourses.Select(c => new CourseListVM
            {
                Id = c.Id,
                Title = c.Title,
                Price = c.Price,
                ImageUrl = c.ImageUrl,
                CategoryName = c.Category?.Name ?? "General",
                InstructorName = c.Instructor?.FullName ?? "Unknown",
                AverageRating = c.AverageRating
            }).ToList();

            // 4. تمرير بيانات الـ Pagination للـ ViewBag
            ViewBag.Categories = new SelectList(_categoryRepository.GetAll(), "Id", "Name", categoryId);
            ViewBag.Search = search;
            ViewBag.CategoryId = categoryId;
            ViewBag.CurrentPage = pageNumber;
            ViewBag.PageSize = pageSize;
            ViewBag.TotalPages = (int)Math.Ceiling((double)totalItems / pageSize);

            return View(courseListVM);
        }
        // ==========================================================================
        // 2. كورسات الـ Instructor الحالي فقط (مطلوبة بالتكليف)
        // ==========================================================================
        [Authorize(Roles = "Instructor,Admin")]
        public IActionResult InstructorCourses()
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier)!;
            bool isAdmin = User.IsInRole("Admin");

            IEnumerable<Course> courses;

            if (isAdmin)
            {
                // إذا كان الأدمن، نجلب كل الكورسات من المستودع (أو ميثود خاصة في الـ Repository)
                courses = _courseRepository.GetAll();
            }
            else
            {
                // إذا كان مدرساً، نجلب كورساته فقط
                courses = _courseRepository.GetCoursesByInstructor(userId);
            }

            return View(courses);
        }

        // ==========================================================================
        // 3. تفاصيل الكورس بالتصميم الفخم
        // ==========================================================================
        [AllowAnonymous]
        public IActionResult Details(int id)
        {
            var course = _courseRepository.GetCourseDetails(id);

            if (course == null)
                return NotFound();

            var vm = new CourseDetailsVM
            {
                Id = course.Id,
                Title = course.Title,
                Description = course.Description,
                Price = course.Price,
                ImageUrl = course.ImageUrl,
                CategoryName = course.Category?.Name,
                InstructorName = course.Instructor?.FullName ?? "Expert Instructor",
                AverageRating = course.AverageRating,
                ReviewsCount = course.ReviewsCount,
                SectionsCount = course.Sections?.Count ?? 0,
                LessonsCount = course.Sections?.Sum(s => s.Lessons?.Count ?? 0) ?? 0,

        
                Sections = course.Sections ?? new List<Section>()
            };

            return View(vm);
        }

        // ==========================================================================
        // 4. إنشاء كورس جديد (GET)
        // ==========================================================================
        [Authorize(Roles = "Instructor,Admin")]
        [HttpGet]
        public IActionResult Create()
        {
            var vm = new CreateCourseVM
            {
                Categories = _categoryRepository.GetAll().Select(c => new SelectListItem
                {
                    Value = c.Id.ToString(),
                    Text = c.Name
                })
            };

            return View(vm);
        }
        // ==========================================================================
        // 5. إنشاء كورس جديد (POST)
        // ==========================================================================
        [Authorize(Roles = "Instructor,Admin")]
        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult Create(CreateCourseVM vm)
        {
            if (!ModelState.IsValid)
            {
                vm.Categories = _categoryRepository.GetAll().Select(c => new SelectListItem { Value = c.Id.ToString(), Text = c.Name });
                return View(vm);
            }

            string? fileName = null;
            if (vm.ImageFile != null)
            {
                try
                {
                    // محاولة الرفع الصالحة
                    fileName = UploadImage(vm.ImageFile);
                }
                catch (ArgumentException ex)
                {
                    // في حال وجود مخالفة حجم أو امتداد، يتم لقط الخطأ وربطه بحقل الـ ImageFile صراحة
                    ModelState.AddModelError("ImageFile", ex.Message);

                    // إعادة بناء الـ Dropdown للـ Categories عشان الصفحة متضربش وهي راجعة
                    vm.Categories = _categoryRepository.GetAll().Select(c => new SelectListItem { Value = c.Id.ToString(), Text = c.Name });
                    return View(vm);
                }
            }

            var instructorId = User.FindFirstValue(ClaimTypes.NameIdentifier)!;

            Course course = new Course
            {
                Title = vm.Title,
                Description = vm.Description,
                Price = vm.Price,
                Level = vm.Level,
                CategoryId = vm.CategoryId,
                ImageUrl = fileName,
                InstructorId = instructorId
            };

            _courseRepository.Add(course);
            _courseRepository.Save();

            TempData["Success"] = "Course created successfully!";
            return RedirectToAction(nameof(InstructorCourses));
        }
        //      [Authorize(Roles = "Instructor")]
        //      [HttpPost]
        //      [ValidateAntiForgeryToken]
        //      public IActionResult Create(CreateCourseVM vm)
        //      {
        //          if (!ModelState.IsValid)
        //          {
        //              vm.Categories = _categoryRepository.GetAll().Select(c => new SelectListItem
        //              {
        //                  Value = c.Id.ToString(),
        //                  Text = c.Name
        //              });
        //              return View(vm);
        //          }

        //          string? fileName = null;
        //          if (vm.ImageFile != null)
        //          {
        //              fileName = UploadImage(vm.ImageFile);
        //          }

        //          var instructorId =
        //User.FindFirstValue(ClaimTypes.NameIdentifier)!;

        //          Course course = new Course
        //          {
        //              Title = vm.Title,
        //              Description = vm.Description,
        //              Price = vm.Price,
        //              Level = vm.Level,
        //              CategoryId = vm.CategoryId,
        //              ImageUrl = fileName,
        //              InstructorId = instructorId
        //          };

        //          _courseRepository.Add(course);
        //          _courseRepository.Save();

        //          TempData["Success"] = "Course created successfully!";
        //          return RedirectToAction(nameof(InstructorCourses));
        //      }

        // ==========================================================================
        // 6. تعديل كورس (GET)
        // ==========================================================================
        [Authorize(Roles = "Instructor,Admin")]
        [HttpGet]
        public IActionResult Edit(int id)
        {
            var course = _courseRepository.GetById(id);
            if (course == null) return NotFound();
            var currentUserId =
        User.FindFirstValue(ClaimTypes.NameIdentifier);

            bool isAdmin =
                User.IsInRole("Admin");

            if (!isAdmin &&
                course.InstructorId != currentUserId)
            {
                return Forbid();
            }

            var vm = new EditCourseVM
            {
                Id = course.Id,
                Title = course.Title,
                Description = course.Description,
                Price = course.Price,
                Level = course.Level,
                CategoryId = course.CategoryId,
                ExistingImage = course.ImageUrl,
                Categories = _categoryRepository.GetAll().Select(c => new SelectListItem
                {
                    Value = c.Id.ToString(),
                    Text = c.Name,
                    Selected = c.Id == course.CategoryId
                })
            };

            return View(vm);
        }
        // ==========================================================================
        // 7. تعديل كورس (POST)
        // ==========================================================================
        [Authorize(Roles = "Instructor,Admin")]
        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult Edit(EditCourseVM vm)
        {
            if (!ModelState.IsValid)
            {
                vm.Categories = _categoryRepository.GetAll().Select(c => new SelectListItem { Value = c.Id.ToString(), Text = c.Name });
                return View(vm);
            }

            var course = _courseRepository.GetById(vm.Id);
            if (course == null) return NotFound();

            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);

            bool isAdmin = User.IsInRole("Admin");

            if (!isAdmin && course.InstructorId != userId)
            {
                return Forbid();
            }

            if (vm.ImageFile != null)
            {
                try
                {
                    // مسح القديمة أولاً ثم رفع الجديدة بأمان
                    DeleteImage(course.ImageUrl);
                    course.ImageUrl = UploadImage(vm.ImageFile);
                }
                catch (ArgumentException ex)
                {
                    // لقط خطأ الرفع المخالف وعرضه في الـ View
                    ModelState.AddModelError("ImageFile", ex.Message);

                    vm.Categories = _categoryRepository.GetAll().Select(c => new SelectListItem { Value = c.Id.ToString(), Text = c.Name });
                    return View(vm);
                }
            }

            course.Title = vm.Title;
            course.Description = vm.Description;
            course.Price = vm.Price;
            course.Level = vm.Level;
            course.CategoryId = vm.CategoryId;

            _courseRepository.Update(course);
            _courseRepository.Save();

            TempData["Success"] = "Course updated successfully!";
            return RedirectToAction(nameof(InstructorCourses));
        }
        //public IActionResult Edit(EditCourseVM vm)
        //{
        //    if (!ModelState.IsValid)
        //    {
        //        vm.Categories = _categoryRepository.GetAll().Select(c => new SelectListItem
        //        {
        //            Value = c.Id.ToString(),
        //            Text = c.Name
        //        });
        //        return View(vm);
        //    }

        //    var course = _courseRepository.GetById(vm.Id);
        //    if (course == null) return NotFound();

        //    var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        //    if (course.InstructorId != userId)
        //    {
        //        return Forbid();
        //    }

        //    if (vm.ImageFile != null)
        //    {
        //        // مسح الصورة القديمة إذا وُجدت لمنع تراكم الملفات
        //        DeleteImage(course.ImageUrl);
        //        course.ImageUrl = UploadImage(vm.ImageFile);
        //    }

        //    course.Title = vm.Title;
        //    course.Description = vm.Description;
        //    course.Price = vm.Price;
        //    course.Level = vm.Level;
        //    course.CategoryId = vm.CategoryId;

        //    _courseRepository.Update(course);
        //    _courseRepository.Save();

        //    TempData["Success"] = "Course updated successfully!";
        //    return RedirectToAction(nameof(InstructorCourses));
        //}

        // ==========================================================================
        // 8. حذف كورس (GET)
        // ==========================================================================
        [Authorize(Roles = "Instructor,Admin")]
        [HttpGet]
        public IActionResult Delete(int id)
        {
            var course = _courseRepository.GetCourseDetails(id);
            if (course == null) return NotFound();
            var currentUserId =
       User.FindFirstValue(ClaimTypes.NameIdentifier);

            bool isAdmin =
                User.IsInRole("Admin");

            if (!isAdmin &&
                course.InstructorId != currentUserId)
            {
                return Forbid();
            }
            return View(course);
        }

        // ==========================================================================
        // 9. تأكيد الحذف (POST)
        // ==========================================================================
        [Authorize(Roles = "Instructor,Admin")]
        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public IActionResult DeleteConfirmed(int id)
        {
            var course = _courseRepository.GetById(id);

            if (course == null)
            {
                return NotFound();
            }

            var currentUserId =
      User.FindFirstValue(ClaimTypes.NameIdentifier);

            bool isAdmin =
                User.IsInRole("Admin");

            if (!isAdmin &&
                course.InstructorId != currentUserId)
            {
                return Forbid();
            }

            DeleteImage(course.ImageUrl);

            _courseRepository.Delete(id);
            _courseRepository.Save();

            TempData["Success"] = "Course deleted successfully!";

            return RedirectToAction(nameof(InstructorCourses));
        }
        // ==========================================================================
        // 10. إضافة الكورس للمفضلة (Wishlist)
        // ==========================================================================
        //[Authorize(Roles = "Student")]
        //[HttpPost]
        //[ValidateAntiForgeryToken]
        //public IActionResult AddToWishlist(int id)
        //{
        //    var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);

        //    if (string.IsNullOrEmpty(userId))
        //    {
        //        TempData["Error"] = "Please login first";
        //        return RedirectToAction("Login", "Account");
        //    }

        //    bool exists = _context.Wishlists.Any(w =>
        //        w.StudentId == userId &&
        //        w.CourseId == id);

        //    if (!exists)
        //    {
        //        _context.Wishlists.Add(new Wishlist
        //        {
        //            StudentId = userId,
        //            CourseId = id,
        //            AddedAt = DateTime.Now
        //        });

        //        _context.SaveChanges();
        //    }

        //    TempData["Success"] = "Course added to wishlist";

        //    return RedirectToAction(nameof(Details), new { id });
        //}
        // ==========================================================================
        // 11. شراء الكورس الفوري (Enrollment)
        // ==========================================================================
        //[Authorize(Roles = "Student")]
        //[HttpPost]
        //[ValidateAntiForgeryToken]
        //public IActionResult BuyNow(int id)
        //{
        //    var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);

        //    if (string.IsNullOrEmpty(userId))
        //    {
        //        TempData["Error"] = "Please login first";
        //        return RedirectToAction("Login", "Account");
        //    }

        //    bool exists = _context.Enrollments.Any(e =>
        //        e.StudentId == userId &&
        //        e.CourseId == id);

        //    if (!exists)
        //    {
        //        _context.Enrollments.Add(new Enrollment
        //        {
        //            StudentId = userId,
        //            CourseId = id,
        //            EnrolledAt = DateTime.Now
        //        });

        //        _context.SaveChanges();
        //    }

        //    TempData["Success"] = "Course purchased successfully";

        //    return RedirectToAction(nameof(Details), new { id });
        //}


        // ==========================================================================
        // 12. ميثود مساعدة لرفع الصور والتحقق منها (Helper Method)
        // ==========================================================================
        private string UploadImage(IFormFile file)
        {
           
            var allowedExtensions = new[] { ".jpg", ".jpeg", ".png", ".webp" };
            var extension = Path.GetExtension(file.FileName).ToLower();

            if (!allowedExtensions.Contains(extension))
            {
                throw new ArgumentException("Invalid file type. Only .jpg, .jpeg, .png, and .webp are allowed.");
            }


            if (file.Length > 5 * 1024 * 1024)
            {
                throw new ArgumentException("File size cannot exceed 2 MB.");
            }
            string uploadsFolder = Path.Combine(_webHostEnvironment.WebRootPath, "images", "courses");
            if (!Directory.Exists(uploadsFolder)) Directory.CreateDirectory(uploadsFolder);

            string fileName = Guid.NewGuid().ToString() + Path.GetExtension(file.FileName);
            string filePath = Path.Combine(uploadsFolder, fileName);

            using (var stream = new FileStream(filePath, FileMode.Create))
            {
                file.CopyTo(stream);
            }
            return $"/images/courses/{fileName}";
            //return fileName;
        }


        // ==========================================================================
        // 13. ميثود مساعدة لحذف الصور من السيرفر (Helper Method)
        // ==========================================================================
        private void DeleteImage(string? imageUrl)
        {
            // 1. إذا كان الرابط فارغاً لا تفعل شيئاً
            if (string.IsNullOrEmpty(imageUrl))
                return;

            // 2. إزالة أول "/" إذا وجدت لكي يعمل المسار بشكل صحيح مع WebRootPath
            var relativePath = imageUrl.TrimStart('/');

            // 3. تحويل الشرطات المائلة العادية إلى ما يناسب نظام التشغيل (Windows يستخدم \)
            var pathWithCorrectSeparators = relativePath.Replace("/", Path.DirectorySeparatorChar.ToString());

            // 4. دمج المسار الأساسي (wwwroot) مع المسار النسبي
            var filePath = Path.Combine(_webHostEnvironment.WebRootPath, pathWithCorrectSeparators);

            // 5. التحقق من وجود الملف قبل الحذف
            if (System.IO.File.Exists(filePath))
            {
                System.IO.File.Delete(filePath);
            }
        }

        // ==========================================================================
        // 14. تغيير حالة النشر للكورس (Publish / Unpublish Toggle)
        // ==========================================================================
        [Authorize(Roles = "Instructor,Admin")]
        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult TogglePublish(int id)
        {
            var course = _courseRepository.GetById(id);
            if (course == null) return NotFound();

            // الحماية الأمنية: التأكد أن المدرس الحالي هو صاحب الكورس فعلاً
            var currentUserId =
      User.FindFirstValue(ClaimTypes.NameIdentifier);

            bool isAdmin =
                User.IsInRole("Admin");

            if (!isAdmin &&
                course.InstructorId != currentUserId)
            {
                return Forbid();
            }

            // عاكس الحالة: لو false يخليه true ولو true يخليه false
            course.IsPublished = !course.IsPublished;

            _courseRepository.Update(course);
            _courseRepository.Save();

            TempData["Success"] = course.IsPublished
                ? "Your course is now Live and published for students!"
                : "Course unpublished successfully (saved as draft).";

            return RedirectToAction(nameof(InstructorCourses));
        }
        // ==========================================================================
        // 15.إضافة Action مخصصة للـ AJAX
        // ==========================================================================

        [AllowAnonymous]
        public IActionResult SearchAjax(string? search, int? categoryId, int pageNumber = 1)
        {
            var courses = _courseRepository.SearchCourses(search, categoryId);

            // تطبيق الـ Pagination
            int pageSize = 6;
            var pagedCourses = courses.OrderByDescending(c => c.Id)
                                      .Skip((pageNumber - 1) * pageSize)
                                      .Take(pageSize)
                                      .ToList();

            var courseListVM = pagedCourses.Select(c => new CourseListVM
            {
                Id = c.Id,
                Title = c.Title,
                ImageUrl = c.ImageUrl,
                CategoryName = c.Category?.Name ?? "General",
                InstructorName = c.Instructor?.FullName ?? "Unknown",
                AverageRating = c.AverageRating,
                Price = c.Price
            }).ToList();

            // إرجاع ملف جزئي (Partial) بدلاً من View كامل
            return PartialView("_CourseCardsPartial", courseListVM);
        }
        // ==========================================================================
        // 16.watch action 
        // ==========================================================================

        [Authorize(Roles = "Student")]
        public async Task<IActionResult> Watch(int id, int currentLessonId)
        {
            // استخدام _context بدلاً من context
            var course = await _context.Courses
                .Include(c => c.Sections)
                    .ThenInclude(s => s.Lessons)
                .Include(c => c.Enrollments)
                .FirstOrDefaultAsync(c => c.Id == id);

            if (course == null) return NotFound();

            // استخدام _userManager بدلاً من userManager
            var userId = _userManager.GetUserId(User);

            if (!course.Enrollments.Any(e => e.StudentId == userId))
            {
                return Forbid();
            }

            var currentLesson = course.Sections
                .SelectMany(s => s.Lessons)
                .FirstOrDefault(l => l.Id == currentLessonId);

            if (currentLesson == null)
            {
                currentLesson = course.Sections.FirstOrDefault()?.Lessons.FirstOrDefault();
            }

            ViewBag.CurrentLesson = currentLesson;



            var completedLessons = await _context.LessonProgresses
                .Where(lp => lp.StudentId == userId && lp.IsCompleted)
                .Select(lp => lp.LessonId)
                .ToListAsync();

            ViewBag.CompletedLessonIds = completedLessons;

            return View(course);

        }
    }
}
