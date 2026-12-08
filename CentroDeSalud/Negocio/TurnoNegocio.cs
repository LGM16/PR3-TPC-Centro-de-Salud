using System;
using System.Collections.Generic;
using System.Data.SqlClient;
using Dominio.Entidades;
using Dominio.Enums;

namespace Negocio
{
    public class TurnoNegocio
    {
        public List<Turno> listar()
        {
            List<Turno> lista = new List<Turno>();
            AccesoDatos datos = new AccesoDatos();

            try
            {
                datos.setearConsulta(
                    @"SELECT T.Id, T.Fecha, T.Hora, T.Observaciones, T.Diagnostico, T.IdEstado, T.FechaAlta,
                             P.Id AS IdPaciente, P.Nombre AS NombrePaciente, P.Apellido AS ApellidoPaciente,
                             M.Id AS IdMedico, M.Nombre AS NombreMedico, M.Apellido AS ApellidoMedico,
                             E.Id AS IdEspecialidad, E.Descripcion AS Especialidad
                      FROM TURNOS T
                      INNER JOIN PACIENTES P ON T.IdPaciente = P.Id
                      INNER JOIN MEDICOS M ON T.IdMedico = M.Id
                      INNER JOIN ESPECIALIDADES E ON T.IdEspecialidad = E.Id
                      ORDER BY T.Fecha, T.Hora, T.Id");
                datos.ejecutarLectura();

                while (datos.Lector.Read())
                {
                    Turno aux = new Turno();
                    aux.Id = (int)datos.Lector["Id"];
                    aux.Fecha = (DateTime)datos.Lector["Fecha"];
                    aux.Hora = (TimeSpan)datos.Lector["Hora"];
                    aux.Observaciones = (string)datos.Lector["Observaciones"];
                    aux.Diagnostico = datos.Lector["Diagnostico"] as string;
                    aux.Estado = (EstadoTurno)(int)datos.Lector["IdEstado"];
                    aux.FechaAlta = (DateTime)datos.Lector["FechaAlta"];

                    aux.Paciente = new Paciente();
                    aux.Paciente.Id = (int)datos.Lector["IdPaciente"];
                    aux.Paciente.Nombre = (string)datos.Lector["NombrePaciente"];
                    aux.Paciente.Apellido = (string)datos.Lector["ApellidoPaciente"];

                    aux.Medico = new Medico();
                    aux.Medico.Id = (int)datos.Lector["IdMedico"];
                    aux.Medico.Nombre = (string)datos.Lector["NombreMedico"];
                    aux.Medico.Apellido = (string)datos.Lector["ApellidoMedico"];

                    aux.Especialidad = new Especialidad();
                    aux.Especialidad.Id = (int)datos.Lector["IdEspecialidad"];
                    aux.Especialidad.Descripcion = (string)datos.Lector["Especialidad"];

                    lista.Add(aux);
                }

                return lista;
            }
            finally
            {
                datos.cerrarConexion();
            }
        }

        public List<TimeSpan> horariosDisponibles(int idMedico, DateTime fecha)
        {
            DateTime ahora = DateTime.Now;
            if (idMedico <= 0 || fecha.Date < ahora.Date)
                return new List<TimeSpan>();

            List<TimeSpan> horarios = obtenerHorariosDeJornada(idMedico);
            if (horarios.Count == 0)
                return horarios;

            List<TimeSpan> ocupados = obtenerHorariosOcupados(idMedico, fecha, porMedico: true);
            horarios.RemoveAll(hora => fecha.Date.Add(hora) <= ahora || ocupados.Contains(hora));
            return horarios;
        }

        private List<TimeSpan> obtenerHorariosDeJornada(int idMedico)
        {
            List<TimeSpan> horarios = new List<TimeSpan>();
            TimeSpan duracion = TimeSpan.FromHours(1);
            AccesoDatos datos = new AccesoDatos();

            try
            {
                datos.setearConsulta(
                    @"SELECT TT.HoraEntrada, TT.HoraSalida
                      FROM MEDICOS M
                      INNER JOIN TURNOS_TRABAJO TT ON TT.Id = M.IdTurnoTrabajo
                      WHERE M.Id = @idMedico AND M.Activo = 1 AND TT.Activo = 1");
                datos.setearParametro("@idMedico", idMedico);
                datos.ejecutarLectura();

                if (datos.Lector.Read())
                {
                    TimeSpan entrada = (TimeSpan)datos.Lector["HoraEntrada"];
                    TimeSpan salida = (TimeSpan)datos.Lector["HoraSalida"];

                    for (TimeSpan hora = entrada; hora + duracion <= salida; hora += duracion)
                        horarios.Add(hora);
                }

                return horarios;
            }
            finally
            {
                datos.cerrarConexion();
            }
        }

        private List<TimeSpan> obtenerHorariosOcupados(int id, DateTime fecha, bool porMedico)
        {
            List<TimeSpan> horarios = new List<TimeSpan>();
            AccesoDatos datos = new AccesoDatos();

            try
            {
                string filtro;
                if (porMedico)
                    filtro = "IdMedico = @id";
                else
                    filtro = "IdPaciente = @id";

                datos.setearConsulta(
                    @"SELECT Hora FROM TURNOS
                      WHERE Fecha = @fecha AND IdEstado <> @cancelado AND " + filtro);
                datos.setearParametro("@id", id);
                datos.setearParametro("@fecha", fecha.Date);
                datos.setearParametro("@cancelado", (int)EstadoTurno.Cancelado);
                datos.ejecutarLectura();

                while (datos.Lector.Read())
                    horarios.Add((TimeSpan)datos.Lector["Hora"]);

                return horarios;
            }
            finally
            {
                datos.cerrarConexion();
            }
        }

        private void validarPacienteYEspecialidad(Turno turno)
        {
            AccesoDatos datos = new AccesoDatos();

            try
            {
                datos.setearConsulta(
                    @"SELECT
                          (
                              SELECT COUNT(*) FROM PACIENTES WHERE Id = @paciente AND Activo = 1
                          ) AS CantidadPacientesActivos,
                          (
                              SELECT COUNT(*)
                              FROM MEDICOS_ESPECIALIDADES ME
                              INNER JOIN ESPECIALIDADES E ON E.Id = ME.IdEspecialidad
                              WHERE ME.IdMedico = @medico AND E.Id = @especialidad AND E.Activo = 1
                          ) AS CantidadEspecialidadesHabilitadas");
                datos.setearParametro("@paciente", turno.Paciente.Id);
                datos.setearParametro("@medico", turno.Medico.Id);
                datos.setearParametro("@especialidad", turno.Especialidad.Id);
                datos.ejecutarLectura();
                datos.Lector.Read();

                if ((int)datos.Lector["CantidadPacientesActivos"] == 0)
                    throw new ArgumentException("Seleccioná un paciente activo.");

                if ((int)datos.Lector["CantidadEspecialidadesHabilitadas"] == 0)
                    throw new ArgumentException("El médico debe atender en la especialidad activa seleccionada.");
            }
            finally
            {
                datos.cerrarConexion();
            }
        }

        private string validarAlta(Turno turno)
        {
            if (turno == null || turno.Paciente == null || turno.Paciente.Id <= 0)
                throw new ArgumentException("Seleccioná un paciente válido.");
            if (turno.Medico == null || turno.Medico.Id <= 0)
                throw new ArgumentException("Seleccioná un médico válido.");
            if (turno.Especialidad == null || turno.Especialidad.Id <= 0)
                throw new ArgumentException("Seleccioná una especialidad válida.");

            TimeSpan hora = turno.Hora;
            if (hora < TimeSpan.Zero || hora >= TimeSpan.FromHours(24) || hora != TimeSpan.FromHours(hora.Hours))
                throw new ArgumentException("El turno debe empezar en una hora entera.");
            if (turno.Fecha.Date.Add(hora) <= DateTime.Now)
                throw new ArgumentException("Elegí una fecha y hora futuras para el turno.");

            if (string.IsNullOrWhiteSpace(turno.Observaciones))
                throw new ArgumentException("Ingresá el motivo de la consulta.");

            string motivo = turno.Observaciones.Trim();
            if (motivo.Length > 500)
                throw new ArgumentException("El motivo de la consulta admite hasta 500 caracteres.");

            validarPacienteYEspecialidad(turno);

            List<TimeSpan> horarios = obtenerHorariosDeJornada(turno.Medico.Id);
            if (horarios.Count == 0)
                throw new ArgumentException("El médico debe estar activo y tener un turno de trabajo activo.");
            if (!horarios.Contains(hora))
                throw new ArgumentException("El turno debe quedar dentro del horario de trabajo del médico.");

            if (obtenerHorariosOcupados(turno.Medico.Id, turno.Fecha, porMedico: true).Contains(hora))
                throw new ArgumentException("El médico ya tiene un turno en ese horario.");
            if (obtenerHorariosOcupados(turno.Paciente.Id, turno.Fecha, porMedico: false).Contains(hora))
                throw new ArgumentException("El paciente ya tiene un turno en ese horario.");

            return motivo;
        }

        public void cancelar(int id)
        {
            AccesoDatos datos = new AccesoDatos();

            try
            {
                datos.setearConsulta(
                    @"UPDATE TURNOS
                      SET IdEstado = @cancelado
                      WHERE Id = @id AND IdEstado IN (@nuevo, @reprogramado)");
                datos.setearParametro("@id", id);
                datos.setearParametro("@cancelado", (int)EstadoTurno.Cancelado);
                datos.setearParametro("@nuevo", (int)EstadoTurno.Nuevo);
                datos.setearParametro("@reprogramado", (int)EstadoTurno.Reprogramado);

                if (datos.ejecutarAccion() == 0)
                    throw new ArgumentException("El turno no existe o su estado actual no permite cancelarlo.");
            }
            finally
            {
                datos.cerrarConexion();
            }
        }

        public void agregar(Turno nuevo)
        {
            string motivo = validarAlta(nuevo);
            AccesoDatos datos = new AccesoDatos();

            try
            {
                datos.setearConsulta(
                    @"INSERT INTO TURNOS
                      (IdPaciente, IdMedico, IdEspecialidad, Fecha, Hora, Observaciones)
                      VALUES (@IdPaciente, @IdMedico, @IdEspecialidad, @Fecha, @Hora, @Observaciones)");

                datos.setearParametro("@IdPaciente", nuevo.Paciente.Id);
                datos.setearParametro("@IdMedico", nuevo.Medico.Id);
                datos.setearParametro("@IdEspecialidad", nuevo.Especialidad.Id);
                datos.setearParametro("@Fecha", nuevo.Fecha.Date);
                datos.setearParametro("@Hora", nuevo.Hora);
                datos.setearParametro("@Observaciones", motivo);

                datos.ejecutarAccion();
            }
            catch (SqlException ex)
            {
                if (ex.Number == 2601 || ex.Number == 2627)
                    throw new ArgumentException("El médico o el paciente ya tiene un turno en ese horario. Elegí otro.", ex);

                throw;
            }
            finally
            {
                datos.cerrarConexion();
            }
        }
    }
}
