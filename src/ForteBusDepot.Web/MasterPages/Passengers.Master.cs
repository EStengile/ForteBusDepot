using System;
using System.Collections.Generic;
using System.Linq;
using System.Web;
using System.Web.UI;
using System.Web.UI.WebControls;

namespace ForteBusDepot.Web
{
    public partial class Passengers : System.Web.UI.MasterPage
    {

        // -- Public properties child pages can set ------

        /// <summary>Sets the browser tab title (appended to " - Forte Bus Depot").</summary>
        public string CurrentPageTitle
        {
            set { Page.Title = value + " - Forte Bus Depot"; }
        }

        /// <summary>
        /// Shows the yellow service-disruption banner beneath the navbar.
        /// Pass null or empty string to hide it.
        /// </summary>
        public string ServiceAlertMessage
        {
            set
            {
                if (!string.IsNullOrWhiteSpace(value))
                {
                    lblServiceAlert.Text = System.Web.HttpUtility.HtmlEncode(value);
                    pnlServiceAlert.Visible = true;
                }
                else
                {
                    pnlServiceAlert.Visible = false;
                }
            }
        }

        /// <summary>
        /// Controls the top announcement bar text and visibility.
        /// Pass null or empty to hide the bar entirely.
        /// </summary>
        protected void btnLogout_Click(object sender, EventArgs e)
        {
            Auth.SignOut(Context);
            Response.Redirect("~/Login.aspx");
        }
        public string AnnouncementText
        {
            set
            {
                if (!string.IsNullOrWhiteSpace(value))
                {
                    litAnnounce.Text = System.Web.HttpUtility.HtmlEncode(value);
                    pnlAnnounce.Visible = true;
                }
                else
                {
                    pnlAnnounce.Visible = false;
                }
            }
        }

        // -- Footer contact details (set once from config / DB) ------

        public string DepotPhone { set { litFooterPhone.Text = value; } }
        public string DepotEmail { set { litFooterEmail.Text = value; } }
        public string DepotAddress { set { litFooterAddress.Text = value; } }

        // -- Lifecycle ------
        protected void Page_Load(object sender, EventArgs e)
        {
            litYear.Text = DateTime.Now.Year.ToString();

            if (!IsPostBack)
            {
                LoadDepotInfo();
            }
        }

        /// <summary>
        /// NOVEMBER 2026: the footer and banners used to show preview text from the
        /// original template ("CityLink", a Johannesburg address, "Preview mode" and a
        /// sample Sandton delay). The footer now shows the depot's own details from
        /// Settings, and the two banners stay hidden: live delays are listed on Home,
        /// straight from the drivers' reports.
        /// </summary>
        private void LoadDepotInfo()
        {
            SystemSettingsService.Values settings = SystemSettingsService.Get();

            DepotPhone = Server.HtmlEncode(settings.ContactNumber);
            DepotEmail = Server.HtmlEncode(settings.SupportEmail);
            DepotAddress = Server.HtmlEncode(settings.SystemName) + ", East London";

            AnnouncementText = null;
            ServiceAlertMessage = null;
        }

        // -- Active nav helper ------

        /// <summary>
        /// Returns "active" when <paramref name="pageName"/> matches the current page.
        /// Usage in markup:  class="nav-item &lt;%= GetNavClass("Home") %&gt;"
        /// </summary>
        public string GetNavClass(string pageName)
        {
            string currentPage = System.IO.Path.GetFileNameWithoutExtension(
                Request.AppRelativeCurrentExecutionFilePath ?? "");

            return currentPage.Equals(pageName, StringComparison.OrdinalIgnoreCase)
                ? "active"
                : string.Empty;
        }
    }
}
