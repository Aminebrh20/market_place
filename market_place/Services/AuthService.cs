using System;
using System.Text.RegularExpressions;
using market_place.Data;
using market_place.Models;

namespace market_place.Services
{
    /// <summary>Inscription, connexion et utilisateur connecté.</summary>
    public static class AuthService
    {
        private static readonly UserRepository Users = new UserRepository();

        public static User CurrentUser { get; private set; }

        public static User Login(string login, string password)
        {
            if (string.IsNullOrWhiteSpace(login) || string.IsNullOrEmpty(password))
                throw new ArgumentException("Saisissez votre identifiant et votre mot de passe.");

            // Identifiant ET mot de passe sont sensibles à la casse (majuscules / minuscules).
            login = login.Trim();
            User u = Users.GetByLogin(login);
            bool exactLogin = u != null &&
                (string.Equals(u.UserName, login, StringComparison.Ordinal) ||
                 string.Equals(u.Email, login, StringComparison.Ordinal));
            if (!exactLogin || !PasswordHasher.Verify(password, u.PasswordHash))
                throw new UnauthorizedAccessException("Identifiant ou mot de passe incorrect.");

            CurrentUser = u;
            return u;
        }

        public static User Register(string userName, string email, string password, string confirm,
                                    string fullName, string phone, string city)
        {
            userName = (userName ?? "").Trim();
            email = (email ?? "").Trim();

            if (!Regex.IsMatch(userName, @"^[A-Za-z0-9_.-]{3,50}$"))
                throw new ArgumentException("Le nom d'utilisateur doit faire 3 à 50 caractères (lettres, chiffres, _ . -).");
            if (!IsValidEmail(email))
                throw new ArgumentException("Adresse e-mail invalide.");
            if (password == null || password.Length < 6)
                throw new ArgumentException("Le mot de passe doit contenir au moins 6 caractères.");
            if (password != confirm)
                throw new ArgumentException("Les deux mots de passe ne correspondent pas.");
            if (Users.UserNameExists(userName))
                throw new ArgumentException("Ce nom d'utilisateur est déjà pris.");
            if (Users.EmailExists(email))
                throw new ArgumentException("Cette adresse e-mail est déjà utilisée.");

            var u = new User
            {
                UserName = userName,
                Email = email,
                PasswordHash = PasswordHasher.Hash(password),
                FullName = NullIfEmpty(fullName),
                Phone = NullIfEmpty(phone),
                City = NullIfEmpty(city)
            };
            u.Id = Users.Create(u);
            CurrentUser = Users.GetById(u.Id);
            return CurrentUser;
        }

        public static void UpdateProfile(string email, string fullName, string phone, string city)
        {
            email = (email ?? "").Trim();
            if (!IsValidEmail(email)) throw new ArgumentException("Adresse e-mail invalide.");
            if (Users.EmailExists(email, CurrentUser.Id)) throw new ArgumentException("Cette adresse e-mail est déjà utilisée.");

            CurrentUser.Email = email;
            CurrentUser.FullName = NullIfEmpty(fullName);
            CurrentUser.Phone = NullIfEmpty(phone);
            CurrentUser.City = NullIfEmpty(city);
            Users.UpdateProfile(CurrentUser);
        }

        public static void ChangePassword(string current, string newPassword, string confirm)
        {
            if (!PasswordHasher.Verify(current ?? "", CurrentUser.PasswordHash))
                throw new ArgumentException("Mot de passe actuel incorrect.");
            if (newPassword == null || newPassword.Length < 6)
                throw new ArgumentException("Le nouveau mot de passe doit contenir au moins 6 caractères.");
            if (newPassword != confirm)
                throw new ArgumentException("Les deux mots de passe ne correspondent pas.");

            string hash = PasswordHasher.Hash(newPassword);
            Users.UpdatePassword(CurrentUser.Id, hash);
            CurrentUser.PasswordHash = hash;
        }

        public static void Logout()
        {
            CurrentUser = null;
        }

        private static bool IsValidEmail(string email)
        {
            return Regex.IsMatch(email ?? "", @"^[^@\s]+@[^@\s]+\.[^@\s]+$");
        }

        private static string NullIfEmpty(string s)
        {
            return string.IsNullOrWhiteSpace(s) ? null : s.Trim();
        }
    }
}
