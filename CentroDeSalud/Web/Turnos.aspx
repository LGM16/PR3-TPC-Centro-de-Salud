<%@ Page Title="Turnos" Language="C#" MasterPageFile="~/Site.Master" AutoEventWireup="true" CodeBehind="Turnos.aspx.cs" Inherits="Web.Turnos" %>
<asp:Content ID="Content1" ContentPlaceHolderID="MainContent" runat="server">
    <main aria-labelledby="title">
        <h2 id="title" class="mt-3"><%: Title %></h2>
        <asp:Panel ID="pnlAlta" runat="server">
            <h4>Nuevo turno</h4>
            <div class="row g-3 mb-3">
                <div class="col-md-4">
                    <asp:Label runat="server" AssociatedControlID="ddlPaciente" CssClass="form-label">Paciente</asp:Label>
                    <asp:DropDownList ID="ddlPaciente" runat="server" CssClass="form-select"><asp:ListItem Text="-- Elegir paciente --" Value="0" /></asp:DropDownList>
                </div>
                <div class="col-md-4">
                    <asp:Label runat="server" AssociatedControlID="ddlEspecialidad" CssClass="form-label">Especialidad</asp:Label>
                    <asp:DropDownList ID="ddlEspecialidad" runat="server" CssClass="form-select" AutoPostBack="true" OnSelectedIndexChanged="ddlEspecialidad_SelectedIndexChanged"><asp:ListItem Text="-- Elegir especialidad --" Value="0" /></asp:DropDownList>
                </div>
                <div class="col-md-4">
                    <asp:Label runat="server" AssociatedControlID="ddlMedico" CssClass="form-label">Médico</asp:Label>
                    <asp:DropDownList ID="ddlMedico" runat="server" CssClass="form-select" AutoPostBack="true" OnSelectedIndexChanged="ddlMedico_SelectedIndexChanged"><asp:ListItem Text="-- Elegir médico --" Value="0" /></asp:DropDownList>
                </div>
                <div class="col-md-4">
                    <asp:Label runat="server" AssociatedControlID="txtFecha" CssClass="form-label">Fecha</asp:Label>
                    <asp:TextBox ID="txtFecha" runat="server" CssClass="form-control" TextMode="Date" AutoPostBack="true" OnTextChanged="txtFecha_TextChanged"></asp:TextBox>
                </div>
                <div class="col-md-4">
                    <asp:Label runat="server" AssociatedControlID="ddlHorario" CssClass="form-label">Horario disponible</asp:Label>
                    <asp:DropDownList ID="ddlHorario" runat="server" CssClass="form-select"><asp:ListItem Text="-- Elegir horario --" Value="0" /></asp:DropDownList>
                </div>
                <div class="col-md-12">
                    <asp:Label runat="server" AssociatedControlID="txtObservaciones" CssClass="form-label">Causa de la consulta</asp:Label>
                    <asp:TextBox ID="txtObservaciones" runat="server" CssClass="form-control" TextMode="MultiLine" Rows="2" MaxLength="500"></asp:TextBox>
                </div>
            </div>
            <div class="mb-4">
                <asp:Button ID="btnAceptar" runat="server" Text="Guardar" CssClass="btn btn-primary" OnClick="btnAceptar_Click" />
                <asp:Button ID="btnCancelar" runat="server" Text="Cancelar" CssClass="btn btn-secondary" />
            </div>
        </asp:Panel>

        <h4>Turnos</h4>
        <asp:Label ID="lblMensaje" runat="server" Visible="false" CssClass="alert alert-danger d-block"></asp:Label>
        <asp:Panel ID="pnlReprogramar" runat="server" Visible="false" CssClass="border rounded p-3 mb-3">
            <h5><asp:Label ID="lblTituloReprogramar" runat="server" /></h5>
            <div class="row g-3 mb-3">
                <div class="col-md-4">
                    <asp:Label runat="server" AssociatedControlID="txtNuevaFecha" CssClass="form-label">Nueva fecha</asp:Label>
                    <asp:TextBox ID="txtNuevaFecha" runat="server" CssClass="form-control" TextMode="Date"
                        AutoPostBack="true" OnTextChanged="txtNuevaFecha_TextChanged" />
                </div>
                <div class="col-md-4">
                    <asp:Label runat="server" AssociatedControlID="ddlNuevoHorario" CssClass="form-label">Nuevo horario</asp:Label>
                    <asp:DropDownList ID="ddlNuevoHorario" runat="server" CssClass="form-select" />
                </div>
            </div>
            <asp:Button ID="btnConfirmarReprogramacion" runat="server" Text="Confirmar cambio" CssClass="btn btn-primary"
                OnClick="btnConfirmarReprogramacion_Click" />
            <asp:Button ID="btnSalirReprogramacion" runat="server" Text="Salir sin guardar" CssClass="btn btn-secondary"
                CausesValidation="false" OnClick="btnSalirReprogramacion_Click" />
        </asp:Panel>
        <asp:GridView ID="gvTurnos" runat="server" AutoGenerateColumns="false" DataKeyNames="Id" OnRowCommand="gvTurnos_RowCommand"
            CssClass="table table-striped" ShowHeaderWhenEmpty="true" EmptyDataText="Todavía no hay turnos para mostrar.">
            <Columns>
                <asp:BoundField HeaderText="Número" DataField="Id" />
                <asp:TemplateField HeaderText="Paciente">
                    <ItemTemplate><%#: Eval("Paciente.NombreCompleto") %></ItemTemplate>
                </asp:TemplateField>
                <asp:TemplateField HeaderText="Médico">
                    <ItemTemplate><%#: Eval("Medico.NombreCompleto") %></ItemTemplate>
                </asp:TemplateField>
                <asp:TemplateField HeaderText="Especialidad">
                    <ItemTemplate><%#: Eval("Especialidad.Descripcion") %></ItemTemplate>
                </asp:TemplateField>
                <asp:BoundField HeaderText="Fecha" DataField="Fecha" DataFormatString="{0:dd/MM/yyyy}" />
                <asp:TemplateField HeaderText="Hora">
                    <ItemTemplate><%# ((TimeSpan)Eval("Hora")).ToString(@"hh\:mm") %></ItemTemplate>
                </asp:TemplateField>
                <asp:TemplateField HeaderText="Estado">
                    <ItemTemplate><%#: (Dominio.Enums.EstadoTurno)Eval("Estado") == Dominio.Enums.EstadoTurno.NoAsistio ? "No asistió" : Eval("Estado").ToString() %></ItemTemplate>
                </asp:TemplateField>
                <asp:TemplateField HeaderText="Acciones">
                    <ItemTemplate>
                        <asp:Button ID="btnReprogramarTurno" runat="server" Text="Reprogramar"
                            CommandName="ReprogramarTurno" CausesValidation="false" CssClass="btn btn-outline-primary btn-sm"
                            Visible='<%# (Dominio.Enums.EstadoTurno)Eval("Estado") == Dominio.Enums.EstadoTurno.Nuevo || (Dominio.Enums.EstadoTurno)Eval("Estado") == Dominio.Enums.EstadoTurno.Reprogramado %>' />
                        <asp:Button ID="btnCancelarTurno" runat="server" Text="Cancelar turno"
                            CommandName="CancelarTurno" CausesValidation="false" CssClass="btn btn-outline-danger btn-sm"
                            Visible='<%# (Dominio.Enums.EstadoTurno)Eval("Estado") == Dominio.Enums.EstadoTurno.Nuevo || (Dominio.Enums.EstadoTurno)Eval("Estado") == Dominio.Enums.EstadoTurno.Reprogramado %>'
                            OnClientClick="return confirm('¿Cancelar este turno y liberar su horario?');" />
                    </ItemTemplate>
                </asp:TemplateField>
            </Columns>
        </asp:GridView>
    </main>
</asp:Content>
