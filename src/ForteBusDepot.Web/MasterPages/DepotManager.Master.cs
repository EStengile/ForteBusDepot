using System;
using System.Web.UI;

namespace ForteBusDepot.Web
{
    /// <summary>
    /// Master page shared by the pages that still live in the DepotManager/ folder.
    ///
    /// SPEC 1.2 - there is no longer a Depot Manager actor. These pages were deliberately
    /// NOT moved (spec 1.2 point 3), so this master survives, but it now serves the
    /// consolidated System Administrator and carries the same full navigation as
    /// Admin.Master.
    /// </summary>
    public partial class DepotManagerMaster : System.Web.UI.MasterPage
    {
        protected void Page_Load(object sender, EventArgs e)
        {
            // Global.asax already enforces folder access, but a second check here means a
            // page reached directly still cannot render manager screens to the wrong actor.
            if (!Auth.IsSystemAdministrator(Session["RoleName"] as string))
            {
                Response.Redirect("~/Login.aspx", false);
                Context.ApplicationInstance.CompleteRequest();
                return;
            }

            // Previously hard-coded to a student's name. Now driven by the session so the
            // sidebar always shows whoever is actually signed in.
            string fullName = Session["FullName"] as string;
            if (string.IsNullOrWhiteSpace(fullName)) fullName = "System Administrator";

            litSignedInAs.Text = Server.HtmlEncode(fullName) + " - " +
                                 Auth.GetDisplayName(Session["RoleName"] as string);
        }

        /// <summary>Returns "active" when the given page is the one currently rendering.</summary>
        protected string GetActiveClass(string pageName)
        {
            string currentPage = System.IO.Path.GetFileNameWithoutExtension(Request.Path);
            return currentPage.Equals(pageName, StringComparison.OrdinalIgnoreCase) ? "active" : string.Empty;
        }

        protected void btnLogout_Click(object sender, EventArgs e)
        {
            Auth.SignOut(Context);
            Response.Redirect("~/Login.aspx", false);
            Context.ApplicationInstance.CompleteRequest();
        }
    }
}
