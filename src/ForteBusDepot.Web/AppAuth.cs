using System;
using System.Web;
using System.Web.Security;
using ForteBusDepot.Core.Access;
using ForteBusDepot.Core.Security;

namespace ForteBusDepot.Web
{
    /// <summary>
    /// Sign-in, sign-out and role checks for the web site.
    ///
    /// The forms-authentication cookie is the proof of identity: it is encrypted and
    /// signed by ASP.NET, and carries the user's email (ticket name) and role (user data).
    /// Session only caches display details. Global.asax checks on every page that the
    /// session belongs to the same user as the cookie.
    ///
    /// The role rules themselves (who may open which folder, where each role lands) are
    /// in ForteBusDepot.Core.Access.RoleRules, where they are unit tested.
    /// </summary>
    public static class Auth
    {
        public const string SystemAdministrator = "System Administrator";
        public const string BusDriver = "BusDriver";
        public const string MaintenanceStaff = "Maintenance";
        public const string Passenger = "Passenger";

        /// <summary>Sign-in lifetime. The cookie is renewed while the user is active.</summary>
        public static readonly TimeSpan SessionLength = TimeSpan.FromMinutes(60);

        /// <summary>One shared throttle for the whole site (see LoginThrottle).</summary>
        public static readonly LoginThrottle LoginThrottle = new LoginThrottle();

        /// <summary>Issues the forms-authentication cookie, with the role in the ticket's user data.</summary>
        public static void SignIn(HttpContext context, string email, string roleName)
        {
            DateTime issuedAt = DateTime.Now;
            var ticket = new FormsAuthenticationTicket(
                1, email, issuedAt, issuedAt.Add(SessionLength), false, roleName, FormsAuthentication.FormsCookiePath);
            context.Response.Cookies.Add(CreateCookie(context, ticket));
        }

        /// <summary>The ticket from the auth cookie, or null if it is absent, expired or tampered with.</summary>
        public static FormsAuthenticationTicket GetTicket(HttpRequest request)
        {
            HttpCookie cookie = request.Cookies[FormsAuthentication.FormsCookieName];
            if (cookie == null || string.IsNullOrWhiteSpace(cookie.Value)) return null;

            try
            {
                FormsAuthenticationTicket ticket = FormsAuthentication.Decrypt(cookie.Value);
                return ticket != null && !ticket.Expired ? ticket : null;
            }
            catch (Exception)
            {
                // A tampered or unreadable cookie is treated as "not signed in".
                return null;
            }
        }

        /// <summary>Reads the role out of the auth cookie, or null if absent, expired or tampered with.</summary>
        public static string GetAuthenticatedRole(HttpRequest request)
        {
            FormsAuthenticationTicket ticket = GetTicket(request);
            return ticket == null ? null : ticket.UserData;
        }

        /// <summary>
        /// Sliding expiry: once more than half of the ticket's lifetime has passed, a fresh
        /// cookie is issued, so an active user is not signed out mid-task.
        /// </summary>
        public static void RenewIfOld(HttpContext context, FormsAuthenticationTicket ticket)
        {
            if (ticket == null) return;
            FormsAuthenticationTicket renewed = FormsAuthentication.RenewTicketIfOld(ticket);
            if (renewed != null && !ReferenceEquals(renewed, ticket) && renewed.Expiration != ticket.Expiration)
                context.Response.Cookies.Add(CreateCookie(context, renewed));
        }

        public static void SignOut(HttpContext context)
        {
            FormsAuthentication.SignOut();
            if (context.Session != null)
            {
                context.Session.Clear();
                context.Session.Abandon();
            }

            var expiredCookie = new HttpCookie(FormsAuthentication.FormsCookieName, string.Empty)
            {
                Expires = DateTime.UtcNow.AddDays(-1),
                HttpOnly = true,
                Secure = context.Request.IsSecureConnection
            };
            context.Response.Cookies.Add(expiredCookie);

            // A new session id after sign-out, so the old one cannot be reused.
            context.Response.Cookies.Add(new HttpCookie("ASP.NET_SessionId", string.Empty)
            {
                Expires = DateTime.UtcNow.AddDays(-1),
                HttpOnly = true
            });
        }

        /// <summary>Stops the browser serving a cached signed-in page after sign-out.</summary>
        public static void PreventCaching(HttpResponse response)
        {
            response.Cache.SetCacheability(HttpCacheability.NoCache);
            response.Cache.SetNoStore();
            response.Cache.SetExpires(DateTime.UtcNow.AddMinutes(-1));
            response.AppendHeader("Pragma", "no-cache");
        }

        public static string GetDashboardUrl(string roleName)
        {
            return RoleRules.DashboardUrl(RoleRules.Parse(roleName));
        }

        public static string GetDisplayName(string roleName)
        {
            return RoleRules.DisplayName(RoleRules.Parse(roleName));
        }

        public static bool IsRole(string actualRole, string expectedRole)
        {
            UserRole actual = RoleRules.Parse(actualRole);
            return actual != UserRole.Unknown && actual == RoleRules.Parse(expectedRole);
        }

        public static bool IsSystemAdministrator(string roleName)
        {
            return RoleRules.Parse(roleName) == UserRole.SystemAdministrator;
        }

        public static bool CanAccessPath(string roleName, string appRelativePath)
        {
            return RoleRules.CanAccessPath(RoleRules.Parse(roleName), appRelativePath);
        }

        private static HttpCookie CreateCookie(HttpContext context, FormsAuthenticationTicket ticket)
        {
            return new HttpCookie(FormsAuthentication.FormsCookieName, FormsAuthentication.Encrypt(ticket))
            {
                HttpOnly = true,
                Secure = FormsAuthentication.RequireSSL || context.Request.IsSecureConnection,
                Path = FormsAuthentication.FormsCookiePath
            };
        }
    }
}
