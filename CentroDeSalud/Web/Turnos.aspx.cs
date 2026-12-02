using System;
using System.Web.UI;
using Negocio;

namespace Web
{
    public partial class Turnos : Page
    {
        protected void Page_Load(object sender, EventArgs e)
        {
            if (!IsPostBack)
                cargarGrilla();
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
    }
}
