using System;
using System.Data.SqlClient;
using System.Globalization;
using System.Web.UI.WebControls;
using Dominio.Entidades;
using Dominio.Enums;
using Negocio;

namespace Web
{
    public partial class MisTurnos : PaginaAutenticada
    {
        protected void Page_Load(object sender, EventArgs e)
        {
            if (!IsPostBack)
            {
                txtFecha.Text = DateTime.Today.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
                consultarFecha();
            }
        }

        protected void btnConsultar_Click(object sender, EventArgs e)
        {
            consultarFecha();
        }

        protected void dgvMisTurnos_RowCommand(object sender, GridViewCommandEventArgs e)
        {
            if (e.CommandName != "Cerrar" && e.CommandName != "Inasistencia")
                return;

            Button boton = (Button)e.CommandSource;
            GridViewRow fila = (GridViewRow)boton.NamingContainer;
            DataKey turnoOriginal = dgvMisTurnos.DataKeys[fila.RowIndex];
            int idTurno = (int)turnoOriginal["Id"];
            DateTime fechaOriginal = (DateTime)turnoOriginal["Fecha"];
            TimeSpan horaOriginal = (TimeSpan)turnoOriginal["Hora"];
            EstadoTurno estadoOriginal = (EstadoTurno)turnoOriginal["Estado"];

            if (!puedeFinalizar(estadoOriginal, fechaOriginal, horaOriginal))
            {
                mostrarMensaje("El turno todavía no está disponible. Actualizá la agenda.", "danger");
                return;
            }

            Usuario usuario = (Usuario)Session["Usuario"];

            try
            {
                TurnoNegocio negocio = new TurnoNegocio();
                if (e.CommandName == "Cerrar")
                {
                    TextBox diagnostico = (TextBox)fila.FindControl("txtDiagnostico");
                    negocio.cerrarConDiagnostico(idTurno, usuario.Id, obtenerIdMedico(usuario),
                        fechaOriginal, horaOriginal, estadoOriginal, diagnostico.Text);
                    mostrarMensaje("Turno cerrado.", "success");
                }
                else
                {
                    negocio.marcarInasistencia(idTurno, usuario.Id, obtenerIdMedico(usuario),
                        fechaOriginal, horaOriginal, estadoOriginal);
                    mostrarMensaje("Inasistencia registrada.", "success");
                }
            }
            catch (ArgumentException ex)
            {
                mostrarMensaje(ex.Message, "danger");
                return;
            }
            catch (SqlException)
            {
                mostrarMensaje("No se pudo registrar el resultado del turno.", "danger");
                return;
            }

            try
            {
                cargarGrilla((DateTime)ViewState["FechaConsultada"]);
            }
            catch (SqlException)
            {
                mostrarMensaje("Se guardó el resultado. Volvé a consultar para actualizar la agenda.", "warning");
            }
        }

        protected bool puedeFinalizar(EstadoTurno estado, DateTime fecha, TimeSpan hora)
        {
            return (estado == EstadoTurno.Nuevo || estado == EstadoTurno.Reprogramado)
                && TurnoNegocio.horarioAlcanzado(fecha, hora);
        }

        protected string mostrarEstado(EstadoTurno estado)
        {
            if (estado == EstadoTurno.NoAsistio)
                return "No asistió";

            return estado.ToString();
        }

        private void consultarFecha()
        {
            lblMensaje.Visible = false;
            DateTime fecha;
            if (!DateTime.TryParseExact(txtFecha.Text, "yyyy-MM-dd", CultureInfo.InvariantCulture,
                DateTimeStyles.None, out fecha))
            {
                mostrarMensaje("Elegí una fecha válida.", "danger");
                return;
            }

            try
            {
                cargarGrilla(fecha);
            }
            catch (ArgumentException ex)
            {
                mostrarMensaje(ex.Message, "danger");
            }
            catch (SqlException)
            {
                mostrarMensaje("No se pudieron consultar los turnos.", "danger");
            }
        }

        private void cargarGrilla(DateTime fecha)
        {
            Usuario usuario = (Usuario)Session["Usuario"];
            dgvMisTurnos.DataSource = new TurnoNegocio().listarPorMedico(usuario.Id, obtenerIdMedico(usuario), fecha);
            dgvMisTurnos.DataBind();
            ViewState["FechaConsultada"] = fecha;
            txtFecha.Text = fecha.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
        }

        private int obtenerIdMedico(Usuario usuario)
        {
            if (usuario.Medico == null || usuario.Medico.Id <= 0)
                throw new ArgumentException("Tu cuenta no está vinculada a un médico.");

            return usuario.Medico.Id;
        }

        private void mostrarMensaje(string mensaje, string tipo)
        {
            lblMensaje.Text = mensaje;
            lblMensaje.CssClass = "alert alert-" + tipo + " d-block";
            lblMensaje.Visible = true;
        }
    }
}
