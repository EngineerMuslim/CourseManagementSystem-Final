using CourseManagementSystem.Models;
using Microsoft.AspNetCore.Identity;

namespace CourseManagementSystem.Repository
{
    public class UserRepository : IUserRepository
    {
        private readonly UserManager<ApplicationUser> _userManager;
        private readonly IWebHostEnvironment _env;

        public UserRepository(UserManager<ApplicationUser> userManager, IWebHostEnvironment env)
        {
            _userManager = userManager;
            _env = env;
        }

        public async Task<ApplicationUser?> GetUserByIdAsync(string userId)
        {
            return await _userManager.FindByIdAsync(userId);
        }

        public async Task<IdentityResult> UpdateUserAsync(ApplicationUser user)
        {
            return await _userManager.UpdateAsync(user);
        }

        public async Task<string> UploadProfileImageAsync(IFormFile file, string oldImageUrl)
        {
            // 1. Validation: التأكد من أن الملف ليس فارغاً
            if (file == null || file.Length == 0)
            {
                throw new ArgumentException("Please select a valid image file.");
            }

            // 2. Validation: الحجم لا يتعدى 2 ميجا بايت (2 * 1024 * 1024 بايت)
            long maxFileSize = 2 * 1024 * 1024;
            if (file.Length > maxFileSize)
            {
                throw new ArgumentException("Image size cannot exceed 2 MB.");
            }

            // 3. Validation: التأكد من الامتداد المسموح به فقط
            var ext = Path.GetExtension(file.FileName).ToLower();
            var allowedExtensions = new[] { ".jpg", ".jpeg", ".png", ".webp" };

            if (!allowedExtensions.Contains(ext))
            {
                throw new ArgumentException("Only .jpg, .jpeg, .png, and .webp images are allowed.");
            }

            // ── مسح الصورة القديمة لو موجودة ──────────────────────────────
            if (!string.IsNullOrEmpty(oldImageUrl))
            {
                var oldPath = Path.Combine(_env.WebRootPath, oldImageUrl.TrimStart('/'));
                if (File.Exists(oldPath))
                {
                    File.Delete(oldPath);
                }
            }

            // ── رفع الصورة الجديدة وحفظها ─────────────────────────────────
            var uploadsFolder = Path.Combine(_env.WebRootPath, "uploads", "profiles");
            Directory.CreateDirectory(uploadsFolder);

            var fileName = $"{Guid.NewGuid()}{ext}";
            var filePath = Path.Combine(uploadsFolder, fileName);

            using (var stream = new FileStream(filePath, FileMode.Create))
            {
                await file.CopyToAsync(stream);
            }

            return $"/uploads/profiles/{fileName}";
        }
    }
}