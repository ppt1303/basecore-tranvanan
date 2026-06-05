using BaseCore.Common;
using BaseCore.Entities;
using BaseCore.Repository.EFCore;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace BaseCore.Services.Authen
{
    public interface IUserService
    {
        Task<User> Authenticate(string username, string password);
        Task<List<User>> GetAll();
        Task<User> GetById(string id);
        Task<User> Create(User user, string password);
        Task Update(User user, string password = null);
        Task Delete(string id);
        Task<(List<User> Users, int TotalCount)> Search(string keyword, int page, int pageSize);
    }

    public class UserService : IUserService
    {
        private readonly IUserRepositoryEF _userRepository;

        public UserService(IUserRepositoryEF userRepository)
        {
            _userRepository = userRepository;
        }

        public async Task<User> Authenticate(string username, string password)
        {
            if (string.IsNullOrEmpty(username) || string.IsNullOrEmpty(password))
                return null;

            var user = await _userRepository.GetByUsernameAsync(username);

            // check if username exists
            if (user == null)
                return null;

            // verify password using hash or plain text
            bool isValidPassword = false;

            var passwordParts = user.PasswordHash?.Split('.');
            if (passwordParts?.Length == 2)
            {
                byte[] salt;
                try
                {
                    salt = Convert.FromBase64String(passwordParts[0]);
                    isValidPassword = TokenHelper.IsValidPassword(password, salt, passwordParts[1]);
                }
                catch
                {
                    isValidPassword = false;
                }
            }
            else
            {
                // Plain text password (for seeded/legacy users)
                isValidPassword = (user.PasswordHash == password);
            }

            if (!isValidPassword)
            {
                Console.WriteLine($"Xác thực mật khẩu thất bại cho người dùng: {username}");
                return null;
            }

            Console.WriteLine($"Người dùng đăng nhập thành công: {username}");

            // authentication successful
            return user;
        }

        public async Task<List<User>> GetAll()
        {
            return (await _userRepository.GetAllAsync()).ToList();
        }

        public async Task<User> GetById(string id)
        {
            if (!int.TryParse(id, out var userId))
            {
                return null;
            }

            return await _userRepository.GetByIdAsync(userId);
        }

        public async Task<User> Create(User user, string password)
        {
            // Hash password with salt
            byte[] salt;
            var hash = TokenHelper.HashPassword(password, out salt);
            user.PasswordHash = Convert.ToBase64String(salt) + "." + hash;
            user.CreatedDate = DateTime.Now;
            user.IsActive = true;

            await _userRepository.AddAsync(user);
            return user;
        }

        public async Task Update(User user, string password = null)
        {
            if (!string.IsNullOrEmpty(password))
            {
                byte[] salt;
                var hash = TokenHelper.HashPassword(password, out salt);
                user.PasswordHash = Convert.ToBase64String(salt) + "." + hash;
            }
            await _userRepository.UpdateAsync(user);
        }

        public async Task Delete(string id)
        {
            if (!int.TryParse(id, out var userId))
            {
                return;
            }

            await _userRepository.DeleteByIdAsync(userId);
        }

        public async Task<(List<User> Users, int TotalCount)> Search(string keyword, int page, int pageSize)
        {
            return await _userRepository.SearchAsync(keyword, page, pageSize);
        }
    }
}
