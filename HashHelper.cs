using System;
using System.Security.Cryptography;
using System.Text;

namespace PhoneShop
{
    public static class HashHelper
    {
        public static string SHA256(string input)
        {
            using (var sha = System.Security.Cryptography.SHA256.Create())
            {
                var hash = sha.ComputeHash(Encoding.UTF8.GetBytes(input));
                return BitConverter.ToString(hash).Replace("-", "").ToLower();
            }
        }
    }
}
