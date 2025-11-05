using Microsoft.AspNetCore.Identity;
using UserManagementService.Services.Interface;

namespace UserManagementService.Services
{
    public class PasswordService : IPasswordService
    {
        private readonly PasswordHasher<object> _hasher = new();
        private readonly object _userKey = new();

        public string Hash(string password)
        {
            return _hasher.HashPassword(_userKey, password);
        }

        public bool Verify(string hashed, string password)
        {
            var result = _hasher.VerifyHashedPassword(_userKey, hashed, password);
            return result == PasswordVerificationResult.Success ||
                   result == PasswordVerificationResult.SuccessRehashNeeded;
        }
    }
}
