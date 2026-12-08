using System;
using System.Collections.Generic;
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
            List<TimeSpan> horarios = new List<TimeSpan>();
            AccesoDatos datos = new AccesoDatos();

            try
            {
                datos.setearConsulta(
                    @"SELECT HoraEntrada, HoraSalida
                        FROM MEDICOS
                        INNER JOIN TURNOS_TRABAJO
                        ON MEDICOS.IdTurnoTrabajo = TURNOS_TRABAJO.Id

                        WHERE MEDICOS.Id = @idMedico");

                datos.setearParametro("@idMedico", idMedico);

                datos.ejecutarLectura();
                // comprobar que existe fila
                if (datos.Lector.Read())
                {
                    TimeSpan horaActual = (TimeSpan)datos.Lector["HoraEntrada"];
                    TimeSpan horaSalida = (TimeSpan)datos.Lector["HoraSalida"];

                    while (horaActual < horaSalida)
                    {
                        horarios.Add(horaActual);
                        horaActual = horaActual + TimeSpan.FromHours(1);
                    }
                }

               

            }
            finally
            {
                datos.cerrarConexion();
            }

            AccesoDatos datosOcupados = new AccesoDatos();

            try
            {
                datosOcupados.setearConsulta(
                    @"SELECT Hora
                        FROM TURNOS
                        WHERE IdMedico = @idMedico AND Fecha = @fecha AND IdEstado <> 3");
                datosOcupados.setearParametro("@idMedico", idMedico);
                datosOcupados.setearParametro("@fecha", fecha.Date);
                datosOcupados.ejecutarLectura();
                while (datosOcupados.Lector.Read())
                {
                    TimeSpan horaOcupada = (TimeSpan)datosOcupados.Lector["Hora"];
                    horarios.Remove(horaOcupada);
                }
            }
            finally
            {
                datosOcupados.cerrarConexion();
            }

            if (fecha.Date < DateTime.Now.Date)
            {
                horarios.Clear();
            }

            if (fecha.Date == DateTime.Now.Date)
            {
                TimeSpan horaActual = DateTime.Now.TimeOfDay;
                horarios.RemoveAll(h => h <= horaActual);
            }
            return horarios;
        }

        public void agregar(Turno nuevo)
        {
            if (string.IsNullOrWhiteSpace(nuevo.Observaciones))
                throw new ArgumentException("Ingresa el motivo de la consulta");

            if(!horariosDisponibles(nuevo.Medico.Id, nuevo.Fecha)
                .Contains(nuevo.Hora))
                throw new ArgumentException("El horario seleccionado no está disponible.");

            AccesoDatos datos = new AccesoDatos();

            try
            {
                datos.setearConsulta(
                    @"INSERT INTO TURNOS
            (IdPaciente, IdMedico, IdEspecialidad,
             Fecha, Hora, Observaciones)
            VALUES
            (@IdPaciente, @IdMedico, @IdEspecialidad,
             @Fecha, @Hora, @Observaciones)");

                datos.setearParametro("@IdPaciente", nuevo.Paciente.Id);
                datos.setearParametro("@IdMedico", nuevo.Medico.Id);
                datos.setearParametro("@IdEspecialidad", nuevo.Especialidad.Id);
                datos.setearParametro("@Fecha", nuevo.Fecha.Date);
                datos.setearParametro("@Hora", nuevo.Hora);
                datos.setearParametro("@Observaciones", nuevo.Observaciones.Trim());

                datos.ejecutarAccion();
            }
            finally
            {
                datos.cerrarConexion();
            }
        }
    }
}
