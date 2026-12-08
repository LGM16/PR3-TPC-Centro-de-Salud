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
                txtObservaciones.Attributes["maxlength"] = txtObservaciones.MaxLength.ToString();
                cargarGrilla();
                cargarPacientes();
                cargarEspecialidades();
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
                lblMensaje.CssClass = "alert alert-danger d-block";
                lblMensaje.Visible = true;
            }
        }

        protected void gvTurnos_RowCommand(object sender, GridViewCommandEventArgs e)
        {
            if (e.CommandName != "CancelarTurno" ||
                !(e.CommandSource is Control control) ||
                !(control.NamingContainer is GridViewRow fila))
                return;

            int id = (int)gvTurnos.DataKeys[fila.RowIndex]["Id"];
            TurnoNegocio negocio = new TurnoNegocio();
            lblMensaje.Visible = true;
            lblMensaje.CssClass = "alert alert-danger d-block";

            try
            {
                negocio.cancelar(id);
            }
            catch (ArgumentException ex)
            {
                lblMensaje.Text = ex.Message;
                return;
            }
            catch (Exception)
            {
                lblMensaje.Text = "No se pudo cancelar el turno.";
                return;
            }

            lblMensaje.Text = "Turno cancelado. El horario quedó liberado.";
            lblMensaje.CssClass = "alert alert-success d-block";
            cargarGrilla();

            try
            {
                cargarHorariosDisponibles();
            }
            catch (Exception)
            {
                lblMensaje.Text = "El turno se canceló, pero no se pudieron actualizar los horarios.";
                lblMensaje.CssClass = "alert alert-warning d-block";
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
            ddlMedico.Items.Clear();
            ddlHorario.Items.Clear();

            if (int.TryParse(ddlEspecialidad.SelectedValue,
                out int idEspecialidad) && idEspecialidad > 0)
            {
                MedicoNegocio negocio = new MedicoNegocio();

                ddlMedico.DataSource = negocio.listar()
                    .FindAll(m => m.Activo &&
                        m.Especialidades.Exists(e => e.Id == idEspecialidad));

                ddlMedico.DataTextField = "NombreCompleto";
                ddlMedico.DataValueField = "Id";
                ddlMedico.DataBind();
            }

            ddlMedico.Items.Insert(0,
                new ListItem("-- Elegir médico --", "0"));
        }

        private void cargarPacientes()
        {
            PacienteNegocio negocio = new PacienteNegocio();

            ddlPaciente.DataSource = negocio.listar()
                    .FindAll(p => p.Activo); 
            ddlPaciente.DataTextField = "NombreCompleto";
            ddlPaciente.DataValueField = "Id";
            ddlPaciente.DataBind();
            ddlPaciente.Items.Insert(0,
                new ListItem("-- Elegir paciente --", "0"));
        }

        private void cargarEspecialidades()
        {
            EspecialidadNegocio negocio = new EspecialidadNegocio();
            ddlEspecialidad.DataSource = negocio.listar()
                    .FindAll(e => e.Activo);
            ddlEspecialidad.DataTextField = "Descripcion";
            ddlEspecialidad.DataValueField = "Id";
            ddlEspecialidad.DataBind();
            ddlEspecialidad.Items.Insert(0,
                new ListItem("-- Elegir especialidad --", "0"));
        }

        protected void ddlEspecialidad_SelectedIndexChanged(
            object sender, EventArgs e)
        {
            cargarMedicos();
        }


        protected void btnAceptar_Click(object sender, EventArgs e)
        {
            try
            {
                lblMensaje.Visible = false;

                if (!int.TryParse(ddlPaciente.SelectedValue, out int idPaciente) ||
                    idPaciente <= 0 ||
                    !int.TryParse(ddlEspecialidad.SelectedValue, out int idEspecialidad) ||
                    idEspecialidad <= 0 ||
                    !int.TryParse(ddlMedico.SelectedValue, out int idMedico) ||
                    idMedico <= 0 ||
                    !DateTime.TryParse(txtFecha.Text, out DateTime fecha) ||
                    !TimeSpan.TryParse(ddlHorario.SelectedValue, out TimeSpan hora))
                {
                    throw new ArgumentException("Completá todos los campos.");
                }

                Turno nuevo = new Turno();

                nuevo.Paciente = new Paciente();
                nuevo.Paciente.Id = idPaciente;

                nuevo.Medico = new Medico();
                nuevo.Medico.Id = idMedico;

                nuevo.Especialidad = new Especialidad();
                nuevo.Especialidad.Id = idEspecialidad;

                nuevo.Fecha = fecha;
                nuevo.Hora = hora;
                nuevo.Observaciones = txtObservaciones.Text;

                TurnoNegocio negocio = new TurnoNegocio();
                negocio.agregar(nuevo);

                cargarGrilla();
                cargarHorariosDisponibles();

                txtObservaciones.Text = "";

                lblMensaje.Text = "Turno registrado correctamente.";
                lblMensaje.CssClass = "alert alert-success d-block";
                lblMensaje.Visible = true;
            }
            catch (ArgumentException ex)
            {
                lblMensaje.Text = ex.Message;
                lblMensaje.CssClass = "alert alert-danger d-block";
                lblMensaje.Visible = true;
            }
            catch (Exception)
            {
                lblMensaje.Text = "No se pudo registrar el turno.";
                lblMensaje.CssClass = "alert alert-danger d-block";
                lblMensaje.Visible = true;
            }
        }
    }
}
