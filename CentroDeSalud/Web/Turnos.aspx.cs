using Dominio.Entidades;
using Negocio;
using System;
using System.Web.UI;
using System.Web.UI.WebControls;

namespace Web
{
    public partial class Turnos : Page
    {
        protected void Page_Load(object sender, EventArgs e)
        {
            if (!IsPostBack)
            {
                cargarGrilla();
                cargarMedicos();
            }
        }

        private void cargarGrilla()
        {
            TurnoNegocio negocio = new TurnoNegocio();

            try
            {
                gvTurnos.DataSource = negocio.listar();
                gvTurnos.DataBind();
            }
            catch (Exception)
            {
                lblMensaje.Text = "No se pudo leer la lista de turnos.";
                lblMensaje.Visible = true;
            }
        }

        private void cargarHorariosDisponibles()
        {
            
            ddlHorario.Items.Clear();

            // Obtener el médico seleccionado
            if (!int.TryParse(ddlMedico.SelectedValue, out int medicoSeleccionado) || medicoSeleccionado <= 0)
                return;

            // Obtener la fecha seleccionada
            if (!DateTime.TryParse(txtFecha.Text, out DateTime fecha))
                return;

            // Consultar los horarios disponibles
            TurnoNegocio turnoNegocio = new TurnoNegocio();

            // Cargar los horarios en el desplegable
            ddlHorario.DataSource = turnoNegocio.horariosDisponibles(medicoSeleccionado, fecha);
            ddlHorario.DataBind();

        }
        protected void ddlMedico_SelectedIndexChanged(object sender, EventArgs e)
        {
            cargarHorariosDisponibles();
        }
        protected void txtFecha_TextChanged(object sender, EventArgs e)
        {
            cargarHorariosDisponibles();
        }

        private void cargarMedicos()
        {
            MedicoNegocio negocio = new MedicoNegocio();

            try
            {
                ddlMedico.DataSource = negocio.listar();
                ddlMedico.DataTextField = "NombreCompleto";
                ddlMedico.DataValueField = "Id";
                ddlMedico.DataBind();
                ddlMedico.Items.Insert(0, new System.Web.UI.WebControls.ListItem("-- Elegir médico --", "0"));
            }
            catch (Exception)
            {
                lblMensaje.Text = "No se pudo leer la lista de médicos.";
                lblMensaje.Visible = true;
            }
        }

    }
}
