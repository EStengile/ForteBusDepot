using System;
using System.Web.UI;

namespace ForteBusDepot.Web.MasterPages
{
    /// <summary>
    /// Contact Depot.
    ///
    /// NOVEMBER 2026: the message form was a preview that saved nothing. The group
    /// chose not to add a table for messages, so the page now gives the depot's own
    /// contact details from Settings (System Name, Support Email and Contact Number),
    /// with an "Email the depot" link that opens the passenger's email app and a
    /// "Call the depot" link that dials on a phone.
    /// </summary>
    public partial class Contact : System.Web.UI.Page
    {
        protected void Page_Load(object sender, EventArgs e)
        {
            SystemSettingsService.Values settings = SystemSettingsService.Get();

            litDepotName.Text  = Server.HtmlEncode(settings.SystemName);
            litDepotPhone.Text = Server.HtmlEncode(settings.ContactNumber);
            litDepotEmail.Text = Server.HtmlEncode(settings.SupportEmail);

            hlEmailDepot.NavigateUrl = "mailto:" + settings.SupportEmail
                + "?subject=" + Uri.EscapeDataString(settings.SystemName + " enquiry");
            hlEmailDepot.Text = "Email " + settings.SupportEmail;

            string dial = new string(Array.FindAll(settings.ContactNumber.ToCharArray(),
                                                   c => char.IsDigit(c) || c == '+'));
            hlCallDepot.NavigateUrl = "tel:" + dial;
            hlCallDepot.Text = "Call " + settings.ContactNumber;
        }
    }
}
