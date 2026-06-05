using Newtonsoft.Json;
using NUnit.Framework;
using BaseCore.Common;
using BaseCore.Entities;
using System;

namespace BaseCore.UnitTest
{
    public class UnitTestUserService : BaseConfigService
    {
        [SetUp]
        public void Setup()
        {
        }

        [Test]
        public void TestInsertUserSuccess()
        {
            var password = TokenHelper.HashPassword("123456", out var salt);
            var user = new User
            {
                FullName = "Vu Tuan",
                Email = "tuan@oriwave.com",
                Phone = "0919901195",
                PasswordHash = Convert.ToBase64String(salt) + "." + password,
                Address = "Duong Noi, Ha Dong",
                CreatedDate = DateTime.UtcNow,
                IsActive = true,
                Role = "tester"
            };

            var userResult = JsonConvert.SerializeObject(user);
            Console.WriteLine(userResult);

            Assert.That(user.Email, Is.EqualTo("tuan@oriwave.com"));
        }

        [Test]
        public void Test1()
        {
            Assert.Pass();
        }
    }
}
