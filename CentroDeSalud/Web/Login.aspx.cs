using System;
using System.Data.SqlClient;
using System.Web;
using System.Web.UI;
using Dominio.Entidades;
using Negocio;

namespace Web
{
    public partial class Login : Page
    {
        protected override void OnPreInit(EventArgs e)
        {
            Response.Cache.SetCacheability(HttpCacheability.NoCache);
            Response.Cache.SetNoStore();
            PaginaAutenticada.ActualizarUsuarioSesion(Session);
            base.OnPreInit(e);
            MasterPageFile = "~/Site.Master";
        }

        protected void Page_Load(object sender, EventArgs e)
        {
            bool autenticado = Session["Usuario"] is Usuario;
            formularioLogin.Visible = !autenticado;
            sesionIniciada.Visible = autenticado;
            if (autenticado)
                Title = "Sesión iniciada";
        }

        protected void btnIngresar_Click(object sender, EventArgs e)
        {
            if (Session["Usuario"] is Usuario)
                return;

            string clave = txtPass.Text;
            txtPass.Text = "";

            Usuario usuario;
            try
            {
                usuario = new UsuarioNegocio().autenticar(txtUsuario.Text, clave);
            }
            catch (SqlException)
            {
                lblError.Text = "No se pudo iniciar sesión. Intentá nuevamente.";
                lblError.Visible = true;
                return;
            }

            if (usuario == null)
            {
                lblError.Text = "El usuario o la contraseña no son correctos.";
                lblError.Visible = true;
                return;
            }

            Session["Usuario"] = usuario;
            if (PaginaAutenticada.PuedeAcceder(usuario, typeof(MisTurnos)))
                Response.Redirect(ResolveUrl("~/MisTurnos"));
            else
                Response.Redirect(ResolveUrl("~/"));
        }
    }
}
