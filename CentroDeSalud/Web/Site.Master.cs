using System;
using System.Web.UI;
using Dominio.Entidades;
using Negocio;

namespace Web
{
    public partial class SiteMaster : MasterPage
    {
        protected void Page_Load(object sender, EventArgs e)
        {
            Usuario usuario = Session["Usuario"] as Usuario;
            bool autenticado = usuario != null;
            navegacionAutenticada.Visible = autenticado;
            enlaceLogin.Visible = !autenticado;
            enlaceUsuarios.Visible = autenticado && usuario.Perfil != null &&
                usuario.Perfil.Id == UsuarioNegocio.PerfilAdministrador &&
                new UsuarioNegocio().esAdministradorActivo(usuario.Id);
        }

        protected void btnCerrarSesion_Click(object sender, EventArgs e)
        {
            Session.Clear();
            Session.Abandon();
            Response.Redirect(ResolveUrl("~/Login"));
        }
    }
}
