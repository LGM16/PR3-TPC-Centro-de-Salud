<%@ Page Title="Login" Language="C#" MasterPageFile="~/Site.Master" AutoEventWireup="true" CodeBehind="Login.aspx.cs" Inherits="Web.Login" %>
<asp:Content ID="Content1" ContentPlaceHolderID="MainContent" runat="server">
    <main aria-labelledby="title">
        <h2 id="title" class="mt-3"><%: Title %></h2>
        <p id="sesionIniciada" runat="server" visible="false">Podés cerrar sesión desde el menú.</p>
        <div id="formularioLogin" runat="server" class="row">
            <div class="col-md-4">
                <div class="mb-3">
                    <asp:Label runat="server" AssociatedControlID="txtUsuario" CssClass="form-label">Usuario</asp:Label>
                    <asp:TextBox ID="txtUsuario" runat="server" CssClass="form-control" MaxLength="50"></asp:TextBox>
                </div>
                <div class="mb-3">
                    <asp:Label runat="server" AssociatedControlID="txtPass" CssClass="form-label">Contraseña</asp:Label>
                    <asp:TextBox ID="txtPass" runat="server" CssClass="form-control" TextMode="Password" ValidateRequestMode="Disabled" MaxLength="100"></asp:TextBox>
                </div>
                <asp:Button ID="btnIngresar" runat="server" Text="Ingresar" CssClass="btn btn-primary" OnClick="btnIngresar_Click" />
                <asp:Label ID="lblError" runat="server" CssClass="text-danger d-block mt-2" role="alert" Visible="false" />
            </div>
        </div>
    </main>
</asp:Content>
