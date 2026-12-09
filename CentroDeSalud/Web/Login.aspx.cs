using System;
using System.Data.SqlClient;
using System.Web.UI;
using Dominio.Entidades;
using Negocio;

namespace Web
{
    public partial class Login : Page
    {
        protected override void OnPreInit(EventArgs e)
        {
            base.OnPreInit(e);
            MasterPageFile = "~/Site.Master";
        }

        protected void btnIngresar_Click(object sender, EventArgs e)
        {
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
            Response.Redirect(ResolveUrl("~/"));
        }
    }
}
