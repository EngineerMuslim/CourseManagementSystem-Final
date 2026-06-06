using CourseManagementSystem.Models;
using Microsoft.AspNetCore.Identity;

namespace CourseManagementSystem.Repository
{
    public interface IUserRepository
    {
        Task<ApplicationUser?> GetUserByIdAsync(string userId);
        Task<IdentityResult> UpdateUserAsync(ApplicationUser user);
        Task<string> UploadProfileImageAsync(IFormFile file, string oldImageUrl);
    }
}
