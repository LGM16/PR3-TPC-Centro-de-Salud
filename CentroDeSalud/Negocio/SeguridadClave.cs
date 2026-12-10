using System;
using System.Security.Cryptography;

namespace Negocio
{
    public static class SeguridadClave
    {
        // ChatGPT me recomendó PBKDF2 con SHA-256 y sal aleatoria.
        private const string Algoritmo = "pbkdf2";
        private const int Iteraciones = 600000;
        private const int BytesSal = 16;
        private const int BytesHash = 32;

        public static string GenerarHash(string clave)
        {
            byte[] sal = new byte[BytesSal];
            using (RandomNumberGenerator generador = RandomNumberGenerator.Create())
            {
                generador.GetBytes(sal);
            }

            byte[] hash = calcularHash(clave, sal);
            return Algoritmo + "$" + Iteraciones + "$" + Convert.ToBase64String(sal) + "$" + Convert.ToBase64String(hash);
        }

        public static bool VerificarClave(string clave, string hashGuardado)
        {
            if (clave == null || hashGuardado == null)
                return false;

            string[] partes = hashGuardado.Split('$');
            if (partes.Length != 4 || partes[0] != Algoritmo || partes[1] != Iteraciones.ToString())
                return false;

            byte[] sal;
            byte[] esperado;
            try
            {
                sal = Convert.FromBase64String(partes[2]);
                esperado = Convert.FromBase64String(partes[3]);
            }
            catch (FormatException)
            {
                return false;
            }

            if (sal.Length != BytesSal || esperado.Length != BytesHash)
                return false;

            byte[] calculado = calcularHash(clave, sal);
            int diferencia = 0;
            for (int i = 0; i < BytesHash; i++)
                diferencia |= calculado[i] ^ esperado[i];
            return diferencia == 0;
        }

        private static byte[] calcularHash(string clave, byte[] sal)
        {
            using (Rfc2898DeriveBytes pbkdf2 = new Rfc2898DeriveBytes(clave, sal, Iteraciones, HashAlgorithmName.SHA256))
            {
                return pbkdf2.GetBytes(BytesHash);
            }
        }
    }
}
