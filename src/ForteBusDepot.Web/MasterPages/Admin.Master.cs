using System;
using System.Collections.Generic;
using System.Linq;
using System.Web;
using System.Web.UI;
using System.Web.UI.WebControls;

namespace ForteBusDepot.Web
{
    public partial class Admin : System.Web.UI.MasterPage
    {

        // -- Properties child pages can set ------
        public string PageBreadcrumb
        {
            get => litBreadcrumb.Text;
            set => litBreadcrumb.Text = value;
        }

        // -- Page Load ------
        protected void Page_Load(object sender, EventArgs e)
        {
            // DATABASE / AUTH - disabled for UI preview (no SQL Server required)
            // if (Session["AdminUser"] == null)
            // {
            //     Response.Redirect("~/Login.aspx");
            //     return;
            // }
            if (!Auth.IsSystemAdministrator(Session["RoleName"]?.ToString()))
            {
                Response.Redirect("~/Login.aspx", false);
                Context.ApplicationInstance.CompleteRequest();
                return;
            }

            // Populate admin name & avatar initial from session
            string adminName = Session["FullName"]?.ToString() ?? "Administrator";
            litAdminName.Text = System.Web.HttpUtility.HtmlEncode(adminName);
            litAvatarInitial.Text = adminName.Length > 0
                                     ? System.Web.HttpUtility.HtmlEncode(adminName[0].ToString().ToUpperInvariant())
                                     : "A";

            string adminUser = Session["Email"]?.ToString();
            litAdminEmail.Text = !string.IsNullOrWhiteSpace(adminUser) && adminUser.Contains("@")
                ? System.Web.HttpUtility.HtmlEncode(adminUser)
                : "admin@fortedepot.co.za";

            // Footer year
            litYear.Text = DateTime.Now.Year.ToString();
        }

        // -- Helper used in .master markup for active nav state ------
        protected string IsActivePage(string pageName)
        {
            string currentPage = System.IO.Path.GetFileNameWithoutExtension(
                                     Request.AppRelativeCurrentExecutionFilePath ?? "");
            return currentPage.Equals(pageName, StringComparison.OrdinalIgnoreCase)
                   ? "active"
                   : string.Empty;
        }

        // -- Logout ------
        protected void btnLogout_Click(object sender, EventArgs e)
        {
            Auth.SignOut(Context);
            Response.Redirect("~/Login.aspx");
        }
    }
}
