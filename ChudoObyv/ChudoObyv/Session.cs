using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace ChudoObyv
{
    /// <summary>
    /// Текущая авторизованная сессия. Простой статический класс для учебного проекта.
    /// </summary>
    public static class Session
    {
        public static int? UserId { get; set; }
        public static string? Login { get; set; }
        public static string? FullName { get; set; }
        public static string? RoleName { get; set; }

        public static bool IsAuthenticated => UserId.HasValue;

        public static bool IsManagerOrAdmin => RoleName == "Менеджер" || RoleName == "Администратор";

        public static bool IsAdmin => RoleName == "Администратор";

        public static void Clear()
        {
            UserId = null;
            Login = null;
            FullName = null;
            RoleName = null;
        }
    }
}
