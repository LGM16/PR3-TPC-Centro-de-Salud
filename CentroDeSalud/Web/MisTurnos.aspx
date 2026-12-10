<%@ Page Title="Mis turnos" Language="C#" MasterPageFile="~/Site.Master" AutoEventWireup="true" CodeBehind="MisTurnos.aspx.cs" Inherits="Web.MisTurnos" %>

<asp:Content ID="Contenido" ContentPlaceHolderID="MainContent" runat="server">
    <h1 class="mt-3">Mis turnos</h1>

    <asp:Panel ID="pnlFecha" runat="server" CssClass="d-flex align-items-end gap-2 mb-3" DefaultButton="btnConsultar">
        <div>
            <asp:Label runat="server" AssociatedControlID="txtFecha" CssClass="form-label" Text="Fecha" />
            <asp:TextBox ID="txtFecha" runat="server" TextMode="Date" CssClass="form-control" />
        </div>
        <asp:Button ID="btnConsultar" runat="server" CssClass="btn btn-primary" Text="Consultar" OnClick="btnConsultar_Click" />
    </asp:Panel>

    <asp:Label ID="lblMensaje" runat="server" Visible="false" role="status" />

    <div class="table-responsive">
        <asp:GridView ID="dgvMisTurnos" runat="server" CssClass="table table-striped align-middle" AutoGenerateColumns="false"
            DataKeyNames="Id,Fecha,Hora,Estado" EmptyDataText="No tenés turnos para esta fecha." OnRowCommand="dgvMisTurnos_RowCommand">
            <Columns>
                <asp:BoundField DataField="Hora" HeaderText="Hora" DataFormatString="{0:hh\:mm}" />
                <asp:TemplateField HeaderText="Paciente">
                    <ItemTemplate><%#: Eval("Paciente.NombreCompleto") %></ItemTemplate>
                </asp:TemplateField>
                <asp:TemplateField HeaderText="Especialidad">
                    <ItemTemplate><%#: Eval("Especialidad.Descripcion") %></ItemTemplate>
                </asp:TemplateField>
                <asp:BoundField DataField="Observaciones" HeaderText="Motivo" />
                <asp:TemplateField HeaderText="Estado">
                    <ItemTemplate><%#: mostrarEstado((Dominio.Enums.EstadoTurno)Eval("Estado")) %></ItemTemplate>
                </asp:TemplateField>
                <asp:TemplateField HeaderText="Diagnóstico y acciones">
                    <ItemTemplate>
                        <%#: Eval("Diagnostico") %>
                        <asp:Panel runat="server" Visible='<%# puedeFinalizar((Dominio.Enums.EstadoTurno)Eval("Estado"), (DateTime)Eval("Fecha"), (TimeSpan)Eval("Hora")) %>'>
                            <asp:Label runat="server" AssociatedControlID="txtDiagnostico" CssClass="form-label" Text="Diagnóstico (hasta 1000 caracteres)" />
                            <asp:TextBox ID="txtDiagnostico" runat="server" TextMode="MultiLine" Rows="2" CssClass="form-control mb-2" />
                            <asp:Button ID="btnCerrar" runat="server" Text="Cerrar turno" CommandName="Cerrar" CssClass="btn btn-sm btn-primary" />
                            <asp:Button ID="btnInasistencia" runat="server" Text="No asistió" CommandName="Inasistencia" CssClass="btn btn-sm btn-outline-secondary" />
                        </asp:Panel>
                    </ItemTemplate>
                </asp:TemplateField>
            </Columns>
        </asp:GridView>
    </div>
</asp:Content>
