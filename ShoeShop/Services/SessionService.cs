using System;
using System.Data.Entity;
using System.Linq;

namespace ShoeShop.Services
{
    public static class SessionService
    {
        public static User CurrentUser { get; private set; }
        public static string FullName { get; private set; }
        public static string Role { get; private set; }
        public static bool IsLoggedIn { get; private set; }
        public static bool IsAdmin => Role == "Администратор";
        public static bool IsManager => Role == "Менеджер";
        public static bool CanFilterProducts => IsAdmin || IsManager;
        public static bool CanCalculatePurchase => IsAdmin || IsManager;
        public static bool CanViewOrders => IsAdmin || IsManager;
        public static bool CanManageProducts => IsAdmin;
        public static bool CanManageOrders => IsAdmin;
        public static event Action SessionChanged;

        public static bool Login(string login, string password)
        {
            using (var db = new ShoeShopEntities())
            {
                var user = db.Users.AsNoTracking().FirstOrDefault(u => u.Login == login);
                if (user == null || !string.Equals(user.Password, password, StringComparison.Ordinal))
                    return false;

                var role = db.Roles.Find(user.RoleId).Name;
                var fullName = db.People.Find(user.PersonId).FullName;
                CurrentUser = user;
                Role = role;
                FullName = fullName;
                IsLoggedIn = true;
            }
            SessionChanged?.Invoke();
            return true;
        }

        public static void LoginGuest()
        {
            CurrentUser = null;
            Role = "Гость";
            FullName = "Гость";
            IsLoggedIn = true;
            SessionChanged?.Invoke();
        }

        public static void Logout()
        {
            CurrentUser = null;
            Role = null;
            FullName = null;
            IsLoggedIn = false;
            SessionChanged?.Invoke();
        }
    }
}
