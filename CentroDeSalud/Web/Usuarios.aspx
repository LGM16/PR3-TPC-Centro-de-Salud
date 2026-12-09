<%@ Page Title="Usuarios" Language="C#" MasterPageFile="~/Site.Master" AutoEventWireup="true" CodeBehind="Usuarios.aspx.cs" Inherits="Web.Usuarios" %>

<asp:Content ID="BodyContent" ContentPlaceHolderID="MainContent" runat="server">
    <main aria-labelledby="title">
        <h2 id="title" class="mt-3"><%: Title %></h2>
        <asp:Label ID="lblMensaje" runat="server" Visible="false" CssClass="alert alert-danger d-block" role="alert" />

        <asp:Panel runat="server" DefaultButton="btnGuardar" CssClass="mb-4">
            <h3 class="h5"><asp:Literal ID="litFormulario" runat="server" Text="Nuevo usuario" /></h3>
            <div class="row g-3 mb-3">
                <div class="col-sm-6 col-lg-3">
                    <asp:Label runat="server" AssociatedControlID="txtNombre" Text="Nombre de usuario" CssClass="form-label" />
                    <asp:TextBox ID="txtNombre" runat="server" CssClass="form-control" MaxLength="50" />
                </div>
                <div class="col-sm-6 col-lg-3">
                    <asp:Label runat="server" AssociatedControlID="txtClave" Text="Clave" CssClass="form-label" />
                    <div>
                        <asp:CheckBox ID="chkCambiarClave" runat="server" Text="Cambiar contraseña" Visible="false" />
                    </div>
                    <asp:TextBox ID="txtClave" runat="server" TextMode="Password" ValidateRequestMode="Disabled" CssClass="form-control"
                        MaxLength="100" autocomplete="new-password" />
                    <asp:Label ID="lblAyudaClave" runat="server" CssClass="form-text"
                        Text="Hasta 100 caracteres." />
                </div>
                <div class="col-sm-6 col-lg-3">
                    <asp:Label runat="server" AssociatedControlID="ddlPerfil" Text="Perfil" CssClass="form-label" />
                    <asp:DropDownList ID="ddlPerfil" runat="server" ClientIDMode="Static" CssClass="form-select" />
                </div>
                <asp:Panel ID="pnlMedico" runat="server" ClientIDMode="Static" CssClass="col-sm-6 col-lg-3">
                    <asp:Label runat="server" AssociatedControlID="ddlMedico" Text="Médico" CssClass="form-label" />
                    <asp:DropDownList ID="ddlMedico" runat="server" ClientIDMode="Static" CssClass="form-select" />
                </asp:Panel>
            </div>
            <asp:Button ID="btnGuardar" runat="server" Text="Guardar" CssClass="btn btn-primary" OnClick="btnGuardar_Click" />
            <asp:Button ID="btnCancelar" runat="server" Text="Cancelar edición" CssClass="btn btn-outline-secondary"
                CausesValidation="false" OnClick="btnCancelar_Click" Visible="false" />
        </asp:Panel>

        <div class="table-responsive">
            <asp:GridView ID="gvUsuarios" runat="server" AutoGenerateColumns="false" CssClass="table table-striped"
                EmptyDataText="No hay usuarios registrados." OnRowCommand="gvUsuarios_RowCommand">
                <Columns>
                    <asp:BoundField HeaderText="Usuario" DataField="NombreUsuario" />
                    <asp:BoundField HeaderText="Perfil" DataField="Perfil.Descripcion" />
                    <asp:TemplateField HeaderText="Médico">
                        <ItemTemplate><%#: nombreMedico((Dominio.Entidades.Medico)Eval("Medico")) %></ItemTemplate>
                    </asp:TemplateField>
                    <asp:TemplateField HeaderText="Estado">
                        <ItemTemplate><%# (bool)Eval("Activo") ? "Activo" : "Inactivo" %></ItemTemplate>
                    </asp:TemplateField>
                    <asp:TemplateField HeaderText="Acciones">
                        <ItemTemplate>
                            <asp:LinkButton runat="server" Text="Editar" CommandName="Editar"
                                CommandArgument='<%# Eval("Id") %>' CssClass="btn btn-sm btn-outline-primary" CausesValidation="false" />
                            <asp:LinkButton runat="server" Text='<%# (bool)Eval("Activo") ? "Dar de baja" : "Reactivar" %>'
                                CommandName='<%# (bool)Eval("Activo") ? "Baja" : "Alta" %>' CommandArgument='<%# Eval("Id") %>'
                                Visible='<%# (int)Eval("Id") != Administrador.Id %>'
                                CssClass="btn btn-sm btn-outline-secondary" CausesValidation="false" />
                        </ItemTemplate>
                    </asp:TemplateField>
                </Columns>
            </asp:GridView>
        </div>
    </main>
    <script>
        const perfilUsuario = document.getElementById('ddlPerfil');
        const medicoUsuario = document.getElementById('ddlMedico');
        const campoMedico = document.getElementById('pnlMedico');

        function actualizarCampoMedico() {
            const requiereMedico = perfilUsuario.value === '<%= Negocio.UsuarioNegocio.PerfilMedico %>';
            campoMedico.hidden = !requiereMedico;
            if (!requiereMedico) {
                medicoUsuario.value = '';
            }
        }

        perfilUsuario.addEventListener('change', actualizarCampoMedico);
        actualizarCampoMedico();
    </script>
</asp:Content>
