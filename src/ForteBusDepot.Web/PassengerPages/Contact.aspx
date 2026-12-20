<%@ Page Title="" Language="C#" MasterPageFile="~/MasterPages/Passengers.Master" AutoEventWireup="true" CodeBehind="Contact.aspx.cs" Inherits="ForteBusDepot.Web.MasterPages.Contact" %>
<asp:Content ID="Content1" ContentPlaceHolderID="PageTitle" runat="server">
    Contact Depot
</asp:Content>

<asp:Content ID="Content2" ContentPlaceHolderID="MainContent" runat="server">

    <div class="passenger-home book-page contact-page">

        <div class="passenger-home-inner">

            <header class="admin-page-head book-page-head">
                <div class="admin-page-title-row">
                    <div class="admin-page-icon" aria-hidden="true">
                        <svg viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2">
                            <path d="M4 4h16c1.1 0 2 .9 2 2v12c0 1.1-.9 2-2 2H4c-1.1 0-2-.9-2-2V6c0-1.1.9-2 2-2z"/>
                            <polyline points="22,6 12,13 2,6"/>
                        </svg>
                    </div>
                    <div class="admin-page-title-text">
                        <h1>Contact depot</h1>
                    </div>
                </div>
                <span class="admin-page-divider" role="presentation"></span>
            </header>

            <div class="book-layout">

                <aside class="book-aside" aria-label="Depot information">

                    <article class="book-tip-card book-tip-card--navy">
                        <h3>
                            <svg viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2"><circle cx="12" cy="12" r="10"/><path d="M12 16v-4M12 8h.01"/></svg>
                            Customer support
                        </h3>
                        <p>Questions, feedback, or complaints - our depot team responds as soon as possible during operating hours.</p>
                    </article>

                    <article class="book-tip-card book-tip-card--navy book-tip-card--depot">
                        <h3>
                            <svg viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2"><path d="M22 16.92v3a2 2 0 0 1-2.18 2 19.79 19.79 0 0 1-8.63-3.07 19.5 19.5 0 0 1-7-2c9 5 20 0 20-11.5a4.5 4.5 0 0 0-.08-.83A7.72 7.72 0 0 0 23 3z"/></svg>
                            Depot details
                        </h3>
                        <div class="contact-depot-grid">
                            <div class="contact-depot-item">
                                <strong>Depot</strong>
                                <span><asp:Literal ID="litDepotName" runat="server" /></span>
                            </div>
                            <div class="contact-depot-item">
                                <strong>Hours</strong>
                                <span>Weekdays, 06:00 - 18:00</span>
                            </div>
                            <div class="contact-depot-item">
                                <strong>Phone</strong>
                                <span><asp:Literal ID="litDepotPhone" runat="server" /></span>
                            </div>
                            <div class="contact-depot-item">
                                <strong>Email</strong>
                                <span><asp:Literal ID="litDepotEmail" runat="server" /></span>
                            </div>
                        </div>
                    </article>

                </aside>

                <div class="book-form-card table-card">

                    <%-- November 2026: the message form saved nothing, so it is replaced by
                         the depot's own email address and phone number from Settings. No
                         database change was needed. --%>
                    <div class="book-form-section">
                        <h3><span class="step-num">1</span> Get in touch</h3>
                        <p>Email or phone the depot directly. Questions, feedback and complaints
                           are answered during operating hours.</p>
                        <p>Please include your ticket reference (for example FBD-261103-0007) if
                           your message is about a booking.</p>
                    </div>

                    <div class="book-form-actions">
                        <asp:HyperLink ID="hlEmailDepot" runat="server"
                            CssClass="btn-forte btn-forte--primary" Text="Email the depot" />
                        <asp:HyperLink ID="hlCallDepot" runat="server"
                            CssClass="btn-forte" Text="Call the depot" />
                    </div>

                </div>

            </div>

        </div>

    </div>

</asp:Content>
