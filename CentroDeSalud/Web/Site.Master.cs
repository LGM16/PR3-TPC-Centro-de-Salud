using System;
using System.Web.UI;
using Dominio.Entidades;

namespace Web
{
    public partial class SiteMaster : MasterPage
    {
        protected void Page_Load(object sender, EventArgs e)
        {
            bool autenticado = Session["Usuario"] is Usuario;
            navegacionAutenticada.Visible = autenticado;
            enlaceLogin.Visible = !autenticado;
        }

        protected void btnCerrarSesion_Click(object sender, EventArgs e)
        {
            Session.Clear();
            Session.Abandon();
            Response.Redirect(ResolveUrl("~/Login"));
        }
    }
}
