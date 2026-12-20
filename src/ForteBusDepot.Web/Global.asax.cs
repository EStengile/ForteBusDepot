using System;
using System.Web;
using System.Web.Security;
using System.Web.UI;

namespace ForteBusDepot.Web
{
    public class Global : HttpApplication
    {
        /// <summary>
        /// Authorises every .aspx request before the page runs:
        ///   1. a valid, unexpired auth cookie is required (except on the public pages);
        ///   2. the session must belong to the same user as the cookie, so a lost or
        ///      planted session never runs with someone else's identity;
        ///   3. the system status (Active / Maintenance / Offline) must allow the role;
        ///   4. the role must be allowed into the page's folder (RoleRules.CanAccessPath).
        /// Handlers (.ashx) do their own checks.
        /// </summary>
        protected void Application_AcquireRequestState(object sender, EventArgs e)
        {
            HttpContext context = HttpContext.Current;
            if (context == null || !context.Request.CurrentExecutionFilePath.EndsWith(".aspx", StringComparison.OrdinalIgnoreCase))
                return;

            string path = context.Request.AppRelativeCurrentExecutionFilePath;
            if (IsPublicPage(path)) return;

            FormsAuthenticationTicket ticket = Auth.GetTicket(context.Request);
            if (ticket == null || string.IsNullOrWhiteSpace(ticket.UserData))
            {
                Redirect(context, "~/Login.aspx");
                return;
            }

            string sessionEmail = context.Session == null ? null : context.Session["Email"] as string;
            if (!string.Equals(sessionEmail, ticket.Name, StringComparison.OrdinalIgnoreCase))
            {
                Auth.SignOut(context);
                Redirect(context, "~/Login.aspx?expired=1");
                return;
            }

            string roleName = ticket.UserData;
            Auth.PreventCaching(context.Response);
            Auth.RenewIfOld(context, ticket);
            context.Session["RoleName"] = roleName;

            // Settings > System Status. A user the current status keeps out is signed out
            // on their next page, not only refused at the next sign-in.
            if (!SystemSettingsService.AllowsRole(roleName))
            {
                Auth.SignOut(context);
                Redirect(context, "~/Login.aspx?closed=1");
                return;
            }

            if (!Auth.CanAccessPath(roleName, path))
                Redirect(context, "~/" + Auth.GetDashboardUrl(roleName));
        }

        /// <summary>
        /// Cross-site request forgery protection for Web Forms: tying view state to the
        /// signed-in user means a postback forged from another site, carrying someone
        /// else's view state, fails the view state check.
        /// </summary>
        protected void Application_PreRequestHandlerExecute(object sender, EventArgs e)
        {
            HttpContext context = HttpContext.Current;
            var page = context == null ? null : context.Handler as Page;
            if (page == null) return;

            FormsAuthenticationTicket ticket = Auth.GetTicket(context.Request);
            if (ticket != null && !string.IsNullOrEmpty(ticket.Name))
                page.ViewStateUserKey = ticket.Name;
        }

        protected void Application_PreSendRequestHeaders(object sender, EventArgs e)
        {
            HttpContext context = HttpContext.Current;
            if (context != null) context.Response.Headers.Remove("Server");
        }

        private static bool IsPublicPage(string path)
        {
            return path.Equals("~/Login.aspx", StringComparison.OrdinalIgnoreCase)
                || path.Equals("~/Register.aspx", StringComparison.OrdinalIgnoreCase)
                || path.Equals("~/Default.aspx", StringComparison.OrdinalIgnoreCase)
                || path.Equals("~/", StringComparison.OrdinalIgnoreCase);
        }

        private static void Redirect(HttpContext context, string url)
        {
            context.Response.Redirect(url, false);
            context.ApplicationInstance.CompleteRequest();
        }
    }
}
